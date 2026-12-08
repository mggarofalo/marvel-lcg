<#
.SYNOPSIS
The pinned TLC toolchain, dot-sourced by tools/tla-check.ps1 and
tools/ledger-traces.ps1: reading models/tla/toolchain.lock, verifying the
cached jar against its SHA-256, and finding a JRE of the pinned vendor and
major version. See docs/model-checking.md.
#>

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Read-ToolchainLock([string]$path) {
    $lock = @{}
    foreach ($line in Get-Content -LiteralPath $path) {
        if ($line -match '^\s*(#|$)') { continue }
        if ($line -notmatch '^\s*([\w.]+)\s*=\s*(.+?)\s*$') { throw "Unreadable line in ${path}: $line" }
        $lock[$Matches[1]] = $Matches[2]
    }
    foreach ($key in 'tla2tools.version', 'tla2tools.url', 'tla2tools.sha256', 'jre.vendor', 'jre.major') {
        if (-not $lock.ContainsKey($key)) { throw "$path does not pin $key." }
    }
    if ($lock['tla2tools.sha256'] -notmatch '^[0-9a-f]{64}$') { throw "$path has a malformed tla2tools.sha256." }
    $lock
}

function Get-DefaultCache {
    # Our choice: a per-user cache outside the repository, one per platform convention.
    if ($IsWindows) { return Join-Path $env:LOCALAPPDATA 'marvel/tla' }
    $base = if ($env:XDG_CACHE_HOME) { $env:XDG_CACHE_HOME } else { Join-Path $HOME '.cache' }
    Join-Path $base 'marvel/tla'
}

function Get-Sha256([string]$path) {
    (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Resolve-Jar($lock, [string]$cache) {
    $sha = $lock['tla2tools.sha256']
    $dir = Join-Path $cache $sha
    $jar = Join-Path $dir 'tla2tools.jar'
    if (-not (Test-Path -LiteralPath $jar)) {
        New-Item -ItemType Directory -Force -Path $dir | Out-Null
        $partial = "$jar.partial"
        Write-Host "Downloading tla2tools.jar $($lock['tla2tools.version']) from $($lock['tla2tools.url'])"
        Invoke-WebRequest -Uri $lock['tla2tools.url'] -OutFile $partial -UseBasicParsing
        $actual = Get-Sha256 $partial
        if ($actual -ne $sha) {
            Remove-Item -LiteralPath $partial
            throw "Downloaded tla2tools.jar has SHA-256 $actual; toolchain.lock pins $sha."
        }
        Move-Item -LiteralPath $partial -Destination $jar
    }
    $actual = Get-Sha256 $jar
    if ($actual -ne $sha) {
        throw "Cached $jar has SHA-256 $actual; toolchain.lock pins $sha. Delete it to download again."
    }
    $jar
}

function Resolve-Java($lock, [string]$java) {
    if (-not $java) {
        $name = if ($IsWindows) { 'java.exe' } else { 'java' }
        $java = if ($env:JAVA_HOME) { Join-Path $env:JAVA_HOME "bin/$name" }
                else { (Get-Command java -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1).Source }
    }
    if (-not $java) { throw 'No java found: pass -Java, set JAVA_HOME, or put java on PATH.' }
    $settings = & $java -XshowSettings:properties -version 2>&1 | ForEach-Object { "$_" }
    if ($LASTEXITCODE -ne 0) { throw "$java did not run: $($settings -join ' ')" }
    $vendor = ($settings | Select-String '^\s*java\.vendor = (.+)$' | Select-Object -First 1).Matches.Groups[1].Value
    $major = ($settings | Select-String '^\s*java\.specification\.version = (.+)$' | Select-Object -First 1).Matches.Groups[1].Value
    if ($vendor -ne $lock['jre.vendor'] -or $major -ne $lock['jre.major']) {
        throw "$java is '$vendor' $major; toolchain.lock pins '$($lock['jre.vendor'])' $($lock['jre.major'])."
    }
    $java
}
