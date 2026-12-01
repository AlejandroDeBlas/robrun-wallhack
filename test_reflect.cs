using System;
using System.IO;
using System.Runtime.InteropServices;

struct TestStruct
{
    public int Value;
}

class Test
{
    static void Main()
    {
        IntPtr ptr = Marshal.AllocHGlobal(Marshal.SizeOf<TestStruct>());
        byte[] buffer = new byte[Marshal.SizeOf<TestStruct>()];
        BinaryWriter writer = new BinaryWriter(new MemoryStream(buffer));
        writer.Write(new TestStruct { Value = 42 }.Value);
        writer.Flush();
        Marshal.Copy(buffer, 0, ptr, buffer.Length);
        Console.WriteLine("OK");
    }
}
