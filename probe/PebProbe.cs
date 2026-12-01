using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

class PebProbe
{
    [StructLayout(LayoutKind.Sequential)]
    struct PBI
    {
        public int ExitStatus;
        public IntPtr PebBaseAddress;
        public IntPtr AffinityMask;
        public int ExitStatus2;
        public IntPtr TbmOffset;
        public int NumThreads;
        public IntPtr ActiveProcessOffset;
        public IntPtr PrioBase;
        public IntPtr PrefBase;
        public IntPtr Win32ProcessInfo;
    }

    [DllImport("ntdll.dll")] static extern int NtQueryInformationProcess(IntPtr h, int type, out PBI info, int size, out int ret);
    [DllImport("kernel32.dll")] static extern bool ReadProcessMemory(IntPtr h, IntPtr a, [Out] byte[] b, int s, out int r);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint dwDesiredAccess, int bInheritHandle, uint dwProcessId);

    static bool RPM(IntPtr h, IntPtr a, byte[] buf)
    {
        int got;
        return ReadProcessMemory(h, a, buf, buf.Length, out got);
    }

    static void Main()
    {
        int pid = 34028;
        var pr = Process.GetProcessById(pid);
        IntPtr h = OpenProcess(0x10 | 0x400, 1, (uint)pid);
        if (h == IntPtr.Zero)
        {
            Console.WriteLine("OpenProcess fallo, err=" + System.Runtime.InteropServices.Marshal.GetLastWin32Error());
            return;
        }

        PBI pbi; int ret;
        int rc = NtQueryInformationProcess(h, 0, out pbi, Marshal.SizeOf<PBI>(), out ret);
        Console.WriteLine("rc=0x{0:X8} read={1} PebBaseAddress={2}", rc, ret, pbi.PebBaseAddress.ToInt64() == 0 ? 0 : pbi.PebBaseAddress.ToInt64().ToString("X8"));
        if (rc != 0 || pbi.PebBaseAddress == IntPtr.Zero)
        {
            Console.WriteLine("No se pudo obtener el PEB.");
            return;
        }

        IntPtr peb = pbi.PebBaseAddress;
        Console.WriteLine("PEB: " + peb.ToString("X8"));

        byte[] ldrPtrBytes = new byte[8];
        if (!RPM(h, new IntPtr(peb.ToInt64() + 0x18), ldrPtrBytes))
        {
            Console.WriteLine("No se pudo leer el puntero al Ldr.");
            return;
        }
        IntPtr ldr = new IntPtr(BitConverter.ToInt64(ldrPtrBytes, 0));
        Console.WriteLine("Ldr: " + ldr.ToString("X8"));

        IntPtr node = new IntPtr(ldr.ToInt64() + 0x10); // InLoadOrderModuleList
        byte[] buf = new byte[8];
        int guard = 0;
        int found = 0;
        while (guard++ < 128)
        {
            if (!RPM(h, node, buf)) break;
            IntPtr next = new IntPtr(BitConverter.ToInt64(buf, 0));
            if (next.ToInt64() == 0) break;

            byte[] d = new byte[8];
            RPM(h, new IntPtr(next.ToInt64() + 0x30), d);      // DllBase
            IntPtr dllBase = new IntPtr(BitConverter.ToInt64(d, 0));

            byte[] nb = new byte[8];
            RPM(h, new IntPtr(next.ToInt64() + 0x50), nb);     // FullDllName.Buffer (UNICODE_STRING en +0x48, Buffer en +0x8)
            IntPtr bufPtr = new IntPtr(BitConverter.ToInt64(nb, 0));

            byte[] nameBytes = new byte[4096];
            int rn;
            ReadProcessMemory(h, bufPtr, nameBytes, 4096, out rn);
            string name = System.Text.Encoding.Unicode.GetString(nameBytes, 0, rn > 0 ? rn - 2 : 0).TrimEnd('\0');

            Console.WriteLine(dllBase.ToString("X8") + "  " + name);
            if (name.IndexOf("GameAssembly", StringComparison.OrdinalIgnoreCase) >= 0)
                found++;

            node = next;
        }
        Console.WriteLine(found > 0 ? ("Encontrado GameAssembly: " + found) : "No se encontro GameAssembly en el Ldr.");
    }
}
