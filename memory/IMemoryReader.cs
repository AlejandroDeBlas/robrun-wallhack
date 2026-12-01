using System;

namespace RobRunWallHack.Memory
{
    /// <summary>
    /// Contrato común para leer la memoria del proceso "ROB RUN".
    ///
    /// Permite sustituir la implementación sin tocar el resto del proyecto:
    ///  - <see cref="MemoryReader"/> lee con kernel32!ReadProcessMemory (procesos
    ///    sin anti-cheat).
    ///  - <see cref="GbhvMemoryReader"/> lee a través del hypervisor gbhv
    ///    (CPUID), necesario cuando EasyAntiCheat elimina el permiso
    ///    PROCESS_VM_READ de los handles.
    ///
    /// ESPManager, ESPRenderer y OverlayForm solo consumen <see cref="Player"/>,
    /// así que no se ven afectados por este cambio.
    /// </summary>
    public interface IMemoryReader : IDisposable
    {
        /// <summary>
        /// Indica si el lector tiene abierta una sesión válida para leer.
        /// </summary>
        bool IsOpen { get; }

        /// <summary>
        /// Identificador (ID) del proceso abierto.
        /// </summary>
        int Id { get; }

        /// <summary>
        /// Devuelve la dirección base de un módulo cargado (p. ej. GameAssembly.dll).
        /// </summary>
        /// <param name="moduleName">Nombre del módulo a resolver.</param>
        IntPtr GetModuleBase(string moduleName);

        /// <summary>
        /// Lee n bytes consecutivos desde la dirección indicada.
        /// </summary>
        /// <param name="address">Dirección de inicio.</param>
        /// <param name="count">Número de bytes a leer.</param>
        byte[] ReadBytes(IntPtr address, int count);

        /// <summary>
        /// Lee un entero (int32) desde la dirección indicada.
        /// </summary>
        int ReadInt(IntPtr address);

        /// <summary>
        /// Lee un entero corto (int16) desde la dirección indicada.
        /// </summary>
        short ReadInt16(IntPtr address);

        /// <summary>
        /// Lee un puntero (int64 en sistemas de 64 bits) desde la dirección indicada.
        /// </summary>
        IntPtr ReadIntPtr(IntPtr address);

        /// <summary>
        /// Lee un float (single) desde la dirección indicada.
        /// </summary>
        float ReadFloat(IntPtr address);

        /// <summary>
        /// Lee tres floats consecutivos (X, Y, Z) como un Vector3.
        /// </summary>
        Vector3 ReadVector3(IntPtr address);
    }
}
