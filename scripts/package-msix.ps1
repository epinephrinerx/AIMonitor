<#
.SYNOPSIS
    Stage and pack the Microsoft Store (MSIX) package for AIMonitor (R-030, ADR-0004).

.DESCRIPTION
    1. Reads the Partner Center identity (store-identity.json) and refuses placeholder values.
    2. Stages the published exe, README.md, LICENSE.txt, THIRD-PARTY-NOTICES.md, the Assets folder and the
       manifest (installer\msix\AppxManifest.template.xml with the identity and version filled in).
    3. Unless -StageOnly: makepri builds resources.pri, makeappx packs <OutputDir>\AIMonitor_<ver>_x64.msix
       (unsigned: the Store signs it) and the .msixupload zip holding that .msix is written beside it.

.PARAMETER PublishDir
    Folder holding AIUsageMonitor.exe (and, when present, README.md, LICENSE, THIRD-PARTY-NOTICES.md).
.PARAMETER StageDir
    Folder to build the package layout in. Cleaned first; see the path guards below.
.PARAMETER OutputDir
    Where the .msix and .msixupload go. Never cleaned; only the two output files are replaced.
.PARAMETER IdentityPath
    store-identity.json with IdentityName, Publisher, PublisherDisplayName.
.PARAMETER Version
    VersionPrefix (three parts, for example 2.1.0); the package version becomes <Version>.0.
.PARAMETER MakeAppxPath
    makeappx.exe; found on PATH or under the Windows SDK when omitted.
.PARAMETER MakePriPath
    makepri.exe; found beside makeappx when omitted.
.PARAMETER StageOnly
    Write the stage and stop before makepri / makeappx (no Windows SDK needed).
#>
[CmdletBinding()]
param(
    [string]$PublishDir = '',
    [string]$StageDir = '',
    [string]$OutputDir = '',
    [string]$IdentityPath = '',
    [Parameter(Mandatory)][string]$Version,
    [string]$MakeAppxPath = '',
    [string]$MakePriPath = '',
    [switch]$StageOnly
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$Root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$MsixSource = Join-Path $Root 'installer\msix'
if (-not $PublishDir)   { $PublishDir   = Join-Path $Root 'publish\win-x64' }
if (-not $StageDir)     { $StageDir     = Join-Path $Root 'artifacts\msix\stage' }
if (-not $OutputDir)    { $OutputDir    = Join-Path $Root 'installer_out' }
if (-not $IdentityPath) { $IdentityPath = Join-Path $MsixSource 'store-identity.json' }
$PublishDir = [IO.Path]::GetFullPath($PublishDir)
$StageDir   = [IO.Path]::GetFullPath($StageDir).TrimEnd('\')
$OutputDir  = [IO.Path]::GetFullPath($OutputDir)

function Step([string]$label) { Write-Host "`n=== $label ===" -ForegroundColor Cyan }

function Test-ReparsePoint([string]$path) {
    (Test-Path -LiteralPath $path) -and ((Get-Item -LiteralPath $path -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)
}

# -- Version: three parts in, four parts out (the Store reserves the last part for itself) ----------
if ($Version -match '^\d+\.\d+\.\d+$') { $PackageVersion = "$Version.0" }
elseif ($Version -match '^\d+\.\d+\.\d+\.0$') { $PackageVersion = $Version; $Version = $Version.Substring(0, $Version.Length - 2) }
else { throw "Version must be three numeric parts (for example 2.1.0); got '$Version'." }

# -- Identity --------------------------------------------------------------------------------------─
if (-not (Test-Path -LiteralPath $IdentityPath)) { throw "Identity file not found: $IdentityPath" }
$identity = Get-Content -Raw -LiteralPath $IdentityPath | ConvertFrom-Json
$placeholder = '^\s*$|[<>]|PLACEHOLDER|REPLACE|TODO|YOUR[_ -]|XXXX'
foreach ($key in 'IdentityName', 'Publisher', 'PublisherDisplayName') {
    $value = if ($identity.PSObject.Properties[$key]) { [string]$identity.$key } else { '' }
    if ($value -match $placeholder) {
        throw "store-identity.json: '$key' is empty or still a placeholder. Copy the three values from Partner Center (Product identity)."
    }
}
if ($identity.Publisher -notmatch '^CN=') { throw "store-identity.json: 'Publisher' must start with CN=." }

# -- Inputs ----------------------------------------------------------------------------------------─
$exe = Join-Path $PublishDir 'AIUsageMonitor.exe'
if (-not (Test-Path -LiteralPath $exe)) { throw "Published exe not found: $exe (run build_installer.ps1 first)." }
$template = Join-Path $MsixSource 'AppxManifest.template.xml'
$assets = Join-Path $MsixSource 'Assets'
foreach ($required in @($template, $assets)) {
    if (-not (Test-Path -LiteralPath $required)) { throw "Missing MSIX source: $required" }
}

function Find-Document([string[]]$names) {
    foreach ($name in $names) {
        foreach ($folder in @($PublishDir, $Root)) {
            $candidate = Join-Path $folder $name
            if (Test-Path -LiteralPath $candidate) { return $candidate }
        }
    }
    throw "Document not found in the publish folder or the repository: $($names -join ', ')"
}

# -- Stage ------------------------------------------------------------------------------------------
Step 'Stage'
# Path guards: a stage inside the repository may be cleaned only when no folder from the repository root down to it
# is a junction or symbolic link; a stage elsewhere only when it is new, empty or carries our own marker file.
$marker = Join-Path $StageDir '.msix-stage'
$rootPrefix = $Root.TrimEnd('\') + '\'
if ($StageDir.StartsWith($rootPrefix, [StringComparison]::OrdinalIgnoreCase)) {
    $walk = $Root.TrimEnd('\')
    foreach ($part in $StageDir.Substring($rootPrefix.Length).Split('\')) {
        $walk = Join-Path $walk $part
        if (Test-ReparsePoint $walk) { throw "Stage path must not pass through a junction or symbolic link: $walk" }
    }
}
else {
    if (Test-ReparsePoint $StageDir) { throw 'Stage folder must not be a junction or symbolic link.' }
    if ((Test-Path -LiteralPath $StageDir) -and
        (Get-ChildItem -LiteralPath $StageDir -Force | Select-Object -First 1) -and
        -not (Test-Path -LiteralPath $marker)) {
        throw "Refusing to clean a stage folder outside the repository that this script did not create: $StageDir"
    }
}
if (Test-Path -LiteralPath $StageDir) { Remove-Item -LiteralPath $StageDir -Recurse -Force }
New-Item -ItemType Directory -Path $StageDir | Out-Null
Set-Content -LiteralPath $marker -Value 'Created by scripts/package-msix.ps1' -Encoding ascii

Copy-Item -LiteralPath $exe -Destination $StageDir
Copy-Item -LiteralPath (Find-Document @('README.md')) -Destination (Join-Path $StageDir 'README.md')
Copy-Item -LiteralPath (Find-Document @('LICENSE.txt', 'LICENSE')) -Destination (Join-Path $StageDir 'LICENSE.txt')
Copy-Item -LiteralPath (Find-Document @('THIRD-PARTY-NOTICES.md')) -Destination (Join-Path $StageDir 'THIRD-PARTY-NOTICES.md')
Copy-Item -LiteralPath $assets -Destination (Join-Path $StageDir 'Assets') -Recurse

$escape = { param($text) [Security.SecurityElement]::Escape([string]$text) }
$manifest = (Get-Content -Raw -LiteralPath $template).
    Replace('$IdentityName$', (& $escape $identity.IdentityName)).
    Replace('$Publisher$', (& $escape $identity.Publisher)).
    Replace('$PublisherDisplayName$', (& $escape $identity.PublisherDisplayName)).
    Replace('$Version$', $PackageVersion)
[void][xml]$manifest   # throws when the filled manifest is not well-formed
$manifestPath = Join-Path $StageDir 'AppxManifest.xml'
[IO.File]::WriteAllText($manifestPath, $manifest, (New-Object Text.UTF8Encoding($false)))
Write-Host "  Stage: $StageDir (package version $PackageVersion)" -ForegroundColor Green

if ($StageOnly) { return }

# -- Tools ------------------------------------------------------------------------------------------
Step 'Pack'
if ($MakeAppxPath) {
    $makeappx = (Get-Command $MakeAppxPath -ErrorAction Stop).Source
}
else {
    $found = Get-Command makeappx.exe -ErrorAction SilentlyContinue
    $makeappx = if ($found) { $found.Source } else {
        $kits = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
        $hit = if (Test-Path -LiteralPath $kits) {
            Get-ChildItem -LiteralPath $kits -Recurse -Filter makeappx.exe -ErrorAction SilentlyContinue |
                Where-Object { $_.FullName -match '\\x64\\' } | Sort-Object FullName -Descending | Select-Object -First 1
        }
        if ($hit) { $hit.FullName }
    }
}
if (-not $makeappx) { throw 'makeappx.exe not found. Install the Windows SDK (Windows 10/11 SDK) or pass -MakeAppxPath.' }
$makepri = if ($MakePriPath) { (Get-Command $MakePriPath -ErrorAction Stop).Source } else { Join-Path (Split-Path -Parent $makeappx) 'makepri.exe' }
if (-not (Test-Path -LiteralPath $makepri)) { throw 'makepri.exe not found beside makeappx.exe. Pass -MakePriPath.' }

# resources.pri: the Store and the shell read tile and logo resources from it.
$priConfig = Join-Path ([IO.Path]::GetTempPath()) "aimonitor-priconfig-$([guid]::NewGuid().ToString('N')).xml"
try {
    & $makepri createconfig /cf $priConfig /dq en-US /o
    if ($LASTEXITCODE -ne 0) { throw 'makepri createconfig failed.' }
    & $makepri new /pr $StageDir /cf $priConfig /of (Join-Path $StageDir 'resources.pri') /o
    if ($LASTEXITCODE -ne 0) { throw 'makepri new failed.' }
}
finally {
    Remove-Item -LiteralPath $priConfig -Force -ErrorAction SilentlyContinue
}
Remove-Item -LiteralPath $marker -Force

# Only the two output files are replaced; the output folder is never cleaned.
if (-not (Test-Path -LiteralPath $OutputDir)) { New-Item -ItemType Directory -Path $OutputDir | Out-Null }
$msix = Join-Path $OutputDir "AIMonitor_${Version}_x64.msix"
$upload = Join-Path $OutputDir "AIMonitor_${Version}_x64.msixupload"
foreach ($old in @($msix, $upload)) { if (Test-Path -LiteralPath $old) { Remove-Item -LiteralPath $old -Force } }
& $makeappx pack /d $StageDir /p $msix /o /h SHA256
if ($LASTEXITCODE -ne 0) { throw 'makeappx pack failed.' }

Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::Open($upload, [IO.Compression.ZipArchiveMode]::Create)
try {
    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $msix, (Split-Path -Leaf $msix))
}
finally {
    $zip.Dispose()
}
Write-Host "  Package: $msix" -ForegroundColor Green
Write-Host "  Upload : $upload" -ForegroundColor Green
