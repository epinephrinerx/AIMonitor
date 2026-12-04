<#
.SYNOPSIS
    Install or remove the staged MSIX package for local testing, without a certificate (R-030).

.DESCRIPTION
    Registers artifacts\msix\stage\AppxManifest.xml (loose-file registration). Needs Windows Developer Mode
    (Settings > System > For developers). Build the stage first:
        .\scripts\package-msix.ps1 -StageOnly -Version <VersionPrefix>   (after build_installer.ps1 has published)
    A stage that already went through makepri/makeappx also works.

.PARAMETER Remove
    Remove the package named in installer\msix\store-identity.json.
.PARAMETER StageDir
    Defaults to artifacts\msix\stage.
#>
[CmdletBinding()]
param(
    [switch]$Remove,
    [string]$StageDir = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$Root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (-not $StageDir) { $StageDir = Join-Path $Root 'artifacts\msix\stage' }

if ($Remove) {
    $identity = Get-Content -Raw -LiteralPath (Join-Path $Root 'installer\msix\store-identity.json') | ConvertFrom-Json
    if ([string]::IsNullOrWhiteSpace($identity.IdentityName)) { throw 'store-identity.json has no IdentityName.' }
    Get-AppxPackage -Name $identity.IdentityName | Remove-AppxPackage
    Write-Host "Removed package $($identity.IdentityName) (if it was installed)." -ForegroundColor Green
    return
}

$manifest = Join-Path $StageDir 'AppxManifest.xml'
if (-not (Test-Path -LiteralPath $manifest)) {
    throw "No staged manifest at $manifest. Run scripts\package-msix.ps1 -StageOnly first."
}
Add-AppxPackage -Register $manifest
Write-Host 'Registered. Start AIMonitor from the Start menu. Remove it with: .\scripts\msix-dev-install.ps1 -Remove' -ForegroundColor Green
