$thumb = "85D8D26521036A557A26A1057771F66EBE258578"
$cert = Get-ChildItem "Cert:\CurrentUser\My\$thumb"
Export-Certificate -Cert $cert -FilePath "$env:TEMP\gbhv.cer" | Out-Null

Import-Certificate -FilePath "$env:TEMP\gbhv.cer" -CertStoreLocation "Cert:\LocalMachine\Root"
Import-Certificate -FilePath "$env:TEMP\gbhv.cer" -CertStoreLocation "Cert:\LocalMachine\TrustedPublisher"

Write-Output "Certificado instalado en LocalMachine\Root y LocalMachine\TrustedPublisher"
