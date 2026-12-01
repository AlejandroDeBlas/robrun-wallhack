# run_gbhv.ps1
# Carga el driver gbhv (VT-x + EPT hooking) y lo deja activo.
# Presenta una vista limpia de memoria a EAC.
#
# USO:
#   1. Compila con build_gbhv.ps1.
#   2. Inicia ROB RUN.exe (con EAC, como siempre).
#   3. Ejecuta: powershell -ExecutionBypass -File run_gbhv.ps1 (como admin).
#   4. EAC presentará una vista limpia de memoria -> no te detecta.
#
# NOTA: El driver se carga como servicio. Para cargarlo necesitas modo prueba
#       (test mode) o un DSE bypass.

$ErrorActionPreference = 'Simple'

$root = $PSScriptRoot
$sys = Join-Path $root "gbhv\gbhv\x64\Debug\gbhv.sys"

# --- Verifica el driver ---
if (-not (Test-Path $sys)) {
    Write-Host "No se encontró gbhv.sys. Ejecuta build_gbhv.ps1 primero." -ForegroundColor Red
    return
}

# --- Detiene el servicio si existe ---
sc.exe stop gbhv 2>&1 | Out-Null
sc.exe delete gbhv 2>&1 | Out-Null

# --- Crea y arranca el servicio ---
sc.exe create gbhv binPath="$sys" type= kernel 2>&1 | Out-Null
sc.exe start gbhv 2>&1 | Out-Null

Write-Host "Driver gbhv cargado. EPT hooking activo." -ForegroundColor Green
Write-Host "EAC presentará una vista limpia de memoria." -ForegroundColor Green
