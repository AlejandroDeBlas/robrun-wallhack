using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace RobRunWallHack.Memory
{
    /// <summary>
    /// Clase principal para leer la memoria del proceso Rust.
    /// Solo LEE memoria (no modifica), lo que lo hace menos detectable.
    /// Implementa <see cref="IMemoryReader"/> usando kernel32!ReadProcessMemory,
    /// idóneo para procesos sin anti-cheat.
    /// </summary>
    public class MemoryReader : IMemoryReader, IDisposable
    {
        private Process process;
        private IntPtr processHandle;

        // Constantes de Windows para manejo de memoria
        private const uint PROCESS_VM_READ = 0x0010;
        private const uint PROCESS_QUERY_INFORMATION = 0x0400;
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, int bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ReadProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress,
            [Out] byte[] lpBuffer, int dwSize, out int lpReadSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [StructLayout(LayoutKind.Sequential)]
        private struct PROCESS_BASIC_INFORMATION
        {
            public IntPtr ExitStatus;
            public IntPtr PebBaseAddress;
            public IntPtr AffinityMask;
            public IntPtr BasePriority;
            public IntPtr UniqueProcessId;
            public IntPtr InheritedFromUniqueProcessId;
        }

        [DllImport("ntdll.dll")]
        private static extern int NtQueryInformationProcess(
            IntPtr processHandle, int processInformationClass,
            ref PROCESS_BASIC_INFORMATION processInformation,
            int processInformationLength, out int returnLength);

        /// <summary>
        /// Abre el proceso Rust y obtiene el handle necesario para leer su memoria.
        /// </summary>
        public bool StartProcess(string processName)
        {
            Process[] processes = Process.GetProcessesByName(processName);
            if (processes.Length == 0)
                return false;

            process = processes[0];
            for (int i = 1; i < processes.Length; i++)
                processes[i].Dispose();

            processHandle = OpenProcess(PROCESS_VM_READ | PROCESS_QUERY_INFORMATION, 1, (uint)process.Id);
            return processHandle != IntPtr.Zero;
        }

        /// <summary>
        /// Abre el proceso usando el ID directamente.
        /// </summary>
        public bool StartProcess(int processId)
        {
            process = Process.GetProcessById(processId);
            processHandle = OpenProcess(PROCESS_VM_READ | PROCESS_QUERY_INFORMATION, 1, (uint)process.Id);
            return processHandle != IntPtr.Zero;
        }

        /// <summary>
        /// Lee un entero (int32) desde la memoria.
        /// </summary>
        public int ReadInt(IntPtr address)
        {
            byte[] buffer = new byte[4];
            if (TryRead(address, buffer))
                return BitConverter.ToInt32(buffer, 0);
            return 0;
        }

        /// <summary>
        /// Lee un entero corto (int16) desde la memoria.
        /// </summary>
        public short ReadInt16(IntPtr address)
        {
            byte[] buffer = new byte[2];
            if (TryRead(address, buffer))
                return BitConverter.ToInt16(buffer, 0);
            return 0;
        }

        /// <summary>
        /// Lee un puntero (int64 en sistemas de 64 bits) desde la memoria.
        /// </summary>
        public IntPtr ReadIntPtr(IntPtr address)
        {
            byte[] buffer = new byte[8];
            if (TryRead(address, buffer))
                return new IntPtr(BitConverter.ToInt64(buffer, 0));
            return IntPtr.Zero;
        }

        /// <summary>
        /// Lee un float (single) desde la memoria.
        /// </summary>
        public float ReadFloat(IntPtr address)
        {
            byte[] buffer = new byte[4];
            if (TryRead(address, buffer))
                return BitConverter.ToSingle(buffer, 0);
            return 0f;
        }

        /// <summary>
        /// Lee tres floats consecutivos (X, Y, Z) como un Vector3.
        /// </summary>
        public Vector3 ReadVector3(IntPtr address)
        {
            float x = ReadFloat(address);
            float y = ReadFloat(address + 4);
            float z = ReadFloat(address + 8);
            return new Vector3(x, y, z);
        }

        /// <summary>
        /// Lee n bytes consecutivos. Devuelve null si no se pudo leer.
        /// </summary>
        public byte[] ReadBytes(IntPtr address, int count)
        {
            byte[] buffer = new byte[count];
            if (TryRead(address, buffer))
                return buffer;
            return null;
        }

        /// <summary>
        /// Lee desde <paramref name="address"/> usando kernel32!ReadProcessMemory y
        /// registra el código de error de Windows (Marshal.GetLastWin32Error) cuando
        /// la lectura falla. En ROB RUN con EasyAntiCheat este error suele ser
        /// ERROR_ACCESS_DENIED (5) porque EAC elimina el permiso PROCESS_VM_READ de
        /// los handles; en ese caso se recomienda usar <see cref="GbhvMemoryReader"/>.
        /// </summary>
        private bool TryRead(IntPtr address, byte[] buffer)
        {
            bool ok = ReadProcessMemory(processHandle, address, buffer, buffer.Length, out int read);
            if (!ok)
            {
                Console.WriteLine($"[MemoryReader] ReadProcessMemory falló en 0x{address.ToInt64():X8} " +
                                  $"({buffer.Length} B) err={Marshal.GetLastWin32Error()}");
            }
            return ok;
        }

        /// <summary>
        /// Devuelve la dirección base de un módulo cargado (p. ej. GameAssembly.dll).
        /// </summary>
        public IntPtr GetModuleBase(string moduleName)
        {
            int moduleCount = 0;
            try
            {
                foreach (ProcessModule module in process.Modules)
                {
                    moduleCount++;
                    if (string.Equals(module.ModuleName, moduleName, StringComparison.OrdinalIgnoreCase))
                    {
                        IntPtr baseAddress = module.BaseAddress;
                        module.Dispose();
                        return baseAddress;
                    }
                    module.Dispose();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DEBUG] process.Modules lanzó excepción: {ex.Message}");
            }

            Console.WriteLine($"[DEBUG] process.Modules devolvió {moduleCount} módulos. Usando fallback PEB/Ldr...");

            // En apps de la Tienda (UWP/MSIX), Process.Modules puede estar vacía:
            // se recorre el Ldr del PEB para encontrar el mismo módulo.
            return GetModuleBaseFromPeb(moduleName);
        }

        /// <summary>
        /// Resuelve la base de un módulo recorriendo el Ldr del PEB del proceso.
        /// Útil en apps de la Tienda donde Process.Modules puede estar vacía.
        /// </summary>
        private IntPtr GetModuleBaseFromPeb(string moduleName)
        {
            Console.WriteLine($"[DEBUG] handle actual (processHandle)={processHandle} (IsOpen={IsOpen})");
            IntPtr hProcess = OpenProcess(
                PROCESS_QUERY_LIMITED_INFORMATION | PROCESS_VM_READ, 1, (uint)process.Id);
            if (hProcess == IntPtr.Zero)
            {
                Console.WriteLine($"[DEBUG] OpenProcess falló, err={Marshal.GetLastWin32Error()}");
                return IntPtr.Zero;
            }

            try
            {
                PROCESS_BASIC_INFORMATION pbi = default;
                int returnLength;
                int status = NtQueryInformationProcess(
                    hProcess, 0, ref pbi, Marshal.SizeOf<PROCESS_BASIC_INFORMATION>(), out returnLength);

                Console.WriteLine($"[DEBUG] NtQueryInformationProcess status=0x{status:X8} PEB={pbi.PebBaseAddress}");

                if (status != 0 || pbi.PebBaseAddress == IntPtr.Zero)
                    return IntPtr.Zero;

                // PEB + 0x18 -> Ldr (PEB_LDR_DATA).
                IntPtr ldrAddr = IntPtr.Add(pbi.PebBaseAddress, 0x18);
                byte[] ldrBuf = new byte[8];
                int ldrRead;
                bool ldrOk = ReadProcessMemory(processHandle, ldrAddr, ldrBuf, 8, out ldrRead);
                IntPtr ldr = ldrOk ? new IntPtr(BitConverter.ToInt64(ldrBuf, 0)) : IntPtr.Zero;
                Console.WriteLine($"[DEBUG] ReadProcessMemory(processHandle={processHandle}, PEB+0x18) ok={ldrOk} read={ldrRead} err={Marshal.GetLastWin32Error()} Ldr={ldr}");
                if (ldr == IntPtr.Zero)
                {
                    // Reintentar con el handle abierto para el PEB (derechos distintos).
                    bool ldrOk2 = ReadProcessMemory(hProcess, ldrAddr, ldrBuf, 8, out ldrRead);
                    ldr = ldrOk2 ? new IntPtr(BitConverter.ToInt64(ldrBuf, 0)) : IntPtr.Zero;
                    Console.WriteLine($"[DEBUG] ReadProcessMemory(hProcess={hProcess}, PEB+0x18) ok={ldrOk2} read={ldrRead} err={Marshal.GetLastWin32Error()} Ldr={ldr}");
                }
                if (ldr == IntPtr.Zero)
                    return IntPtr.Zero;

                // Cabecera de la lista InLoadOrderModuleList (Ldr + 0x10).
                IntPtr listHead = IntPtr.Add(ldr, 0x10);
                IntPtr entry = ReadIntPtr(listHead);
                Console.WriteLine($"[DEBUG] listHead={listHead} primerEntry={entry}");

                const int maxIterations = 1024;
                int iterations = 0;
                int found = 0;
                while (entry != IntPtr.Zero && entry != listHead && iterations++ < maxIterations)
                {
                    // LDR_DATA_TABLE_ENTRY: DllBase en +0x30, BaseDllName (UNICODE_STRING) en +0x58.
                    IntPtr dllBase = ReadIntPtr(IntPtr.Add(entry, 0x30));
                    string baseName = ReadUnicodeString(IntPtr.Add(entry, 0x58));

                    if (found < 40) // imprimir solo los primeros para no saturar
                        Console.WriteLine($"[DEBUG]   [{found}] base={dllBase}  nombre='{baseName}'");
                    found++;

                    if (!string.IsNullOrEmpty(baseName) &&
                        string.Equals(baseName, moduleName, StringComparison.OrdinalIgnoreCase))
                    {
                        Console.WriteLine($"[DEBUG] Encontrado {moduleName} en base {dllBase}");
                        return dllBase;
                    }

                    entry = ReadIntPtr(entry); // InLoadOrderLinks.Flink -> siguiente módulo.
                }
                Console.WriteLine($"[DEBUG] Recorrido {found} módulos, no se encontró {moduleName}.");
            }
            finally
            {
                CloseHandle(hProcess);
            }

            return IntPtr.Zero;
        }

        /// <summary>
        /// Lee una UNICODE_STRING (p. ej. el nombre de un módulo) desde la memoria.
        /// </summary>
        private string ReadUnicodeString(IntPtr unicodeStringAddress)
        {
            // UNICODE_STRING: Length (ushort) en +0, Buffer (puntero) en +0x08.
            byte[] header = new byte[16];
            if (!ReadProcessMemory(processHandle, unicodeStringAddress, header, 16, out int read) || read < 16)
                return string.Empty;

            ushort length = BitConverter.ToUInt16(header, 0);
            IntPtr bufferPtr = new IntPtr(BitConverter.ToInt64(header, 8));
            if (length == 0 || length > 4096 || bufferPtr == IntPtr.Zero)
                return string.Empty;

            byte[] nameBytes = new byte[length];
            if (!ReadProcessMemory(processHandle, bufferPtr, nameBytes, length, out int nRead) || nRead < length)
                return string.Empty;

            return Encoding.Unicode.GetString(nameBytes, 0, length);
        }

        /// <summary>
        /// Lee una cadena de longitud fija desde la memoria.
        /// </summary>
        public string ReadString(IntPtr address, int length)
        {
            byte[] buffer = new byte[length];
            if (ReadProcessMemory(processHandle, address, buffer, length, out int read))
                return Encoding.UTF8.GetString(buffer, 0, read);
            return string.Empty;
        }

        public bool IsOpen => processHandle != IntPtr.Zero;

        /// <summary>
        /// Identificador (ID) del proceso abierto.
        /// </summary>
        public int Id => process?.Id ?? 0;

        public void Dispose()
        {
            if (processHandle != IntPtr.Zero)
                CloseHandle(processHandle);
            process?.Dispose();
        }
    }
}
