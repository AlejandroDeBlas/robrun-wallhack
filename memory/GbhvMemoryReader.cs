using System;
using System.Runtime.InteropServices;
using System.Text;

namespace RobRunWallHack.Memory
{
    /// <summary>
    /// Lector de memoria que se comunica con el hypervisor gbhv (Intel VT-x,
    /// estilo SimpleVisor) a través de CPUID, sin usar kernel32!ReadProcessMemory
    /// ni DeviceIoControl.
    ///
    /// El driver SimpleVisor ya configura un EPT de identidad (GPA == HPA), por lo
    /// que el invitado (Windows) puede acceder a toda la memoria física sin
    /// VM-extras. No obstante, para leer la memoria VIRTUAL de "ROB RUN"
    /// necesitamos su CR3 (DirectoryTableBase) y recorrer su arbol de paginas de
    /// 4 niveles. Este lector obtiene ese CR3 (y el PEB) mediante el subcomando
    /// CMD_ATTACH_PROCESS y lee la memoria mediante CMD_READ_VIRTUAL, que copia los
    /// bytes en un buffer fijado directamente desde Ring -1.
    /// </summary>
    public class GbhvMemoryReader : IMemoryReader
    {
        // Leaf y sub-función reservadas del hypervisor (deben coincir con mem.h).
        private const ulong CPUID_FUNCTION_ID = 0x13371337UL;
        private const ulong CPUID_SUBFUNCTION_ID = 0xCAFEBABEUL;

        // Desplazamientos dentro del PEB / LDR_DATA_TABLE_ENTRY (x64, IL2CPP).
        private const int PEB_LDR_OFFSET = 0x18;      // PEB -> PEB_LDR_DATA.
        private const int LDR_LIST_OFFSET = 0x10;     // PEB_LDR_DATA -> InLoadOrderModuleList.
        private const int LDR_DLBASE_OFFSET = 0x30;   // LDR_DATA_TABLE_ENTRY -> DllBase.
        private const int LDR_BASEDLLNAME_OFFSET = 0x58; // LDR_DATA_TABLE_ENTRY -> BaseDllName (UNICODE_STRING).
        private const int UNICODE_STRING_BUFFER_OFFSET = 0x08; // UNICODE_STRING -> Buffer (relativo a la estructura).

        private readonly int _pid;
        private IntPtr _cr3;          // CR3 (DirectoryTableBase) del proceso.
        private IntPtr _peb;          // Base del PEB del proceso.
        private bool _initialized;

        /// <summary>
        /// Crea el lector para el proceso identificado por <paramref name="processId"/>.
        /// </summary>
        public GbhvMemoryReader(int processId)
        {
            _pid = processId;
        }

        /// <summary>
        /// Indica si el lector tiene activa la sesión con el hypervisor.
        /// </summary>
        public bool IsOpen => _initialized;

        /// <summary>
        /// Identificador (ID) del proceso abierto.
        /// </summary>
        public int Id => _pid;

        /// <summary>
        /// Solicita al hypervisor (CMD_ATTACH_PROCESS) el CR3 y el PEB del proceso.
        /// Se ejecuta una sola vez y se memorizan los valores.
        /// </summary>
        private void EnsureInitialized()
        {
            if (_initialized)
                return;

            var request = new GbhvInterface.HvRequest
            {
                Command = GbhvInterface.HV_CMD_ATTACH_PROCESS,
                AttachPid = (ulong)_pid,
            };

            int status = GbhvInterface.Send(ref request);
            if (status != 0)
            {
                _initialized = false;
                return;
            }

            _cr3 = new IntPtr((long)request.AttachCr3);
            _peb = new IntPtr((long)request.AttachPeb);
            _initialized = true;
        }

        /// <summary>
        /// Lee n bytes desde la dirección indicada usando el hypervisor
        /// (CMD_READ_VIRTUAL). El buffer se fija con GCHandle para que el
        /// Garbage Collector no lo mueva mientras Ring -1 escribe en él.
        /// </summary>
        public byte[] ReadBytes(IntPtr address, int count)
        {
            if (!_initialized || count <= 0)
                return null;

            var buffer = new byte[count];
            GCHandle handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
            try
            {
                var request = new GbhvInterface.HvRequest
                {
                    Command = GbhvInterface.HV_CMD_READ_VIRTUAL,
                    ReadCr3 = (ulong)_cr3.ToInt64(),
                    ReadSourceVA = (ulong)address.ToInt64(),
                    ReadDestVA = (ulong)handle.AddrOfPinnedObject().ToInt64(),
                    ReadSize = (ulong)count,
                };

                int status = GbhvInterface.Send(ref request);
                if (status != 0)
                {
                    Console.WriteLine($"[GbhvMemoryReader] CMD_READ_VIRTUAL falló (err=0x{(ushort)status:X4}) en 0x{address.ToInt64():X8}");
                    return null;
                }
            }
            finally
            {
                handle.Release();
            }

            return buffer;
        }

        /// <summary>
        /// Lee un entero (int32) desde la dirección indicada.
        /// </summary>
        public int ReadInt(IntPtr address)
        {
            byte[] buffer = ReadBytes(address, 4);
            return buffer != null ? BitConverter.ToInt32(buffer, 0) : 0;
        }

        /// <summary>
        /// Lee un entero corto (int16) desde la dirección indicada.
        /// </summary>
        public short ReadInt16(IntPtr address)
        {
            byte[] buffer = ReadBytes(address, 2);
            return buffer != null ? BitConverter.ToInt16(buffer, 0) : (short)0;
        }

        /// <summary>
        /// Lee un puntero (int64 en sistemas de 64 bits) desde la dirección indicada.
        /// </summary>
        public IntPtr ReadIntPtr(IntPtr address)
        {
            byte[] buffer = ReadBytes(address, 8);
            return buffer != null ? new IntPtr(BitConverter.ToInt64(buffer, 0)) : IntPtr.Zero;
        }

        /// <summary>
        /// Lee un float (single) desde la dirección indicada.
        /// </summary>
        public float ReadFloat(IntPtr address)
        {
            byte[] buffer = ReadBytes(address, 4);
            return buffer != null ? BitConverter.ToSingle(buffer, 0) : 0f;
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
        /// Resuelve la base de GameAssembly.dll recorriendo el Ldr del PEB del
        /// proceso (obtenido mediante CMD_ATTACH_PROCESS).
        /// </summary>
        public IntPtr GetModuleBase(string moduleName)
        {
            EnsureInitialized();
            if (!_initialized || _peb == IntPtr.Zero)
                return IntPtr.Zero;

            // PEB -> Ldr (PEB_LDR_DATA).
            IntPtr ldr = ReadIntPtr(IntPtr.Add(_peb, PEB_LDR_OFFSET));
            if (ldr == IntPtr.Zero)
                return IntPtr.Zero;

            // Ldr -> cabeza de InLoadOrderModuleList (lista circular).
            IntPtr listHead = IntPtr.Add(ldr, LDR_LIST_OFFSET);
            IntPtr entry = ReadIntPtr(listHead);

            const int maxIterations = 1024;
            int iterations = 0;
            while (entry != IntPtr.Zero && entry != listHead && iterations++ < maxIterations)
            {
                // LDR_DATA_TABLE_ENTRY: DllBase en +0x30, BaseDllName (UNICODE_STRING) en +0x58.
                IntPtr dllBase = ReadIntPtr(IntPtr.Add(entry, LDR_DLBASE_OFFSET));
                string baseName = ReadUnicodeString(IntPtr.Add(entry, LDR_BASEDLLNAME_OFFSET));

                if (!string.IsNullOrEmpty(baseName) &&
                    string.Equals(baseName, moduleName, StringComparison.OrdinalIgnoreCase))
                {
                    return dllBase;
                }

                // InLoadOrderLinks.Flink -> siguiente módulo.
                entry = ReadIntPtr(entry);
            }

            return IntPtr.Zero;
        }

        /// <summary>
        /// Lee una UNICODE_STRING (p. ej. el nombre de un módulo) desde la memoria.
        /// </summary>
        private string ReadUnicodeString(IntPtr unicodeStringAddress)
        {
            // UNICODE_STRING: Length (ushort) en +0x00, Buffer (puntero) en +0x08.
            byte[] header = new byte[16];
            byte[] buffer = ReadBytes(unicodeStringAddress, 16);
            if (buffer == null)
                return string.Empty;

            ushort length = BitConverter.ToUInt16(buffer, 0);
            IntPtr bufferPtr = new IntPtr(BitConverter.ToInt64(buffer, 8));
            if (length == 0 || length > 4096 || bufferPtr == IntPtr.Zero)
                return string.Empty;

            byte[] nameBytes = ReadBytes(bufferPtr, (int)length);
            if (nameBytes == null)
                return string.Empty;

            return Encoding.Unicode.GetString(nameBytes, 0, (int)length);
        }

        /// <summary>
        /// El lector no mantiene handles ni recursos administrados que liberar.
        /// </summary>
        public void Dispose()
        {
            _initialized = false;
            _cr3 = IntPtr.Zero;
            _peb = IntPtr.Zero;
        }
    }
}
