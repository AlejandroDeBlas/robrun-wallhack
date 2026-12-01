$thumbprint = "85D8D26521036A557A26A1057771F66EBE258578"

# Verificar si ya estamos como admin
$isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

if (-not $isAdmin) {
    Write-Output "Elevando a administrador..."
    Start-Process -FilePath "powershell.exe" -ArgumentList "-noprofile -File `"$args[0]`"" -Verb runAs
    exit
}

Write-Output "=== Modo activo: $($env:USERNAME) ==="

# Exportar certificado a CER
$userCert = Get-ChildItem Cert:\CurrentUser\My | Where-Object { $_.Thumbprint -eq $thumbprint } | Select-Object -First 1
if (-not $userCert) {
    Write-Output "Certificado no encontrado en User Store"
    exit 1
}

$cerPath = "$env:TEMP\gbhv.cer"
Export-Certificate -Cert $userCert -FilePath $cerPath | Out-Null

# Instalar en Root y TrustedPublisher
Import-Certificate -FilePath $cerPath -CertStoreLocation "Cert:\LocalMachine\Root" | Out-Null
Import-Certificate -FilePath $cerPath -CertStoreLocation "Cert:\LocalMachine\TrustedPublisher" | Out-Null
Remove-Item $cerPath

Write-Output "Certificado instalado en LocalMachine"

# Verificar
Get-ChildItem Cert:\LocalMachine\TrustedPublisher | Where-Object { $_.Thumbprint -eq $thumbprint } | ForEach-Object {
    Write-Output "  ENCONTRADO en TrustedPublisher: $($_.Thumbprint)"
}
