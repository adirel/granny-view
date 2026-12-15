<#
.SYNOPSIS
  Creates the self-signed certificate used to sign the Granny View MSIX package.

.DESCRIPTION
  The certificate subject must match Publisher="CN=adirel" in src/GrannyView/Package.appxmanifest.
  It is created in your CurrentUser\My store and exported as GrannyView.cer (public part only),
  which is what gets installed on Granny's PC. The private key never leaves this machine and the
  .pfx is never committed (see .gitignore).

.EXAMPLE
  ./scripts/New-DevCert.ps1
  dotnet publish src/GrannyView -c Release -p:Platform=x64 -p:GenerateAppxPackageOnBuild=true `
      -p:AppxPackageSigningEnabled=true -p:PackageCertificateThumbprint=<thumbprint printed below>
#>
param(
    [string]$OutFolder = (Join-Path $PSScriptRoot '..\AppPackages')
)

$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force -Path $OutFolder | Out-Null

$cert = New-SelfSignedCertificate `
    -Type Custom `
    -Subject 'CN=adirel' `
    -KeyUsage DigitalSignature `
    -FriendlyName 'Granny View package signing' `
    -CertStoreLocation 'Cert:\CurrentUser\My' `
    -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}') `
    -NotAfter (Get-Date).AddYears(5)

$cer = Join-Path $OutFolder 'GrannyView.cer'
Export-Certificate -Cert $cert -FilePath $cer | Out-Null

Write-Host "Certificate thumbprint: $($cert.Thumbprint)"
Write-Host "Public certificate:     $cer"
