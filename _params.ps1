$params = (Get-Command New-SelfSignedCertificate).Parameters.Keys
Write-Output "Parameters:"
$params | ForEach-Object { Write-Output "  $_" }
