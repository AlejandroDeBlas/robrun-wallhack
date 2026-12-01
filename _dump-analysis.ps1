$j = Get-Content 'C:\Users\Machi\Desktop\IA\robrun-wallhack\dump\script.json' -Raw | ConvertFrom-Json

# Re-serialize first ScriptMetadata entries to see ALL their properties
Write-Output "=== Raw JSON of first 3 ScriptMetadata entries ==="
$j.ScriptMetadata | Select-Object -First 3 | ConvertTo-Json -Compress -Depth 5
