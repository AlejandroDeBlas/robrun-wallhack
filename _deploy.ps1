$thumb = "85D8D26521036A557A26A1057771F66EBE258578"
$sysPath = "C:\Users\Machi\Desktop\IA\robrun-wallhack\gbhv\gbhv\x64\Debug\gbhv.sys"

$isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

if (-not $isAdmin) {
    Write-Output "Elevando a administrador..."
    Start-Process -FilePath "powershell.exe" -ArgumentList "-noprofile -File `"$args[0]`"" -Verb runAs
    exit
}

Write-Output "=== Modo Administrador activo ==="

# 1. Instalar certificado en LocalMachine
$cert = Get-ChildItem "Cert:\CurrentUser\My\$thumb"
$cerPath = "$env:TEMP\gbhv_signing.cer"
Export-Certificate -Cert $cert -FilePath $cerPath | Out-Null
Import-Certificate -FilePath $cerPath -CertStoreLocation "Cert:\LocalMachine\Root" | Out-Null
Import-Certificate -FilePath $cerPath -CertStoreLocation "Cert:\LocalMachine\TrustedPublisher" | Out-Null
Remove-Item $cerPath

Write-Output "Root: $(Test-Path "Cert:\LocalMachine\Root\$thumb")"
Write-Output "TrustedPublisher: $(Test-Path "Cert:\LocalMachine\TrustedPublisher\$thumb")"

# 2. Verificar firma del driver
$check = Get-AuthenticodeSignature -FilePath $sysPath
Write-Output "Estado firma: $($check.Status)"
Write-Output "Mensaje: $($check.StatusMessage)"

# 3. Habilitar Test Signing
bcdedit /set testsigning on
Write-Output "TestSigning activado"
