using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;

namespace RobRunWallHack.Memory
{
    /// <summary>
    /// Gestora de la integración entre el hypervisor gbhv y los cheats.
    /// Proporciona una API para:
    /// - Inicializar/desinicializar el hypervisor
    /// - Hooking de funciones del juego (EPT hooking)
    /// - Leer/escribir memoria con acceso de kernel
    ///
    /// El hypervisor permite:
    /// - Ocultar datos (jugadores, cámara) del juego
    /// - Modificar memoria sin escritura directa detectable
    /// - Hooking de funciones clave
    /// </summary>
    public class GbhvManager : IDisposable
    {
        private bool initialized;
        private readonly Dictionary<IntPtr, IntPtr> hooks = new Dictionary<IntPtr, IntPtr>();

        /// <summary>
        /// Estado de inicialización del hypervisor.
        /// </summary>
        public bool IsInitialized => initialized;

        /// <summary>
        /// Inicializa el hypervisor gbhv.
        /// </summary>
        /// <returns>true si se inicializó correctamente</returns>
        public bool Initialize()
        {
            if (initialized)
                return true;

            try
            {
                // Abrir handle al driver
                if (!GbhvInterface.Open())
                {
                    Console.WriteLine("[GBHV] Error: no se pudo abrir el driver");
                    return false;
                }

                // Inicializar hypervisor (entra en modo raíz)
                if (!GbhvInterface.Initialize())
                {
                    Console.WriteLine("[GBHV] Error: no se pudo inicializar el hypervisor");
                    GbhvInterface.Close();
                    return false;
                }

                initialized = true;
                Console.WriteLine("[GBHV] Hypervisor inicializado (EPT hooking activo)");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GBHV] Error al inicializar: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Añade un page hook (EPT hook) a una función del juego.
        /// </summary>
        /// <param name="targetFunction">Dirección de la función objetivo</param>
        /// <param name="hookFunction">Dirección de la función hook</param>
        /// <returns>true si se añadió el hook</returns>
        public bool AddPageHook(IntPtr targetFunction, IntPtr hookFunction)
        {
            if (!initialized)
                return false;

            try
            {
                bool result = GbhvInterface.AddPageHook(targetFunction, hookFunction);
                if (result)
                {
                    hooks[targetFunction] = hookFunction;
                    Console.WriteLine($"[GBHV] Hook añadido: {targetFunction:X} -> {hookFunction:X}");
                }
                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GBHV] Error al añadir hook: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Elimina un page hook de una función.
        /// </summary>
        /// <param name="targetFunction">Dirección de la función objetivo</param>
        /// <returns>true si se eliminó el hook</returns>
        public bool RemovePageHook(IntPtr targetFunction)
        {
            if (!initialized)
                return false;

            try
            {
                bool result = GbhvInterface.RemovePageHook(targetFunction);
                if (result)
                {
                    hooks.Remove(targetFunction);
                    Console.WriteLine($"[GBHV] Hook eliminado: {targetFunction:X}");
                }
                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GBHV] Error al eliminar hook: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Devuelve las funciones hookeadas actualmente.
        /// </summary>
        public Dictionary<IntPtr, IntPtr> Hooks => hooks;

        /// <summary>
        /// Limpia todos los hooks y ciela el hypervisor.
        /// </summary>
        public void Dispose()
        {
            if (!initialized)
                return;

            try
            {
                // Eliminar todos los hooks
                foreach (var hook in hooks.Keys)
                {
                    RemovePageHook(hook);
                }

                // Cerrar handle al driver
                GbhvInterface.Close();
                initialized = false;
                Console.WriteLine("[GBHV] Hypervisor cerrado");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GBHV] Error al cerrar: {ex.Message}");
            }
        }
    }
}
