using System;
using System.IO;
using System.Runtime.InteropServices;

namespace RobRunWallHack.Memory
{
    /// <summary>
    /// Interaz P/Invoke para controlar el driver gbhv (hypervisor VT-x + EPT).
    /// Expuye funciones para hooking de memoria y control del hypervisor.
    /// El driver se carga/descarga externamente (run_gbhv.ps1).
    /// </summary>
    public static class GbhvInterface
    {
        // Control codes para IoControl sobre el driver
        private const uint FILE_ANY_ACCESS = 0x00000000;
        private const uint FILE_SPECIAL_ACCESS = 0x00000000;

        // IOCTL codes
        private const uint IOCTL_GBHV_INITIALIZE = (FILE_ANY_ACCESS << 16) | (1 << 2) | (0 << 2);
        private const uint IOCTL_GBHV_ADD_PAGE_HOOK = (FILE_ANY_ACCESS << 16) | (2 << 2) | (0 << 2);
        private const uint IOCTL_GBHV_REMOVE_PAGE_HOOK = (FILE_ANY_ACCESS << 16) | (3 << 2) | (0 << 2);
        private const uint IOCTL_GBHV_READ_PHYSICAL = (FILE_ANY_ACCESS << 16) | (4 << 2) | (0 << 2);
        private const uint IOCTL_GBHV_WRITE_PHYSICAL = (FILE_ANY_ACCESS << 16) | (5 << 2) | (0 << 2);

        [StructLayout(LayoutKind.Sequential)]
        public struct PageHookData
        {
            public IntPtr TargetFunction;
            public IntPtr HookFunction;
            public IntPtr OrigFunction;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct PhysicalMemoryData
        {
            public IntPtr PhysicalAddress;
            public uint Size;
            public IntPtr Buffer;
        }

        /// <summary>
        /// Estructura de solicitud/respuesta entre el cliente C# (Ring 3) y el
        /// hypervisor (Ring -1), comunicadas mediante CPUID a través de
        /// hv_bridge.dll (HvSendRequest). Deben coincir, campo a campo y en orden,
        /// con la estructura _HV_REQUEST del driver (mem.h).
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct HvRequest
        {
            public ulong Command;      // Subcomando (CMD_*).
            public ulong AttachPid;    // CMD_ATTACH_PROCESS: PID del proceso.
            public ulong AttachCr3;    // CMD_ATTACH_PROCESS: CR3 de salida.
            public ulong AttachPeb;    // CMD_ATTACH_PROCESS: PEB de salida.
            public ulong ReadCr3;      // CMD_READ_VIRTUAL: CR3 del proceso.
            public ulong ReadSourceVA; // CMD_READ_VIRTUAL: dirección virtual fuente.
            public ulong ReadDestVA;   // CMD_READ_VIRTUAL: buffer fijado de salida.
            public ulong ReadSize;     // CMD_READ_VIRTUAL: número de bytes.
            public ulong Status;       // Estado de la operación (0 = éxito).
        }

        // Subcomandos del protocolo CPUID. Deben coincir con el driver (mem.h).
        public const ulong HV_CMD_NONE = 0;
        public const ulong HV_CMD_ATTACH_PROCESS = 1;
        public const ulong HV_CMD_READ_VIRTUAL = 2;

        /// <summary>
        /// P/Invoke hacia hv_bridge.dll (Ring 3). Ejecuta CPUID con la leaf
        /// reservada 0x13371337 / sub-función 0xCAFEBABE, entregando el puntero a
        /// la estructura HV_REQUEST en RDX. Devuelve el código de estado que el
        /// hypervisor (Ring -1) reflejó en EAX (0 = STATUS_SUCCESS).
        /// </summary>
        [DllImport("hv_bridge.dll", EntryPoint = "HvSendRequest", CallingConvention = CallingConvention.Cdecl)]
        private static extern int HvSendRequest(IntPtr requestPtr);

        /// <summary>
        /// Envía una solicitud de CPUID al hypervisor y devuelve su código de estado.
        /// El driver lee los campos de entrada y escribe los resultados en la propia
        /// estructura (devuelta por ref en <paramref name="request"/>).
        /// </summary>
        public static int Send(ref HvRequest request)
        {
            IntPtr ptr = Marshal.AllocHGlobal(Marshal.SizeOf<HvRequest>());
            try
            {
                Marshal.StructureToPtr(request, ptr, false);
                int status = HvSendRequest(ptr);
                // El hypervisor (Ring -1) escribió los resultados en la estructura.
                Marshal.PtrToStructure(ptr, request);
                return status;
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateFileW(
            string lpFileName,
            uint dwDesiredAccess,
            uint dwShareMode,
            IntPtr lpSecurityAttributes,
            uint dwCreationDisposition,
            uint dwFlagsAndAttributes,
            IntPtr hTemplateFile);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool DeviceIoControl(
            IntPtr hDevice,
            uint dwIoControlCode,
            IntPtr lpInputBuffer,
            uint nSizeInputBuffer,
            IntPtr lpOutputBuffer,
            uint nSizeOutputBuffer,
            IntPtr lpBytesReturned,
            IntPtr lpOverlapped);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr hObject);

        private static IntPtr hDevice = IntPtr.Zero;

        /// <summary>
        /// Abre el handle al driver gbhv.
        /// </summary>
        public static bool Open()
        {
            if (hDevice != IntPtr.Zero)
                return true;

            hDevice = CreateFileW("\\\\.\\Gbhv", 0xC0000000, 0, IntPtr.Zero, 3, 0, IntPtr.Zero);
            return hDevice != IntPtr.Zero;
        }

        /// <summary>
        /// Cierra el handle al driver.
        /// </summary>
        public static void Close()
        {
            if (hDevice != IntPtr.Zero)
            {
                CloseHandle(hDevice);
                hDevice = IntPtr.Zero;
            }
        }

        /// <summary>
        /// Ejecuta un control code sobre el driver.
        /// </summary>
        private static bool IoControl(uint code, IntPtr input, uint inputSize, IntPtr output, uint outputSize)
        {
            if (hDevice == IntPtr.Zero)
                return false;

            return DeviceIoControl(
                hDevice,
                code,
                input,
                inputSize,
                output,
                outputSize,
                IntPtr.Zero,
                IntPtr.Zero);
        }

        /// <summary>
        /// Inicializa el hypervisor (entra en modo raíz).
        /// </summary>
        public static bool Initialize()
        {
            return IoControl(IOCTL_GBHV_INITIALIZE, IntPtr.Zero, 0, IntPtr.Zero, 0);
        }

        /// <summary>
        /// Añade un page hook (EPT hook) para una función.
        /// </summary>
        public static bool AddPageHook(IntPtr targetFunction, IntPtr hookFunction)
        {
            IntPtr input = Marshal.AllocHGlobal(Marshal.SizeOf<PageHookData>());
            byte[] buffer = new byte[Marshal.SizeOf<PageHookData>()];
            using (var writer = new BinaryWriter(new MemoryStream(buffer)))
            {
                writer.Write(targetFunction.ToInt64());
                writer.Write(hookFunction.ToInt64());
                writer.Write(0L);
                writer.Flush();
            }
            Marshal.Copy(buffer, 0, input, buffer.Length);
            bool result = IoControl(IOCTL_GBHV_ADD_PAGE_HOOK, input, (uint)buffer.Length, IntPtr.Zero, 0);
            Marshal.FreeHGlobal(input);
            return result;
        }

        /// <summary>
        /// Elimina un page hook.
        /// </summary>
        public static bool RemovePageHook(IntPtr targetFunction)
        {
            IntPtr input = Marshal.AllocHGlobal(Marshal.SizeOf<IntPtr>());
            Marshal.WriteIntPtr(input, (int)targetFunction);

            bool result = IoControl(IOCTL_GBHV_REMOVE_PAGE_HOOK, input, (uint)Marshal.SizeOf<IntPtr>(), IntPtr.Zero, 0);
            Marshal.FreeHGlobal(input);
            return result;
        }

        /// <summary>
        /// Lee memoria física directamente (vía EPT).
        /// </summary>
        public static bool ReadPhysical(IntPtr physicalAddress, byte[] buffer)
        {
            IntPtr input = Marshal.AllocHGlobal(Marshal.SizeOf<PhysicalMemoryData>());
            byte[] data = new byte[Marshal.SizeOf<PhysicalMemoryData>()];
            using (var writer = new BinaryWriter(new MemoryStream(data)))
            {
                writer.Write(physicalAddress.ToInt64());
                writer.Write((uint)data.Length);
                writer.Write(0L);
                writer.Flush();
            }
            Marshal.Copy(data, 0, input, data.Length);
            bool result = IoControl(IOCTL_GBHV_READ_PHYSICAL, input, (uint)data.Length, IntPtr.Zero, 0);
            Marshal.FreeHGlobal(input);
            return result;
        }

        /// <summary>
        /// Escribe memoria física directamente (vía EPT).
        /// </summary>
        public static bool WritePhysical(IntPtr physicalAddress, byte[] buffer)
        {
            IntPtr input = Marshal.AllocHGlobal(Marshal.SizeOf<PhysicalMemoryData>());
            byte[] data = new byte[Marshal.SizeOf<PhysicalMemoryData>()];
            using (var writer = new BinaryWriter(new MemoryStream(data)))
            {
                writer.Write(physicalAddress.ToInt64());
                writer.Write((uint)data.Length);
                writer.Write(0L);
                writer.Flush();
            }
            Marshal.Copy(data, 0, input, data.Length);
            bool result = IoControl(IOCTL_GBHV_WRITE_PHYSICAL, input, (uint)data.Length, IntPtr.Zero, 0);
            Marshal.FreeHGlobal(input);
            return result;
        }
    }
}
