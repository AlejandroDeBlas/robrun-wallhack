# Script que se re-ejecuta como administrador para instalar certificado y activar testsigning
$thumbprint = "85D8D26521036A557A26A1057771F66EBE258578"

# Verificar si ya estamos como admin
$isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

if (-not $isAdmin) {
    Write-Output "Elevando a administrador..."
    Start-Process -FilePath "powershell.exe" -ArgumentList "-noprofile -File `"$args[0]`"" -Verb runAs
    exit
}

Write-Output "=== Modo administrador activo ==="

# Instalar certificado
$tempCer = "$env:TEMP\gbhv_test.cer"
Export-Certificate -Cert (Get-ChildItem Cert:\CurrentUser\My | Where-Object { $_.Thumbprint -eq $thumbprint }) -FilePath $tempCer | Out-Null
Import-Certificate -FilePath $tempCer -CertStoreLocation "Cert:\LocalMachine\Root" | Out-Null
Import-Certificate -FilePath $tempCer -CertStoreLocation "Cert:\LocalMachine\TrustedPublisher" | Out-Null
Remove-Item $tempCer
Write-Output "Certificado instalado en almacenes de confianza"

# Activar testsigning
bcdedit /set testsigning on
Write-Output "Testsigning activado (requiere reinicio)"
