// =============================================================================
// hv_bridge.cpp  (.NET 8 / Windows, bridge nativo x64)
//
// DLL nativa mínima que comunica el cliente C# con el hypervisor gbhv
// (Intel VT-x, estilo SimpleVisor) a través de la instrucción CPUID.
//
// ¿Por qué una DLL nativa y no P/Invoke directo a CPUID?
//   .NET 8 expone System.Runtime.Intrinsics.X86.X86Base.CpuId(int, int), que
//   solo maneja argumentos de 32 bits (EAX/EBX/ECX/EDX) y no permite fijar un
//   puntero de 64 bits en RDX antes de ejecutar la instrucción. La carga de
//   registros (RAX = 0x13371337, ECX = 0xCAFEBABE, RDX = puntero) y la propia
//   instrucción CPUID se delegan a MASM (hv_bridge.asm, ver CpuId).
//
// El hypervisor intercepta CPUID con la leaf reservada 0x13371337 / sub-función
// 0xCAFEBABE, lee el puntero en RDX y sirve la solicitud/respuesta (HV_REQUEST).
// Esto permite leer la memoria del proceso "ROB RUN" desde Ring -1 sin usar
// kernel32!ReadProcessMemory ni DeviceIoControl.
// =============================================================================

#include <windows.h>

// Declaración de la rutina ASM que ejecuta CPUID y rellena los 4 registros.
extern "C" __declspec(dllexport) int CpuId(int functionId, int subFunctionId, void* requestPtr, struct CPU_INFO* info);

// Estructura que recibe los 4 registros devueltos por CPUID del hypervisor.
struct CPU_INFO
{
    int Eax;
    int Ebx;
    int Ecx;
    int Edx;
};

// Código de hoja y sub-función reservados del hypervisor.
// Deben coincir con los del driver (mem.h: HV_CPUID_FUNCTION_ID / SUBFUNCTION).
static constexpr int HV_CPUID_FUNCTION_ID = 0x13371337;
static constexpr int HV_CPUID_SUBFUNCTION_ID = 0xCAFEBABE;

//
// HvSendRequest(void* requestPtr)
//
// Ejecuta CPUID con la leaf reservada del hypervisor, entregando el puntero a
// la estructura HV_REQUEST en RDX. El hypervisor (Ring -1) sirve la
// solicitud/respuesta y refleja el código de estado en EAX, que es lo que
// devolvemos aquí.
//
extern "C" __declspec(dllexport) int HvSendRequest(void* requestPtr)
{
    CPU_INFO cpuInfo{};

    // Ejecutamos CPUID con la hoja reservada. El puntero a HV_REQUEST se entrega
    // en RDX; el hypervisor lee los campos y escribe el resultado en la misma
    // estructura (y en EAX, que es el código de estado que devolvemos).
    CpuId(HV_CPUID_FUNCTION_ID, HV_CPUID_SUBFUNCTION_ID, requestPtr, &cpuInfo);

    // Código de estado devuelto por el hypervisor (EAX del CPUID).
    return cpuInfo.Eax;
}
