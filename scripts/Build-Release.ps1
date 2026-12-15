<#
.SYNOPSIS
  Builds the signed Granny View package and the release zip (msix + cer + installer).
.EXAMPLE
  ./scripts/Build-Release.ps1 -Thumbprint <thumbprint from New-DevCert.ps1>
#>
param(
    [Parameter(Mandatory)][string]$Thumbprint,
    [string]$OutFolder = (Join-Path $PSScriptRoot '..\AppPackages')
)
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..')
[xml]$manifest = Get-Content (Join-Path $root 'src\GrannyView\Package.appxmanifest')
$version = $manifest.Package.Identity.Version

$pkgDir = Join-Path $OutFolder 'packages\'
dotnet publish (Join-Path $root 'src\GrannyView') -c Release -p:Platform=x64 `
    -p:GenerateAppxPackageOnBuild=true -p:AppxPackageSigningEnabled=true `
    -p:PackageCertificateThumbprint=$Thumbprint -p:AppxPackageDir=$pkgDir
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

$msix = Get-ChildItem $pkgDir -Recurse -Filter "GrannyView_${version}_x64.msix" | Select-Object -First 1
$stage = Join-Path $OutFolder "GrannyView-$version"
Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Path $stage | Out-Null
Copy-Item $msix.FullName, (Join-Path $root 'installer\Install.cmd'), (Join-Path $root 'installer\Install.ps1') $stage
Export-Certificate -Cert "Cert:\CurrentUser\My\$Thumbprint" -FilePath (Join-Path $stage 'GrannyView.cer') | Out-Null

$zip = Join-Path $OutFolder "GrannyView-$version-x64.zip"
Remove-Item $zip -ErrorAction SilentlyContinue
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip
Write-Host "Release zip: $zip"
