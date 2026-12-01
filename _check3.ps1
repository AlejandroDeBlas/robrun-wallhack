Get-Process powershell -ErrorAction SilentlyContinue |
    Where-Object { $_.StartTime -gt (Get-Date).AddMinutes(-1) } |
    Select-Object Id, StartTime | Format-Table -AutoSize
