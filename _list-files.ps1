Get-ChildItem 'C:\Users\Machi\Desktop\IA\robrun-wallhack' -Recurse -File |
    Where-Object { $_.Extension -in '.json','.xml','.txt','.csv','.md' } |
    Select-Object FullName, Length |
    Format-Table -AutoSize
