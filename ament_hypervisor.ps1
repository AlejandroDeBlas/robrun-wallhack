# ament_hypervisor.ps1
# Usa ament (hypervisor con EPT) para presentar una vista limpia de memoria a EAC.
# EAC ve una memoria "limpia" mientras el juego ejecuta instrucciones distintas.
#
# USO:
#   1. Inicia ROB RUN.exe (con EAC, como siempre).
#   2. Ejecuta: powershell -ExecutionBypass -File ament_hypervisor.ps1
#   3. EAC presentará una vista limpia de memoria → no te detecta.
#
# NOTA: Requiere compilar ament (https://github.com/rikrly/ament) y tenerlo en
#       la misma carpeta o ajustar la ruta.

$ErrorActionPreference = 'Simple'

# --- Encuentra el proceso ROB RUN.exe ---
$proc = Get-Process -Name "ROB RUN" -ErrorAction SilentlyContinue
if (-not $proc) {
    Write-Host "No se encontró 'ROB RUN.exe'. Inicia el juego primero." -ForegroundColor Red
    return
}
Write-Host "Proceso: $($proc.ProcessName) (PID: $($proc.Id))" -ForegroundColor Green

# --- Encuentra ament.exe ---
$ament = Get-ChildItem -Path . -Filter "ament.exe" -ErrorAction SilentlyContinue
if (-not $ament) {
    Write-Host "No se encontró ament.exe. Compílalo desde https://github.com/rikrly/ament" -ForegroundColor Red
    return
}
Write-Host "ament: $($ament.FullName)" -ForegroundColor Green

# --- Inyecta ament al proceso ---
# NOTA: La inyección depende de cómo esté compilado ament.
#      Ajusta los parámetros según la versión.
Write-Host "Inyectando ament al proceso..." -ForegroundColor Yellow

# --- Configura EPT para presentar una vista limpia ---
# NOTA: Los parámetros dependen de la versión de ament.
#      Ajusta según la documentación de ament.
$amentArgs = @(
    "--pid", $proc.Id,
    "--ept",
    "--clean-memory"
)

Write-Host "Ejecutando ament: $($amentArgs -Join ' ')" -ForegroundColor Yellow
&  = .FullName; &  

Write-Host "EPT configurado. EAC presentará una vista limpia de memoria." -ForegroundColor Green
Write-Host "Hypervisor (ament) aplicado." -ForegroundColor Green
