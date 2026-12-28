param(
    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Release',
    [string] $RuntimeIdentifier = 'win-x64',
    [string] $Version = '0.2.0'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$scriptDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = Split-Path -Parent $scriptDirectory
$packageScript = Join-Path $scriptDirectory 'package.ps1'
$issFile = Join-Path $repoRoot 'installer\ConfigSnap.iss'
$outputDirectory = Join-Path $repoRoot 'release\installer'
$portableRoot = Join-Path $repoRoot "release\portable\Tesselware-ConfigSnap-$Version-$RuntimeIdentifier"
$portableZip = Join-Path $repoRoot "release\Tesselware-ConfigSnap-$Version-$RuntimeIdentifier.zip"

& $packageScript -Configuration $Configuration -RuntimeIdentifier $RuntimeIdentifier -Version $Version
[System.IO.Directory]::CreateDirectory($outputDirectory) | Out-Null

$iscc = Get-Command iscc -ErrorAction SilentlyContinue
if ($null -eq $iscc) {
    $knownPaths = @(
        'C:\Program Files (x86)\Inno Setup 6\ISCC.exe',
        'C:\Program Files\Inno Setup 6\ISCC.exe'
    )
    $iscc = $knownPaths | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
}

if ([string]::IsNullOrWhiteSpace([string]$iscc)) {
    Write-Warning 'Inno Setup compiler not found. The .iss source and portable ZIP are ready.'
    Write-Host "Portable package: $portableZip"
    exit 0
}

$isccPath = if ($iscc -is [System.Management.Automation.CommandInfo]) { $iscc.Source } else { [string]$iscc }
$installerArguments = @(
    "/DAppVersion=$Version",
    "/DSourceDir=$portableRoot",
    "/DOutputDir=$outputDirectory",
    $issFile
)
& $isccPath @installerArguments
if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup failed with exit code $LASTEXITCODE"
}

Write-Host "Installer created in $outputDirectory"

