$cert = Get-ChildItem Cert:\CurrentUser\My | Where-Object { $_.Thumbprint -eq "85D8D26521036A557A26A1057771F66EBE258578" } | Select-Object -First 1

# Exportar a archivo temporal
$tempCer = "$env:TEMP\gbhv_test.cer"
Export-Certificate -Cert $cert -FilePath $tempCer | Out-Null

# Instalar en almacenes de confianza del equipo
Import-Certificate -FilePath $tempCer -CertStoreLocation "Cert:\LocalMachine\Root" | Out-Null
Import-Certificate -FilePath $tempCer -CertStoreLocation "Cert:\LocalMachine\TrustedPublisher" | Out-Null

# Verificar
Write-Output "Certificados en TrustedPublisher:"
Get-ChildItem Cert:\LocalMachine\TrustedPublisher | Where-Object { $_.Thumbprint -eq "85D8D26521036A557A26A1057771F66EBE258578" } | ForEach-Object {
    Write-Output "  $($_.Thumbprint)"
}

Remove-Item $tempCer
