param(
    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Release',
    [string] $RuntimeIdentifier = 'win-x64',
    [string] $OutputDirectory = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$scriptDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = Split-Path -Parent $scriptDirectory
$project = Join-Path $repoRoot 'src\ConfigSnap.Desktop\ConfigSnap.Desktop.csproj'
$version = '0.2.0'

if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $OutputDirectory = Join-Path $repoRoot 'release\publish'
}

$OutputDirectory = [System.IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $OutputDirectory) {
    [System.IO.Directory]::Delete($OutputDirectory, $true)
}
[System.IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null

Write-Host "Publishing Tesselware ConfigSnap $version for $RuntimeIdentifier"
$publishArguments = @(
    $project,
    '--configuration', $Configuration,
    '--runtime', $RuntimeIdentifier,
    '--self-contained', 'false',
    '--output', $OutputDirectory,
    '-p:PublishSingleFile=true',
    '-p:IncludeNativeLibrariesForSelfExtract=true',
    '-p:DebugType=None',
    '-p:DebugSymbols=false'
)
& dotnet publish @publishArguments

$metadata = [ordered]@{
    Product = 'Tesselware ConfigSnap'
    Version = $version
    Runtime = $RuntimeIdentifier
    Configuration = $Configuration
    Framework = 'net8.0-windows'
    SelfContained = $false
    GeneratedAtUtc = [DateTime]::UtcNow.ToString('O')
}
$metadata | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $OutputDirectory 'publish-metadata.json')
Write-Host "Published files are in $OutputDirectory"

