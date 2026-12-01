# Integración de gbhv con los Cheats

## Resumen

gbhv es un hypervisor VT-x + EPT hooking que permite:
- Leer/escribir memoria del juego con acceso de kernel
- Hooking de funciones del juego
- Ocultar datos del juego (jugadores, cámara)

## Archivos

- **GbhvInterface.cs**: Interaz P/Invoke para controlar el driver
- **GbhvManager.cs**: Gestiona el ciclo de vida del hypervisor
- **GbhvIntegration.cs**: API unificada para usar gbhv con los cheats
- **GbhvExample.cs**: Ejemplos de uso

## Uso Básico

```csharp
// 1. Inicializar el hypervisor
GbhvManager manager = new GbhvManager();
if (!manager.Initialize())
{
    Console.WriteLine("No se pudo inicializar el hypervisor");
    return;
}

// 2. Crear integración con los cheats
GbhvIntegration integration = new GbhvIntegration(manager, gameReader);

// 3. Leer memoria del juego
float health = integration.ReadFloat(charModel + 0x118);

// 4. Escribir memoria del juego
integration.WriteFloat(charModel + 0x118, 100f);

// 5. Hacer hook de una función
integration.AddPageHook(targetFunction, hookFunction);

// 6. Limpiar
integration.Dispose();
```

## Ejemplos

### Leer posición de un jugador
```csharp
float x = integration.ReadFloat(charModel + 0x10);
float y = integration.ReadFloat(charModel + 0x14);
float z = integration.ReadFloat(charModel + 0x18);
```

### Escribir vida de un jugador
```csharp
integration.WriteFloat(charModel + 0x118, 100f);
```

### Hacer hook de una función
```csharp
integration.AddPageHook(targetFunction, hookFunction);
```

## Ventajas de EPT Hooking

- Menos detectable que WriteProcessMemory
- Acceso de nivel de hardware
- Hooking oculto de funciones
- Modificación de memoria sin escritura directa
