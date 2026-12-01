Get-Process powershell -ErrorAction SilentlyContinue |
    Where-Object { $_.StartTime -gt (Get-Date).AddMinutes(-10) } |
    Stop-Process -Force

Write-Output "Procesos elevados cancelados"
