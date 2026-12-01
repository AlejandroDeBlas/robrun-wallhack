Get-Process | Select-Object -ExpandProperty ProcessName | Sort-Object -Unique |
    Where-Object { $_ -match 'ROB|Rob|run' }
