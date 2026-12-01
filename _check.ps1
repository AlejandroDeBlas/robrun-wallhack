$thumb = "85D8D26521036A557A26A1057771F66EBE258578"

Write-Output "=== Root ==="
Get-ChildItem Cert:\LocalMachine\Root | Where-Object { $_.Thumbprint -eq $thumb } | ForEach-Object { Write-Output "  ENCONTRADO EN ROOT: $($_.Thumbprint)" }

Write-Output "`n=== TrustedPublisher ==="
Get-ChildItem Cert:\LocalMachine\TrustedPublisher | Where-Object { $_.Thumbprint -eq $thumb } | ForEach-Object { Write-Output "  ENCONTRADO EN TrustedPublisher: $($_.Thumbprint)" }

Write-Output "`n=== Firma del driver ==="
$check = Get-AuthenticodeSignature -FilePath "C:\Users\Machi\Desktop\IA\robrun-wallhack\gbhv\gbhv\x64\Debug\gbhv.sys"
Write-Output "Status: $($check.Status)"
Write-Output "Mensaje: $($check.StatusMessage)"
