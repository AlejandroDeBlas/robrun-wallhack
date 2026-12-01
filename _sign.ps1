$sysPath = "C:\Users\Machi\Desktop\IA\robrun-wallhack\gbhv\gbhv\x64\Debug\gbhv.sys"

# 1. Crear certificado autofirmado con EKU de Code Signing
$cert = New-SelfSignedCertificate `
    -Subject "CN=GBHV Test Driver" `
    -Type CodeSigningCert `
    -KeyAlgorithm RSA `
    -KeyLength 2048 `
    -HashAlgorithm SHA256 `
    -CertStoreLocation "Cert:\CurrentUser\My"

Write-Output "Thumbprint: $($cert.Thumbprint)"
Write-Output "EKU:"
$cert.EnhancedKeyUsageList | ForEach-Object { Write-Output "  $($_.ObjectId) - $($_.FriendlyName)" }

# 2. Verificar DER de la EKU
$ekuExt = $cert.Extensions | Where-Object { $_.Oid.Value -eq "2.5.29.37" }
$der = ($ekuExt.RawData | ForEach-Object { $_.ToString("x2") }) -join ""
Write-Output "EKU DER: $der"

# 3. Firmar el driver
Set-AuthenticodeSignature -FilePath $sysPath -Certificate $cert -HashAlgorithm SHA256
$check = Get-AuthenticodeSignature -FilePath $sysPath
Write-Output "Status: $($check.Status)"
Write-Output "Hash: $($check.Hash)"
