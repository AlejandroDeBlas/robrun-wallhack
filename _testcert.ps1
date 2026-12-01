# Test creating a cert with code signing extension
try {
    $cert = New-SelfSignedCertificate -Type Custom `
        -DnsName "gbhv.driver" `
        -CertStoreLocation "Cert:\CurrentUser\My" `
        -KeyExportPolicy Exportable `
        -KeyAlgorithm "RSA" `
        -KeyLength 2048 `
        -FriendlyName "GBHV Driver Signer"
    Write-Output "SUCCESS: $($cert.Thumbprint)"
} catch {
    Write-Output "ERROR: $_"
}
