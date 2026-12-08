<#
.SYNOPSIS
Generates the ledger conformance traces from models/tla/ledger/LedgerTraces.tla,
or with -Check proves the committed file is exactly what it generates.

.DESCRIPTION
Run by hand and by the TLA+ models CI job. The dataset is Generated (AGENTS.md
non-negotiable 8): TLC with the pinned jar and one worker prints every trace
the export configuration reaches, and this script keeps the ones no other
trace extends, in ordinal order, one JSON array per line with LF endings.
Nothing needs a network once the jar is cached; see docs/model-checking.md.
The dataset's own README describes the traces and the theory that runs them.

.EXAMPLE
pwsh tools/ledger-traces.ps1

.EXAMPLE
pwsh tools/ledger-traces.ps1 -Check
#>
param(
    # Compare instead of write; fail when the committed file differs.
    [switch]$Check,

    # Where the verified jar is kept between runs.
    [string]$Cache,

    # The java executable. Defaults to $JAVA_HOME/bin/java, then java on PATH.
    [string]$Java
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'tla-toolchain.ps1')

$repo = Split-Path -Parent $PSScriptRoot
$models = Join-Path $repo 'models/tla'
$dataset = Join-Path $repo 'tests/Marvel.Server.Tests/Ledger/Traces/ledger-traces.ndjson'

$lock = Read-ToolchainLock (Join-Path $models 'toolchain.lock')
if (-not $Cache) { $Cache = Get-DefaultCache }
$jar = Resolve-Jar $lock $Cache
$javaPath = Resolve-Java $lock $Java

$meta = Join-Path ([IO.Path]::GetTempPath()) ('marvel-tla-' + [guid]::NewGuid().ToString('N'))
try {
    Push-Location -LiteralPath (Join-Path $models 'ledger')
    try {
        $output = & $javaPath -cp $jar tlc2.TLC -workers 1 -metadir $meta -config LedgerTraces.export.cfg LedgerTraces.tla 2>&1 |
            ForEach-Object { "$_" }
        $exit = $LASTEXITCODE
    }
    finally { Pop-Location }
}
finally {
    if (Test-Path -LiteralPath $meta) { Remove-Item -LiteralPath $meta -Recurse -Force }
}
if ($exit -ne 0 -or -not ($output -match 'No error has been found')) {
    $output | Select-Object -Last 25 | ForEach-Object { Write-Host "  | $_" }
    throw "TLC did not finish LedgerTraces.export.cfg cleanly (exit $exit)."
}

# PrintT writes each trace as a TLA+ string: "trace [...]", with every quote
# escaped. The traces hold no backslash of their own.
$traces = @($output | Where-Object { $_.StartsWith('"trace [') } | ForEach-Object {
    $_.Substring(7, $_.Length - 8).Replace('\"', '"')
})
if (-not $traces.Count) { throw 'TLC printed no traces.' }

# A trace's accepted requests name its last state; a trace whose accepted
# requests another trace extends is that trace's prefix, probes included.
function Get-AcceptedKey($steps) {
    (@($steps | Where-Object { $_.expect.outcome -eq 'ok' }) | ForEach-Object { $_ | ConvertTo-Json -Compress -Depth 5 }) -join "`n"
}
$keys = @($traces | ForEach-Object { Get-AcceptedKey (ConvertFrom-Json -InputObject $_) })
$parents = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($key in $keys) {
    if ($key) { [void]$parents.Add($key.Substring(0, [Math]::Max(0, $key.LastIndexOf("`n")))) }
}
$leaves = [Collections.Generic.List[string]]::new()
for ($i = 0; $i -lt $traces.Count; $i++) {
    if (-not $parents.Contains($keys[$i])) { $leaves.Add($traces[$i]) }
}
$sorted = $leaves.ToArray()
[Array]::Sort($sorted, [StringComparer]::Ordinal)
$text = ($sorted -join "`n") + "`n"
$bytes = [Text.UTF8Encoding]::new($false).GetBytes($text)

if ($Check) {
    $committed = if (Test-Path -LiteralPath $dataset) { [IO.File]::ReadAllBytes($dataset) } else { [byte[]]@() }
    if ([Convert]::ToBase64String($committed) -ne [Convert]::ToBase64String($bytes)) {
        throw "$dataset is not what LedgerTraces generates ($($sorted.Count) traces); run tools/ledger-traces.ps1."
    }
    Write-Host "ok   $($sorted.Count) ledger traces match LedgerTraces"
}
else {
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $dataset) | Out-Null
    [IO.File]::WriteAllBytes($dataset, $bytes)
    Write-Host "wrote $($sorted.Count) ledger traces to $dataset"
}
exit 0
