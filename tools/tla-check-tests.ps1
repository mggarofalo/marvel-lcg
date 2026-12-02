<#
.SYNOPSIS
Proves tools/tla-check.ps1 fails when it should, and that a passing run leaves
the repository untouched. Run by hand and in CI, with the same -Java and -Cache as the
check itself; the jar must already be cached, and nothing here needs a network.
#>
param(
    [string]$Java,
    [string]$Cache
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repo = Split-Path -Parent $PSScriptRoot
$check = Join-Path $PSScriptRoot 'tla-check.ps1'
$pwsh = (Get-Command pwsh -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
$shared = @()
if ($Java) { $shared += @('-Java', $Java) }
if ($Cache) { $shared += @('-Cache', $Cache) }

function Invoke-Check([string[]]$arguments) {
    $output = & $pwsh -NoProfile -File $check @arguments @shared 2>&1 | ForEach-Object { "$_" }
    [pscustomobject]@{ Exit = $LASTEXITCODE; Text = $output -join "`n" }
}

function Assert-Fails([string]$name, $result, [string]$diagnostic) {
    if ($result.Exit -eq 0) { throw "${name}: the check passed." }
    if (-not $result.Text.Contains($diagnostic)) { throw "${name}: expected '$diagnostic' in:`n$($result.Text)" }
    Write-Host "ok   $name"
}

# A copy of models/tla with one file rewritten.
function New-Tree([string]$file, [scriptblock]$edit) {
    $tree = Join-Path ([IO.Path]::GetTempPath()) ('marvel-tla-test-' + [guid]::NewGuid().ToString('N'))
    Copy-Item -Recurse -LiteralPath (Join-Path $repo 'models/tla') -Destination $tree
    $path = Join-Path $tree $file
    Set-Content -LiteralPath $path -Value (& $edit (Get-Content -Raw -LiteralPath $path)) -NoNewline
    $tree
}

$before = git -C $repo status --porcelain --untracked-files=all
# The clean run goes through -Command, as GitHub Actions runs a pwsh step, so a
# stray $LASTEXITCODE from an expected TLC violation would fail it.
function Quote([string]$value) { "'" + ($value -replace "'", "''") + "'" }
$command = ". $(Quote $check) -All"
if ($Java) { $command += " -Java $(Quote $Java)" }
if ($Cache) { $command += " -Cache $(Quote $Cache)" }
$clean = & $pwsh -NoProfile -Command "$command; if (Test-Path -LiteralPath variable:\LASTEXITCODE) { exit `$LASTEXITCODE }" 2>&1 |
    ForEach-Object { "$_" }
$clean = [pscustomobject]@{ Exit = $LASTEXITCODE; Text = $clean -join "`n" }
if ($clean.Exit -ne 0) { throw "The pinned models do not meet their expectations:`n$($clean.Text)" }
$after = git -C $repo status --porcelain --untracked-files=all
if ("$before" -ne "$after") { throw "A check run changed git status:`n$after" }
Write-Host 'ok   every model meets its expectation and git status is unchanged'

$trees = @()
try {
    # A cache whose jar is not the pinned one. The cached-file check is what
    # fails, so no download is attempted.
    $cacheCopy = Join-Path ([IO.Path]::GetTempPath()) ('marvel-tla-cache-' + [guid]::NewGuid().ToString('N'))
    $trees += $cacheCopy
    $pinned = ((Get-Content (Join-Path $repo 'models/tla/toolchain.lock')) -match '^tla2tools\.sha256' -split '=\s*')[1].Trim()
    New-Item -ItemType Directory -Force -Path (Join-Path $cacheCopy $pinned) | Out-Null
    Set-Content -LiteralPath (Join-Path $cacheCopy "$pinned/tla2tools.jar") -Value 'not the pinned jar'
    $result = & $pwsh -NoProfile -File $check -All -Cache $cacheCopy @(if ($Java) { '-Java', $Java }) 2>&1 | ForEach-Object { "$_" }
    Assert-Fails 'a jar with the wrong hash fails the run' ([pscustomobject]@{ Exit = $LASTEXITCODE; Text = $result -join "`n" }) "toolchain.lock pins $pinned"

    $tree = New-Tree 'agenda/AgendaE1.cfg' { param($t) $t -replace 'distinct=\d+', 'distinct=1' }
    $trees += $tree
    Assert-Fails 'an unexpected state count fails the run' (Invoke-Check @('-Model', 'AgendaE1', '-Root', $tree)) 'expected 1'

    $tree = New-Tree 'agenda/AgendaE1.cfg' { param($t) $t -replace 'depth=\d+', 'depth=1' }
    $trees += $tree
    Assert-Fails 'an unexpected depth fails the run' (Invoke-Check @('-Model', 'AgendaE1', '-Root', $tree)) 'depth 35, expected 1'

    $tree = New-Tree 'agenda/AgendaE1_faultB.cfg' { param($t) $t -replace 'trace=\d+', 'trace=1' }
    $trees += $tree
    Assert-Fails 'an unexpected trace length fails the run' (Invoke-Check @('-Model', 'AgendaE1', '-Root', $tree)) 'trace of 9 states, expected 1'

    $tree = New-Tree 'agenda/AgendaE1_faultA.cfg' { param($t) $t -replace 'violates \w+', 'violates StageOrder' }
    $trees += $tree
    Assert-Fails 'a different violation fails the run' (Invoke-Check @('-Model', 'AgendaE1', '-Root', $tree)) 'expected StageOrder to be violated'

    $tree = New-Tree 'agenda/AgendaE1.cfg' { param($t) $t -replace '(?m)^\\\* expect:.*\r?\n', '' }
    $trees += $tree
    Assert-Fails 'a configuration without an expectation fails the run' (Invoke-Check @('-Model', 'AgendaE1', '-Root', $tree)) "needs exactly one '\* expect:' line"
}
finally {
    foreach ($t in $trees) { Remove-Item -LiteralPath $t -Recurse -Force -ErrorAction SilentlyContinue }
}
# Every probe above leaves a non-zero $LASTEXITCODE on purpose, and a caller
# that runs this script with -Command (as GitHub Actions does) exits with it.
exit 0
