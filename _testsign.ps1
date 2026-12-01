# Create a cert without -TextExtension
$cert = New-SelfSignedCertificate -Type Custom `
    -DnsName "test.driver" `
    -CertStoreLocation "Cert:\CurrentUser\My" `
    -KeyExportPolicy Exportable `
    -KeyAlgorithm "RSA" `
    -KeyLength 2048 `
    -FriendlyName "Test Signer"

Write-Output "Thumbprint: $($cert.Thumbprint)"
$cert.Extensions | ForEach-Object { Write-Output "  Ext: $($_.OID.Value)" }

# Create a test file
"Hello World" | Set-Content -Path "C:\Users\Machi\Desktop\IA\robrun-wallhack\_test.txt" -Force

# Try to sign it
Set-AuthenticodeSignature -FilePath "C:\Users\Machi\Desktop\IA\robrun-wallhack\_test.txt" -Certificate $cert | Write-Output
$check = Get-AuthenticodeSignature -FilePath "C:\Users\Machi\Desktop\IA\robrun-wallhack\_test.txt"
Write-Output "Status: $($check.Status)"
