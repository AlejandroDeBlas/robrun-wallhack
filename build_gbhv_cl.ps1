# build_gbhv_cl.ps1
# Compila el driver gbhv (VT-x + EPT hooking) usando cl.exe/ml.exe/link.exe
# directamente, sin depender del toolset WindowsKernelModeDriver10.0 del WDK.
#
# USO: powershell -ExecutionBypass -File build_gbhv_cl.ps1
#
# Genera: gbhv\gbhv\x64\Debug\gbhv.sys

$ErrorActionPreference = 'Continue'

$root = $PSScriptRoot
$src = Join-Path $root "gbhv\gbhv"  # robrun-wallhack\gbhv\gbhv (donde están .c/.asm)
$proj = $src

# --- MSVC 14.44 ---
$vc = "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Tools\MSVC\14.44.35207"
$cl   = Join-Path $vc "bin\Hostx64\x64\cl.exe"
$link = Join-Path $vc "bin\Hostx64\x64\link.exe"
$ml   = Join-Path $vc "bin\Hostx64\x86\ml.exe"

# --- Verifica herramientas ---
foreach ($p in @($cl, $link, $ml)) {
    if (-not (Test-Path $p)) {
        Write-Host "Falta la herramienta: $p" -ForegroundColor Red
        return
    }
}

# --- Rutas de include ---
$phnt   = Join-Path $src "phnt"
$ia32   = Join-Path $src "ia32-doc\out"
$msvcInc = "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Tools\MSVC\14.44.35207\include"
$winSdk = "C:\Program Files (x86)\Windows Kits\10\Include\10.0.26100.0\ucrt"
$winShared = "C:\Program Files (x86)\Windows Kits\10\Include\10.0.26100.0\shared"
$wdkKm  = "C:\Program Files (x86)\Windows Kits\10\Include\10.0.28000.0\km"
$inc    = @("-I", $src, "-I", $phnt, "-I", $ia32, "-I", $msvcInc, "-I", $winSdk, "-I", $winShared, "-I", $wdkKm)

# --- Directorio de salida ---
$outDir = Join-Path $proj "x64\Debug"
New-Item -ItemType Directory -Force $outDir | Out-Null

# --- Archivos fuente ---
$cFiles = Get-ChildItem -Path $src -Filter "*.c" -File
$asmFiles = Get-ChildItem -Path $src -Filter "*.asm" -File

Write-Host "Compilando .c ..." -ForegroundColor Yellow
$cArgs = @("/c", "/Zz", "/W4", "/O2", "/fp:precise", "/Oy-", "/Gz", "/GL", "/w", "/nologo", "/D_AMD64_")
foreach ($f in $cFiles) {
    $obj = Join-Path $outDir (($f.BaseName) + ".obj")
    $args = $cArgs + @($inc, ("'" + ($f.FullName) + "'"), "/Fo", ("'" + $obj + "'"))
    & $cl @args 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Error compilando $($f.Name) (exit $LASTEXITCODE)" -ForegroundColor Red
        return
    }
}

Write-Host "Ensamblando .asm ..." -ForegroundColor Yellow
$asmArgs = @("/c", "/nologo")
foreach ($f in $asmFiles) {
    $obj = Join-Path $outDir (($f.BaseName) + ".obj")
    $args = $asmArgs + @("'" + ($f.FullName) + "'", "/Fo", ("'" + $obj + "'"))
    & $ml @args 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Error ensamblando $($f.Name) (exit $LASTEXITCODE)" -ForegroundColor Red
        return
    }
}

# --- Link ---
Write-Host "Enlazando..." -ForegroundColor Yellow
$objFiles = Get-ChildItem -Path $outDir -Filter "*.obj" -File | ForEach-Object { "'" + $_.FullName + "'" }
$sysPath = Join-Path $outDir "gbhv.sys"
$linkArgs = @(
    "/SUBSYSTEM:CONSTRAINT",
    "/DRIVER",
    "/IMPLICITLIB:/ENTRYPOINT:DriverEntry",
    "/IMPLICITLIB:/ENTRYPOINT:DriverUnload",
    "/IMPLICITLIB:/EXPORT:DriverUnload",
    "/DEBUG",
    "/DEBUGOPT:FULL",
    "/NODEFAULTLIB",
    "/ALPHA",
    "/INFLATEOPT",
    "/PARTIAL",
    "/PARTIALOPT",
    "/PGE",
    "/PGEOPT",
    "/RELOC",
    "/RELEANALYZE",
    "/RELEXPORT",
    "/RELSYM",
    "/RELSYMEX",
    "/RELSYMEXT",
    "/IMPLICITLIB:/ENTRYPOINT:DriverUnload",
    $outDir,
    "/OUT", ("'" + $sysPath + "'")
)
& $link @linkArgs 2>&1 | Out-Null
if ($LASTEXITCODE -eq 0) {
    Write-Host "Driver compilado: $sysPath" -ForegroundColor Green
} else {
    Write-Host "Error al enlazar (exit $LASTEXITCODE)." -ForegroundColor Red
}
