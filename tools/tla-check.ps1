<#
.SYNOPSIS
Runs the TLA+ models under models/tla/ with the pinned TLC and checks each
configuration's recorded expectation.

.DESCRIPTION
Run by hand and by the TLA+ models CI job, never on a game or dataset path.
See docs/model-checking.md.

The jar named by models/tla/toolchain.lock is downloaded once into -Cache and
verified against its SHA-256 on every run, so later runs need no network. A
jar whose hash differs fails the run; it is never replaced silently.

A model is a <Name>.tla with at least one sibling <Name>.cfg or <Name>_*.cfg.
Each configuration carries exactly one expectation comment:

  \* expect: pass distinct=<states> depth=<depth>
  \* expect: violates <Property> trace=<states>

TLC runs with one worker, deadlock checking on, and its metadata in a
temporary directory, so a run leaves `git status` clean.

.EXAMPLE
pwsh tools/tla-check.ps1 -Model AgendaE1

.EXAMPLE
pwsh tools/tla-check.ps1 -All -Java ~/jdk-21/bin/java
#>
[CmdletBinding(DefaultParameterSetName = 'Model')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Model')]
    [string]$Model,

    [Parameter(Mandatory, ParameterSetName = 'All')]
    [switch]$All,

    # Where the verified jar is kept between runs.
    [string]$Cache,

    # The java executable. Defaults to $JAVA_HOME/bin/java, then java on PATH.
    [string]$Java,

    # The models tree and its toolchain.lock. Tests point it at a copy.
    [string]$Root = (Join-Path (Split-Path -Parent $PSScriptRoot) 'models/tla')
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

. (Join-Path $PSScriptRoot 'tla-toolchain.ps1')

function Read-Expectation([string]$cfg) {
    $lines = @(Get-Content -LiteralPath $cfg | Where-Object { $_ -match '^\\\*\s*expect:' })
    if ($lines.Count -ne 1) { throw "$cfg needs exactly one '\* expect:' line; it has $($lines.Count)." }
    $line = $lines[0]
    if ($line -match '^\\\*\s*expect:\s*pass\s+distinct=(\d+)\s+depth=(\d+)\s*$') {
        return [pscustomobject]@{ Kind = 'pass'; Distinct = [long]$Matches[1]; Depth = [int]$Matches[2] }
    }
    if ($line -match '^\\\*\s*expect:\s*violates\s+(\w+)\s+trace=(\d+)\s*$') {
        return [pscustomobject]@{ Kind = 'violates'; Property = $Matches[1]; Trace = [int]$Matches[2] }
    }
    throw "$cfg has an unreadable expectation: $line"
}

# Compares one TLC transcript with its expectation; returns the mismatches.
function Test-Outcome($expect, [string[]]$output, [int]$exit) {
    $problems = [System.Collections.Generic.List[string]]::new()
    $violations = @($output | Select-String '^Error: (?:Invariant|Action property|Temporal property) (\w+) is violated' |
        ForEach-Object { $_.Matches.Groups[1].Value })
    $otherErrors = @($output | Where-Object { $_ -match '^Error: ' -and $_ -notmatch 'is violated|The behavior up to this point is' })
    if ($expect.Kind -eq 'pass') {
        $distinct = ($output | Select-String '([\d,]+) distinct states found' | Select-Object -Last 1)
        $depth = ($output | Select-String 'The depth of the complete state graph search is (\d+)' | Select-Object -Last 1)
        if ($exit -ne 0) { $problems.Add("TLC exited $exit") }
        if ($violations.Count) { $problems.Add("violated $($violations -join ', ')") }
        if ($otherErrors.Count) { $problems.Add($otherErrors -join '; ') }
        if (-not ($output -match 'No error has been found')) { $problems.Add('TLC did not report completion') }
        $found = if ($distinct) { [long]($distinct.Matches.Groups[1].Value -replace ',', '') } else { $null }
        if ($found -ne $expect.Distinct) { $problems.Add("distinct states $found, expected $($expect.Distinct)") }
        $reached = if ($depth) { [int]$depth.Matches.Groups[1].Value } else { $null }
        if ($reached -ne $expect.Depth) { $problems.Add("depth $reached, expected $($expect.Depth)") }
    }
    else {
        $states = @($output | Select-String '^State (\d+):' | ForEach-Object { [int]$_.Matches.Groups[1].Value })
        $trace = if ($states.Count) { ($states | Measure-Object -Maximum).Maximum } else { 0 }
        if ($exit -eq 0) { $problems.Add('TLC exited 0') }
        if ($violations -notcontains $expect.Property) {
            $problems.Add("expected $($expect.Property) to be violated; TLC reported $(if ($violations.Count) { $violations -join ', ' } else { 'none' })")
        }
        if ($otherErrors.Count) { $problems.Add($otherErrors -join '; ') }
        if ($trace -ne $expect.Trace) { $problems.Add("trace of $trace states, expected $($expect.Trace)") }
    }
    , $problems
}

function Get-Models([string]$root) {
    Get-ChildItem -LiteralPath $root -Recurse -File -Filter '*.tla' | ForEach-Object {
        $name = $_.BaseName
        $configs = @(Get-ChildItem -LiteralPath $_.DirectoryName -File -Filter '*.cfg' |
            Where-Object { $_.BaseName -eq $name -or $_.BaseName.StartsWith("${name}_") } |
            Sort-Object { $_.BaseName -ne $name }, Name)
        if ($configs.Count) { [pscustomobject]@{ Name = $name; Spec = $_; Configs = $configs } }
    } | Sort-Object Name
}

function Invoke-Config([string]$java, [string]$jar, $model, $cfg) {
    $expect = Read-Expectation $cfg.FullName
    $meta = Join-Path ([IO.Path]::GetTempPath()) ('marvel-tla-' + [guid]::NewGuid().ToString('N'))
    try {
        Push-Location -LiteralPath $model.Spec.DirectoryName
        try {
            # -deadlock is never passed: it turns deadlock checking off, and a
            # deadlock is where the engine would throw.
            $output = & $java -cp $jar tlc2.TLC -workers 1 -metadir $meta -config $cfg.Name $model.Spec.Name 2>&1 |
                ForEach-Object { "$_" }
            $exit = $LASTEXITCODE
        }
        finally { Pop-Location }
    }
    finally {
        if (Test-Path -LiteralPath $meta) { Remove-Item -LiteralPath $meta -Recurse -Force }
    }
    $problems = Test-Outcome $expect $output $exit
    if ($problems.Count) {
        Write-Host "FAIL $($cfg.Name): $($problems -join '; ')"
        $output | Select-Object -Last 25 | ForEach-Object { Write-Host "  | $_" }
        return $false
    }
    $what = if ($expect.Kind -eq 'pass') { "$($expect.Distinct) distinct states, depth $($expect.Depth)" }
            else { "$($expect.Property) violated, $($expect.Trace)-state trace" }
    Write-Host "ok   $($cfg.Name): $what"
    $true
}

$lock = Read-ToolchainLock (Join-Path $Root 'toolchain.lock')
if (-not $Cache) { $Cache = Get-DefaultCache }
$jar = Resolve-Jar $lock $Cache
$javaPath = Resolve-Java $lock $Java

$models = @(Get-Models $Root)
if (-not $All) {
    $models = @($models | Where-Object Name -EQ $Model)
    if ($models.Count -ne 1) { throw "No model named '$Model' with a .cfg under $Root." }
}
if (-not $models.Count) { throw "No models under $Root." }

$failed = 0
foreach ($m in $models) {
    foreach ($cfg in $m.Configs) {
        if (-not (Invoke-Config $javaPath $jar $m $cfg)) { $failed++ }
    }
}
if ($failed) {
    Write-Host "$failed configuration(s) did not meet their expectation."
    exit 1
}
# TLC exits non-zero on every expected violation, and a caller that runs this
# script with -Command (as GitHub Actions does) exits with $LASTEXITCODE.
exit 0
