$thumbprint = "85D8D26521036A557A26A1057771F66EBE258578"

Write-Output "=== Certificados en Root (CA raíz) ==="
Get-ChildItem Cert:\LocalMachine\Root | ForEach-Object {
    Write-Output "Thumbprint: $($_.Thumbprint)"
    if ($_.Thumbprint -eq $thumbprint) { Write-Output "  -> ENCONTRADO" }
}

Write-Output "`n=== Certificados en TrustedPublisher ==="
Get-ChildItem Cert:\LocalMachine\TrustedPublisher | ForEach-Object {
    Write-Output "Thumbprint: $($_.Thumbprint)"
    if ($_.Thumbprint -eq $thumbprint) { Write-Output "  -> ENCONTRADO" }
}

Write-Output "`n=== Verificar firma del driver ==="
$check = Get-AuthenticodeSignature -FilePath "C:\Users\Machi\Desktop\IA\robrun-wallhack\gbhv\gbhv\x64\Debug\gbhv.sys"
Write-Output "Status: $($check.Status)"
Write-Output "StatusMessage: $($check.StatusMessage)"
