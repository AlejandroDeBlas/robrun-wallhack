# build_gbhv.ps1
# Compila el driver gbhv (VT-x + EPT hooking) con MSVC.
#
# USO:
#   Ejecuta: powershell -ExecutionBypass -File build_gbhv.ps1
#   Requiere MSVC (Visual Studio) con el toolset WindowsKernelModeDriver10.0.
#
# NOTA: El driver se compila en gbhv\gbhv\x64\Debug\gbhv.sys.

$ErrorActionPreference = 'Simple'

$root = $PSScriptRoot
$proj = Join-Path $root "gbhv\gbhv\gbhv.vcxproj"

# --- Verifica MSBuild ---
$msbuild = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -property installPath 2>$null
if ($msbuild) {
    $vcroot = Join-Path ($msbuild | ForEach-Object { $_ }) "VC\Tools\MSVC"
    $latest = Get-ChildItem ($vcroot + '\*') -Directory | Sort-Object Name -Descending | Select-Object -First 1
    $bin = Join-Path -Path $latest.FullName -ChildPath 'bin'
    $path = "$bin\x86;$bin\amd64"
    $env:Path = $path
}

# --- Busca MSBuild ---
$msbuildExe = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -property installPath 2>$null
if (-not $msbuildExe) {
    Write-Host "No se encontró MSVC con vswhere. Intenta con MSBuild directo." -ForegroundColor Red
    return
}

Write-Host "Compilando gbhv con MSBuild..." -ForegroundColor Yellow
& msbuild $proj /t:build /p:Configuration=Debug /p:Platform=x64 2>&1 | Out-Null
if ($LASTEXITCODE -eq 0) {
    $sys = Join-Path $root "gbhv\gbhv\x64\Debug\gbhv.sys"
    if (Test-Path $sys) {
        Write-Host "Driver compilado: $sys" -ForegroundColor Green
    } else {
        Write-Host "No se generó gbhv.sys. Revisa la salida." -ForegroundColor Red
    }
} else {
    Write-Host "Error al compilar gbhv." -ForegroundColor Red
}
