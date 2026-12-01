$ErrorActionPreference = 'Continue'
$root = "C:\Users\Machi\Desktop\IA\robrun-wallhack\gbhv\gbhv"
Set-Location $root

$ml64 = "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Tools\MSVC\14.44.35207\bin\Hostx64\x64\ml64.exe"
$link = "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Tools\MSVC\14.44.35207\bin\Hostx64\x64\link.exe"

# Assemble .asm files
& $ml64 /c /nologo archdefs.asm 2>&1
"ARCH_EXIT=$LASTEXITCODE"
& $ml64 /c /nologo vmxdefs.asm 2>&1
"VMX_EXIT=$LASTEXITCODE"

# Link everything into gbhv.sys
$linkArgs = @(
    "/DRIVER",
    "/ENTRY:DriverEntry",
    "/SUBSYSTEM:NATIVE",
    "/INCREMENTAL:NO",
    "/FORCE:UNRESOLVED",
    "/DEBUG",
    "/NODEFAULTLIB",
    "/LIBPATH:C:\Program Files (x86)\Windows Kits\10\Lib\10.0.28000.0\km\x64",
"/LIBPATH:C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Tools\MSVC\14.44.35207\lib\x64",
"/LIBPATH:C:\Users\Machi\Desktop\IA\robrun-wallhack\gbhv\gbhv\lib",
    "ntoskrnl.lib",
    "libcmtd.lib",
    "msvcrt.lib",
    "LDE64x64.lib",
    "*.obj"
)
& $link @linkArgs "/OUT:x64\Debug\gbhv.sys" 2>&1
"LINK_EXIT=$LASTEXITCODE"

if (Test-Path "x64\Debug\gbhv.sys") {
    Get-Item "x64\Debug\gbhv.sys" | Select-Object Name, Length, LastWriteTime
} else {
    Write-Host "gbhv.sys NOT created"
}
