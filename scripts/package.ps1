param(
    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Release',
    [string] $RuntimeIdentifier = 'win-x64',
    [string] $Version = '0.1.0'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$scriptDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = Split-Path -Parent $scriptDirectory
$publishScript = Join-Path $scriptDirectory 'publish.ps1'
$publishDirectory = Join-Path $repoRoot 'release\publish'
$packageName = "Tesselware-ConfigSnap-$Version-$RuntimeIdentifier"
$stagingDirectory = Join-Path $repoRoot "release\portable\$packageName"
$zipPath = Join-Path $repoRoot "release\$packageName.zip"

& $publishScript -Configuration $Configuration -RuntimeIdentifier $RuntimeIdentifier -OutputDirectory $publishDirectory

if (Test-Path -LiteralPath $stagingDirectory) {
    [System.IO.Directory]::Delete($stagingDirectory, $true)
}
[System.IO.Directory]::CreateDirectory($stagingDirectory) | Out-Null

Copy-Item -Path (Join-Path $publishDirectory '*') -Destination $stagingDirectory -Recurse -Force
Copy-Item -LiteralPath (Join-Path $repoRoot 'README.md') -Destination $stagingDirectory -Force
Copy-Item -LiteralPath (Join-Path $repoRoot 'LICENSE') -Destination $stagingDirectory -Force
Copy-Item -LiteralPath (Join-Path $repoRoot 'PRIVACY.md') -Destination $stagingDirectory -Force

if (Test-Path -LiteralPath $zipPath) {
    [System.IO.File]::Delete($zipPath)
}
Compress-Archive -Path (Join-Path $stagingDirectory '*') -DestinationPath $zipPath -CompressionLevel Optimal

Write-Host "Portable ZIP created at $zipPath"
