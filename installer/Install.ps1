<#
  Installs Granny View from the release folder (Install.cmd runs this).
  1. Trusts GrannyView.cer in Local Machine > Trusted People (one administrator prompt).
  2. Installs (or updates) the .msix for the current user, not the administrator.
  3. Starts the app, so the sun appears next to the clock.
#>
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$cer  = Join-Path $here 'GrannyView.cer'
$msix = Get-ChildItem -Path $here -Filter 'GrannyView_*.msix' | Sort-Object Name | Select-Object -Last 1

try {
    if (-not (Test-Path $cer)) { throw "GrannyView.cer is missing next to this script." }
    if (-not $msix) { throw "The GrannyView .msix file is missing next to this script." }

    $thumb = (New-Object System.Security.Cryptography.X509Certificates.X509Certificate2 $cer).Thumbprint
    if (-not (Test-Path "Cert:\LocalMachine\TrustedPeople\$thumb")) {
        Write-Host 'Step 1/3: trusting the Granny View certificate (Windows will ask for permission)...'
        $cmd = "Import-Certificate -FilePath '$cer' -CertStoreLocation Cert:\LocalMachine\TrustedPeople | Out-Null"
        $p = Start-Process powershell.exe -Verb RunAs -Wait -PassThru `
            -ArgumentList '-NoProfile', '-ExecutionPolicy', 'Bypass', '-Command', $cmd
        if ($p.ExitCode -ne 0 -or -not (Test-Path "Cert:\LocalMachine\TrustedPeople\$thumb")) {
            throw 'The certificate was not installed (permission was refused?).'
        }
    } else {
        Write-Host 'Step 1/3: certificate already trusted.'
    }

    Write-Host "Step 2/3: installing $($msix.Name)..."
    Get-Process GrannyView -ErrorAction SilentlyContinue | Stop-Process -Force
    Add-AppxPackage -Path $msix.FullName -ForceUpdateFromAnyVersion

    Write-Host 'Step 3/3: starting Granny View...'
    $pkg = Get-AppxPackage -Name GrannyView
    Start-Process "shell:AppsFolder\$($pkg.PackageFamilyName)!App"

    Write-Host ''
    Write-Host 'Done! Look for the sun next to the clock. / !סיום - השמש מופיעה ליד השעון'
}
catch {
    Write-Host ''
    Write-Host "Installation failed: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
