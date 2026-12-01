$ErrorActionPreference = 'Continue'
$cl = "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Tools\MSVC\14.44.35207\bin\Hostx64\x64\cl.exe"
$inc = @(
    "-I.",
    "-Iphnt",
    "-Iia32-doc\out",
    "-I""C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Tools\MSVC\14.44.35207\include""",
    "-I""C:\Program Files (x86)\Windows Kits\10\Include\10.0.26100.0\ucrt""",
    "-I""C:\Program Files (x86)\Windows Kits\10\Include\10.0.26100.0\shared""",
    "-I""C:\Program Files (x86)\Windows Kits\10\Include\10.0.28000.0\km"""
)
$cFiles = @("entry.c","arch.c","ept.c","exit.c","os_nt.c","util.c","vmcs.c","vmm.c","vmx.c")
foreach ($f in $cFiles) {
    & $cl /c /O2 /nologo /D_AMD64_ @inc $f 2>&1 | Select-Object -Last 3
    "FILE=$f EXIT=$LASTEXITCODE"
}
