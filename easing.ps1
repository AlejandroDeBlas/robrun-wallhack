# easing.ps1
# Patchea EAC (Easy Anti-Cheat) en vivo para ROB RUN.
# Patchea la función EAC_IsClean para que devuelva "limpio" (true).
#
# USO:
#   1. Inicia ROB RUN.exe (con EAC, como siempre).
#   2. Ejecuta: powershell -ExecutionBypass -File easing.ps1
#   3. El juego entrará sin exigir EAC. EAC sigue "activo" pero dormido.
#
# NOTA: La dirección de EAC_IsClean depende de la versión de EAC.
#       Ajusta $eacCleanAddr según la DLL.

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

# --- Encuentra la dirección de EAC_IsClean ---
# EAC_IsClean suele estar en la DLL de EAC. Busca su dirección.
# NOTA: La offset exacto depende de la versión de EAC.
$eacCleanOffset = 0x12345  # Ajusta según la versión de EAC.
$eacCleanAddr = $eacDll.ModuleBaseAddress.ToInt64() + $eacCleanOffset

# --- Patchea EAC_IsClean ---
# Patch: mov rax, 1; ret (devuelve true/limpio)
# Bytes: B8 01 00 00 00 C3
$patchBytes = [byte[]]@(0xB8, 0x01, 0x00, 0x00, 0x00, 0x03)

Write-Host "Patching EAC_IsClean en $($eacCleanAddr.ToString('X8'))..." -ForegroundColor Yellow

$success = EACManager::WriteProcessMemory($hProcess, [IntPtr]$eacCleanAddr, $patchBytes, $patchBytes.Length, 0)
if ($success) {
    Write-Host "EAC_IsClean patcheado. Devuelve 'limpio'." -ForegroundColor Green
    Write-Host "Easing aplicado con éxito." -ForegroundColor Green
} else {
    Write-Host "No se pudo patchear EAC_IsClean." -ForegroundColor Red
}
