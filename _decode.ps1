# Decode the DER hex 300b060b2b0601050502070303
$bytes = [byte[]]@(0x30,0x0b,0x06,0x0b,0x2b,0x06,0x01,0x05,0x05,0x02,0x07,0x03,0x03)
Write-Output "DER bytes:"
for ($i = 0; $i -lt $bytes.Length; $i++) {
    Write-Output "  [$($i)] : $($bytes[$i])"
}

# The structure should be:
# 30 0b  SEQUENCE (11 bytes)
#   06 0b  OID (11 bytes)
#     2b 06 01 05 05 02 07 03 03  = 1.3.6.1.5.5.7.3.3 (Code Signing)

Write-Output "`nDecoded:"
Write-Output "  SEQUENCE length: $($bytes[1])"
Write-Output "  OID length: $($bytes[3])"
Write-Output "  OID bytes: $($bytes[4..12]) -join ','"
