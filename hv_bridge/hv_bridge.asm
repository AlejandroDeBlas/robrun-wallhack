; =============================================================================
; hv_bridge.asm  (x64, MASM / ml64.exe)
;
; Implementación a nivel de instrucción del canal de comunicación con el
; hypervisor gbhv mediante CPUID.
;
; .NET 8 expone System.Runtime.Intrinsics.X86.X86Base.CpuId(int, int), que solo
; devuelve argumentos de 32 bits (EAX, EBX, ECX, EDX) y no permite fijar un
; puntero de 64 bits en RDX antes de ejecutar la instrucción. Por eso la carga
; de registros y la propia instrucción CPUID se dejan en ASM nativo.
;
; Llamada reservada del hypervisor:
;     EAX = 0x13371337   (leaf / función reservada)
;     ECX = 0xCAFEBABE   (sub-función / firma de reconocimiento)
;     RDX = puntero a HV_REQUEST (en el espacio del cliente)
;
; Al ejecutar 'cpuid', el hypervisor (Ring -1) intercepta la salida y lee RDX
; para localizar la estructura de solicitud/respuesta.
; =============================================================================

; Código de hoja y sub-función reservados. Deben coincir con el driver (mem.h).
HV_CPUID_FUNCTION_ID    EQU 013371337h
HV_CPUID_SUBFUNCTION_ID EQU 0CAFEBABEh

.code

; Estructura que recibe los 4 registros devueltos por CPUID.
; struct CPU_INFO { int Eax; int Ebx; int Ecx; int Edx; };
PUBLIC CpuId

; CpuId(int functionId, int subFunctionId, void* requestPtr, CPU_INFO* info)
;   RCX  = functionId        -> se carga en RAL antes de 'cpuid'
;   RDX  = subFunctionId     -> se carga en CX  antes de 'cpuid'
;   R8   = requestPtr        -> se carga en RD  antes de 'cpuid' (guest RDX)
;   R9   = puntero a CPU_INFO-> donde se escriben EAX/EBX/ECX/EDX
CpuId PROC
    mov rax, rcx          ; RAX = functionId      (0x13371337)
    mov ecx, edx          ; ECX = subFunctionId   (0xCAFEBABE)
    mov rdx, r8           ; RDX = requestPtr      (puntero a HV_REQUEST)
    cpuid                 ; ejecuta CPUID; rellena EAX, EBX, ECX, EDX

    ; Guardamos los 4 resultados en la estructura CPU_INFO.
    mov r10, r9           ; r10 = info
    mov DWORD PTR [r10], eax        ; Eax
    mov DWORD PTR [r10 + 4], ebx    ; Ebx
    mov DWORD PTR [r10 + 8], ecx    ; Ecx
    mov DWORD PTR [r10 + 12], edx   ; Edx
    ret
CpuId ENDP

END