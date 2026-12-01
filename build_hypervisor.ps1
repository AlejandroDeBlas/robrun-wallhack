# build_hypervisor.ps1
# Compila el hypervisor momo5502/hypervisor (VT-x + EPT hooking) y lo pone listo.
#
# USO:
#   1. Ejecuta: powershell -ExecutionBypass -File build_hypervisor.ps1
#   2. Esto compila el runner (bin\Debug\runner.exe) y el driver.
#   3. Luego ejecita run_hypervisor.ps1 para patchear ROB RUN.
#
# NOTA: Requiere CMake (>= 3.20) y MSVC. Verifica con cmake --version.

$ErrorActionPreference = 'Simple'

$root = $PSScriptRoot
$src = Join-Path $root "hypervisor\src"

# --- Verifica CMake ---
if (-not (Get-Command cmake -ErrorAction SilentlyContinue)) {
    Write-Host "No se encontró cmake. Instálalo desde https://cmake.org/download/" -ForegroundColor Red
    return
}
Write-Host "CMake: $(cmake --version)" -ForegroundColor Green

# --- Configura build ---
$buildDir = Join-Path $root "hypervisor\build"
if (-not (Test-Path $buildDir)) {
    New-Item -ItemType Directory -Path $buildDir | Out-Null
}

Write-Host "Configurando build con CMake..." -ForegroundColor Yellow
& cmake -S $src -B $buildDir 2>&1 | Out-Null

# --- Compila ---
Write-Host "Compilando..." -ForegroundColor Yellow
$exitCode = & cmake --build $buildDir --config Debug 2>&1 | Out-Null
if ($LASTEXITCODE -eq 0) {
    Write-Host "Compilación completada." -ForegroundColor Green
    $runner = Join-Path $buildDir "Debug\runner.exe"
    if (Test-Path $runner) {
        Write-Host "Runner: $runner" -ForegroundColor Green
    }
} else {
    Write-Host "Error al compilar." -ForegroundColor Red
}
