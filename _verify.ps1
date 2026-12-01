$thumbprint = "85D8D26521036A557A26A1057771F66EBE258578"

Write-Output "=== Certificados en TrustedPublisher ==="
Get-ChildItem Cert:\LocalMachine\TrustedPublisher | ForEach-Object {
    if ($_.Thumbprint -eq $thumbprint) {
        Write-Output "  ENCONTRADO: $($_.Thumbprint)"
    }
}

Write-Output "`n=== Verificar firma del driver ==="
$check = Get-AuthenticodeSignature -FilePath "C:\Users\Machi\Desktop\IA\robrun-wallhack\gbhv\gbhv\x64\Debug\gbhv.sys"
Write-Output "Status: $($check.Status)"
Write-Output "StatusMessage: $($check.StatusMessage)"
