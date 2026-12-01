$cert = New-SelfSignedCertificate -Type Custom `
    -DnsName "test.driver" `
    -CertStoreLocation "Cert:\CurrentUser\My" `
    -KeyExportPolicy Exportable `
    -KeyAlgorithm "RSA" `
    -KeyLength 2048 `
    -FriendlyName "Test" `
    -TextExtension @("2.5.29.37=hex300b060b2b0601050502070303")

$eku = $cert.Extensions | Where-Object { $_.OID.Value -eq "2.5.29.37" }
Write-Output "EKU OID.Value: $($eku.OID.Value)"
Write-Output "EKU OID.Id: '$($eku.OID.Id)'"
Write-Output "EKU OID.FriendlyName: $($eku.OID.FriendlyName)"

# Check the raw DER encoding
try {
    $der = $eku.Encode()
    $hex = ($der | ForEach-Object { '{0:X2}' -f $_ }) -join ' '
    Write-Output "DER: $hex"
} catch {
    Write-Output "Cannot encode"
}
