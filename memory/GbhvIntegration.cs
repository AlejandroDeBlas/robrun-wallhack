using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;

namespace RobRunWallHack.Memory
{
    /// <summary>
    /// Integra el hypervisor gbhv con los cheats (ESP, aimbot, lectura de memoria).
    /// Proporciona una API unificada para:
    /// - Leer memoria del juego con acceso de kernel (EPT)
    /// - Escribir memoria del juego (para aimbot, health, etc.)
    /// - Hooking de funciones del juego
    /// - Ocultar datos del juego (jugadores, cámara)
    /// </summary>
    public class GbhvIntegration
    {
        private readonly GbhvManager manager;
        private readonly GameReader reader;

        /// <summary>
        /// Crea una nueva integración con gbhv.
        /// </summary>
        /// <param name="manager">Gestor del hypervisor</param>
        /// <param name="reader">Lector de memoria del juego</param>
        public GbhvIntegration(GbhvManager manager, GameReader reader)
        {
            this.manager = manager;
            this.reader = reader;
        }

        /// <summary>
        /// Inicializa el hypervisor y todos los hooks.
        /// </summary>
        /// <returns>true si se inicializó correctamente</returns>
        public bool Initialize()
        {
            if (!manager.Initialize())
                return false;

            Console.WriteLine("[Integration] Hypervisor inicializado");
            return true;
        }

        /// <summary>
        /// Lee un float desde una dirección de memoria del juego.
        /// Usa EPT para acceder a la memoria sin escritura directa.
        /// </summary>
        public float ReadFloat(IntPtr address)
        {
            byte[] buffer = new byte[4];
            if (GbhvInterface.ReadPhysical(address, buffer))
            {
                return BitConverter.ToSingle(buffer, 0);
            }
            return 0f;
        }

        /// <summary>
        /// Lee un puntero (int64) desde una dirección de memoria del juego.
        /// </summary>
        public IntPtr ReadIntPtr(IntPtr address)
        {
            byte[] buffer = new byte[8];
            if (GbhvInterface.ReadPhysical(address, buffer))
            {
                return new IntPtr(BitConverter.ToInt64(buffer, 0));
            }
            return IntPtr.Zero;
        }

        /// <summary>
        /// Lee un entero (int32) desde una dirección de memoria del juego.
        /// </summary>
        public int ReadInt(IntPtr address)
        {
            byte[] buffer = new byte[4];
            if (GbhvInterface.ReadPhysical(address, buffer))
            {
                return BitConverter.ToInt32(buffer, 0);
            }
            return 0;
        }

        /// <summary>
        /// Lee bytes desde una dirección de memoria del juego.
        /// </summary>
        public byte[] ReadBytes(IntPtr address, int count)
        {
            byte[] buffer = new byte[count];
            if (GbhvInterface.ReadPhysical(address, buffer))
            {
                return buffer;
            }
            return null;
        }

        /// <summary>
        /// Escribe un float en una dirección de memoria del juego.
        /// Usa EPT para escribir sin escritura directa detectable.
        /// </summary>
        public bool WriteFloat(IntPtr address, float value)
        {
            byte[] buffer = BitConverter.GetBytes(value);
            return GbhvInterface.WritePhysical(address, buffer);
        }

        /// <summary>
        /// Escribe un puntero (int64) en una dirección de memoria del juego.
        /// </summary>
        public bool WriteIntPtr(IntPtr address, IntPtr value)
        {
            byte[] buffer = BitConverter.GetBytes(value.ToInt64());
            return GbhvInterface.WritePhysical(address, buffer);
        }

        /// <summary>
        /// Escribe un entero (int32) en una dirección de memoria del juego.
        /// </summary>
        public bool WriteInt(IntPtr address, int value)
        {
            byte[] buffer = BitConverter.GetBytes(value);
            return GbhvInterface.WritePhysical(address, buffer);
        }

        /// <summary>
        /// Escribe bytes en una dirección de memoria del juego.
        /// </summary>
        public bool WriteBytes(IntPtr address, byte[] data)
        {
            return GbhvInterface.WritePhysical(address, data);
        }

        /// <summary>
        /// Añade un page hook a una función del juego.
        /// </summary>
        public bool AddPageHook(IntPtr targetFunction, IntPtr hookFunction)
        {
            return manager.AddPageHook(targetFunction, hookFunction);
        }

        /// <summary>
        /// Elimina un page hook de una función del juego.
        /// </summary>
        public bool RemovePageHook(IntPtr targetFunction)
        {
            return manager.RemovePageHook(targetFunction);
        }

        /// <summary>
        /// Devuelve el gestor del hypervisor.
        /// </summary>
        public GbhvManager Manager => manager;

        /// <summary>
        /// Devuelve el lector de memoria del juego.
        /// </summary>
        public GameReader Reader => reader;

        /// <summary>
        /// Limpia la integración y cierra el hypervisor.
        /// </summary>
        public void Dispose()
        {
            manager.Dispose();
        }
    }
}
