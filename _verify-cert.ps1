Get-ChildItem Cert:\CurrentUser\My | Where-Object { $_.Subject -like '*GBHV*' } | ForEach-Object {
    Write-Output "Thumbprint: $($_.Thumbprint)"
    Write-Output "Subject:    $($_.Subject)"
    Write-Output "EKU:"
    $_.EnhancedKeyUsageList | ForEach-Object { Write-Output "  - $($_.ObjectId)" }
    Write-Output "DER EKU:    $((($_.Extensions | Where-Object { $_.Oid.Value -eq '2.5.29.37' }).RawData | ForEach-Object { $_.ToString('x2') }) -join '')"
}
