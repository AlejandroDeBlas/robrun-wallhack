# run_hypervisor.ps1
# Ejecuta el hypervisor momo5502/hypervisor contra ROB RUN.
# Presenta una vista limpia de memoria a EAC mediante EPT hooking.
#
# USO:
#   1. Inicia ROB RUN.exe (con EAC, como siempre).
#   2. Ejecuta: powershell -ExecutionBypass -File run_hypervisor.ps1
#   3. El hypervisor patchea ROB RUN mediante EPT → EAC no te detecta.
#
# NOTA: Requiere haber compilado con build_hypervisor.ps1.

$ErrorActionPreference = 'Simple'

$root = $PSScriptRoot
$runner = Join-Path $root "hypervisor\build\Debug\runner.exe"

# --- Verifica el runner ---
if (-not (Test-Path $runner)) {
    Write-Host "No se encontró el runner. Ejecuta build_hypervisor.ps1 primero." -ForegroundColor Red
    return
}

# --- Encuentra el proceso ROB RUN.exe ---
$proc = Get-Process -Name "ROB RUN" -ErrorAction SilentlyContinue
if (-not $proc) {
    Write-Host "No se encontró 'ROB RUN.exe'. Inicia el juego primero." -ForegroundColor Red
    return
}
Write-Host "Proceso: $($proc.ProcessName) (PID: $($proc.Id))" -ForegroundColor Green

# --- Ejecuta el hypervisor ---
Write-Host "Ejecutando hypervisor contra PID $($proc.Id)..." -ForegroundColor Yellow
& $runner

Write-Host "Hypervisor (mom5502/hypervisor) aplicado. EAC presentará vista limpia." -ForegroundColor Green
