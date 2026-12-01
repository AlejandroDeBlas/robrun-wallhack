$tests = @(
    "2.5.29.37=hex,13,300b060b2b0601050502070303",
    "2.5.29.37=hex300b060b2b0601050502070303",
    "2.5.29.37=300b060b2b0601050502070303",
    "2.5.29.37=base64,13,MAsGCysGAQUFAgcDAw==",
    "2.5.29.37=base64,MAsGCysGAQUFAgcDAw=="
)

foreach ($t in $tests) {
    try {
        $cert = New-SelfSignedCertificate -Type Custom `
            -DnsName "test.driver" `
            -CertStoreLocation "Cert:\CurrentUser\My" `
            -KeyExportPolicy Exportable `
            -KeyAlgorithm "RSA" `
            -KeyLength 2048 `
            -FriendlyName "Test" `
            -TextExtension @($t)
        Write-Output "OK: $t"
        $cert.Extensions | ForEach-Object { Write-Output "  Ext: $($_.OID.Value)" }
    } catch {
        Write-Output "FAIL: $t`n  $($_.Exception.Message.Substring(0,[Math]::Min(100,$_.Exception.Message.Length)))"
    }
}
