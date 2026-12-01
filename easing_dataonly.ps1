# easing_dataonly.ps1
# Patchea EAC (Easy Anti-Cheat) en vivo para ROB RUN, modo DATA-ONLY.
# En vez de patchear bytes en .text (lo que dispara CoW), sobrescribe el puntero
# del vtable de la instancia del modelo EAC en el heap.
#
# USO:
#   1. Inicia ROB RUN.exe (con EAC, como siempre).
#   2. Ejecuta: powershell -ExecutionBypass -File easing_dataonly.ps1
#   3. El juego entrará sin exigir EAC. EAC sigue "activo" pero dormido.
#
# NOTA: La dirección de la instancia del modelo EAC y el offset del vtable
#       dependen de la versión. Ajusta $eacInstanceAddr y $vtableOffset.

$ErrorActionPreference = 'Simple'

# --- API de Windows ---
Add-Type -TypeDefinition @"
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

public class EACManager
{
    [DllImport("kernel32.dll")]
    public static extern IntPtr OpenProcess(uint dwDesiredAccess, int bInheritHandle, int dwProcessId);

    [DllImport("kernel32.dll")]
    public static extern bool ReadProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, [Out] byte[] lpBuffer, int nSize, int lpReadSize);

    [DllImport("kernel32.dll")]
    public static extern bool WriteProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, int nSize, int lpReadSize);

    [DllImport("kernel32.dll")]
    public static extern bool GetModuleBaseAddress(IntPtr hProcess, string moduleName, out IntPtr address);
}
"@

# --- Encuentra el proceso ROB RUN.exe ---
$proc = Get-Process -Name "ROB RUN" -ErrorAction SilentlyContinue
if (-not $proc) {
    Write-Host "No se encontró 'ROB RUN.exe'. Inicia el juego primero." -ForegroundColor Red
    return
}
Write-Host "Proceso: $($proc.ProcessName) (PID: $($proc.Id))" -ForegroundColor Green

# --- Encuentra la DLL de EAC ---
$eacDll = $proc.Modules | Where-Object { $_.ModuleName -like "*eac*" -or $_.ModuleName -like "*EasyAntiCheat*" }
if (-not $eacDll) {
    Write-Host "No se encontró la DLL de EAC." -ForegroundColor Red
    return
}
Write-Host "DLL de EAC: $($eacDll.ModuleName)" -ForegroundColor Green

# --- Abre el proceso ---
$hProcess = EACManager::OpenProcess(0x0011, 1, $proc.Id)
if ($hProcess -eq [IntPtr]::Zero) {
    Write-Host "No se pudo abrir el proceso." -ForegroundColor Red
    return
}

# --- Data-Only patch ---
# 1. Localiza la instancia del modelo EAC en el heap.
#    NOTA: La dirección exacta depende de la versión. Ajusta $eacInstanceAddr.
$eacInstanceAddr = $eacDll.ModuleBaseAddress.ToInt64() + 0x1000  # Ajusta.

# 2. Encuentra el puntero del vtable en la instancia.
#    El vtable pointer está en el offset 0x0 de la instancia (en la mayoría de clases).
$vtableOffset = 0x0

# 3. Lee el puntero del vtable actual.
$vtablePtrBytes = new-object byte[] 8
$success = EACManager::ReadProcessMemory($hProcess, [IntPtr]$eacInstanceAddr, $vtablePtrBytes, 8, 0)
if (-not $success) {
    Write-Host "No se pudo leer el puntero del vtable." -ForegroundColor Red
    return
}
$vtablePtr = [BitConverter]::ToInt64($vtablePtrBytes, 0)
Write-Host "Vtable actual: $($vtablePtr.ToString('X8'))" -ForegroundColor Yellow

# 4. Busca la versión "limpia" del vtable.
#    NOTA: La dirección de la versión limpia depende de la versión. Ajusta $cleanVtableAddr.
$cleanVtableAddr = $eacDll.ModuleBaseAddress.ToInt64() + 0x2000  # Ajusta.

# 5. Sobrescribe el puntero del vtable en el heap.
$newVtablePtrBytes = [byte[]]([BitConverter]::ToInt64($cleanVtableAddr, 0))
$success = EACManager::WriteProcessMemory($hProcess, [IntPtr]$eacInstanceAddr, $newVtablePtrBytes, 8, 0)
if ($success) {
    Write-Host "Vtable sobrescrito a $($cleanVtableAddr.ToString('X8'))" -ForegroundColor Green
    Write-Host "EAC (data-only) aplicado. No toca .text." -ForegroundColor Green
} else {
    Write-Host "No se pudo sobrescribir el vtable." -ForegroundColor Red
}
