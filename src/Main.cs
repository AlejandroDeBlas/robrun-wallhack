using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Text.Json;
using System.Windows.Forms;
using System.Diagnostics;
using RobRunWallHack.Aimbot;
using RobRunWallHack.Esp;
using RobRunWallHack.Memory;

namespace RobRunWallHack
{
    /// <summary>
    /// Programa principal del wallhack de ROB RUN.
    /// El hilo principal es de interfaz (Application.Run: mensaje loop, hotkeys,
    /// panel de ajustes); un hilo de fondo lee la memoria y actualiza el ESP y
    /// el aimbot. Los offsets se cargan desde settings.json (cadenas de
    /// punteros) y se descubren por separado (ver README).
    /// </summary>
    public static class Program
    {
        private const string SettingsPath = "config/settings.json";

        private static IMemoryReader memoryReader;
        private static GameReader gameReader;
        private static ESPRenderer espRenderer;
        private static ESPManager espManager;
        private static OverlayForm overlayForm;
        private static MouseAimbot aimbot;
        private static Settings settings;

        [STAThread]
        public static void Main(string[] args)
        {
            Console.WriteLine("=== ROB RUN Wallhack (ESP + Aimbot) ===");
            Console.WriteLine("Cargando configuración...");
            settings = LoadSettings();

            // Inicializar el lector de memoria a través del hypervisor gbhv.
            // El hypervisor obtiene el CR3/PEB del proceso desde Ring -1 mediante
            // CPUID, sin usar kernel32!ReadProcessMemory ni DeviceIoControl.
            string processName = args.Length > 0 ? args[0] : "ROB RUN";
            int processId = GetProcessId(processName);
            if (processId == 0)
            {
                Console.WriteLine($"[ERROR] No se encontró el proceso '{processName}'.");
                Console.WriteLine("Ejecuta ROB RUN primero e inténtalo de nuevo.");
                Console.WriteLine("Pulsa una tecla para salir...");
                if (!Console.IsInputRedirected)
                    Console.ReadKey();
                return;
            }

            memoryReader = new GbhvMemoryReader(processId);
            if (!memoryReader.IsOpen)
            {
                Console.WriteLine($"[ERROR] No se pudo inicializar el lector del hypervisor para " +
                                  $"el proceso '{processName}' (ID: {processId}).");
                Console.WriteLine("       Asegúrate de que el driver gbhv está cargado (run_gbhv.ps1).");
                Console.WriteLine("Pulsa una tecla para salir...");
                if (!Console.IsInputRedirected)
                    Console.ReadKey();
                return;
            }
            Console.WriteLine($"[OK] Proceso '{processName}' abierto (ID: {memoryReader.Id}).");

            // Lectura del estado del juego (cadenas de punteros configurables).
            gameReader = new GameReader(memoryReader, settings);
            if (!gameReader.ResolveModuleBase())
            {
                Console.WriteLine("[WARN] No se pudo resolver la base de GameAssembly.dll.");
                Console.WriteLine("       El ESP no funcionará hasta que el proceso esté listo.");
            }
            if (!gameReader.OffsetsConfigured)
            {
                Console.WriteLine("[WARN] Offsets no configurados: edita config/settings.json");
                Console.WriteLine("       (ver README para descubrirlos).");
            }

            // Renderizador (solo dibujo) y gestor (proyección + orquestación).
            espRenderer = new ESPRenderer(
                ParseColor(settings.BoxColor),
                ParseColor(settings.HurtBoxColor),
                ParseColor(settings.NameColor),
                ParseColor(settings.LineColor),
                ParseColor(settings.HealthColor));

            var screenBounds = Screen.PrimaryScreen.Bounds;
            espManager = new ESPManager(espRenderer, settings.MaxRange,
                screenBounds.Width, screenBounds.Height, settings.Fov);
            espManager.SetProjectionFlip(settings.ProjectionFlipX, settings.ProjectionFlipY);

            // Ventana superpuesta (el bucle de mensajes la crea y la pinta).
            overlayForm = new OverlayForm(espManager, settings, SettingsPath, ApplySettings);

            // Aimbot basado en mouse (solo SetCursorPos, no escribe memoria).
            aimbot = new MouseAimbot(settings);

            // Hilo de fondo: lectura de memoria + actualización del ESP/aimbot.
            Thread gameThread = new Thread(GameLoop) { IsBackground = true };
            gameThread.Start();

            Console.WriteLine("[OK] Iniciado. F6 = ESP on/off, F8 = ajustes, ESC = salir.");
            Console.WriteLine($"[OK] Aimbot: mantener {settings.AimbotKey} para apuntar a la cabeza.");

            // Bucle de mensajes (pinta el overlay y gestiona los hotkeys).
            Application.Run(overlayForm);

            overlayForm?.Cleanup();
            espRenderer?.Dispose();
            memoryReader.Dispose();
            Console.WriteLine("Saliendo del wallhack...");
        }

        /// <summary>
        /// Hilo de fondo: lee memoria y actualiza el gestor en cada frame.
        /// </summary>
        private static void GameLoop()
        {
            int frame = 0;
            while (true)
            {
                try
                {
                    UpdateFrame();

                    // Cámara debug cada ~2 s para calibrar la proyección.
                    if (settings.CameraDebug && ++frame % 120 == 0 && gameReader.Camera.Valid)
                    {
                        var c = gameReader.Camera;
                        Console.WriteLine(
                            $"[cam] pos=({c.Position.X:0.0},{c.Position.Y:0.0},{c.Position.Z:0.0}) " +
                            $"yaw={c.Rotation.X:0.0} pitch={c.Rotation.Y:0.0} " +
                            $"jugadores={gameReader.Players.Count}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[WARN] Error en el frame: {ex.Message}");
                }
                Thread.Sleep(16);
            }
        }

        /// <summary>
        /// Ejecuta un frame: lee cámara/jugadores, actualiza ESP y aimbot.
        /// </summary>
        private static void UpdateFrame()
        {
            gameReader.Update();

            // Cámara (si la cadena no está configurada, se queda en 0 → sin ESP).
            espManager.UpdateCamera(
                gameReader.Camera.Valid ? gameReader.Camera.Position : default,
                gameReader.Camera.Rotation);

            // Distancia al espectador (para el filtro por rango).
            Vector3 camPos = gameReader.Camera.Position;
            var players = gameReader.Players;
            foreach (Player p in players)
                p.Distance = p.GetDistanceFrom(camPos);

            espManager.UpdatePlayers(players);

            // Aimbot: mueve el cursor hacia la cabeza del objetivo si la
            // tecla está presionada.
            if (aimbot != null)
            {
                var screenBounds = Screen.PrimaryScreen.Bounds;
                aimbot.Tick(espManager.GetAimTargets(), screenBounds.Width, screenBounds.Height);
            }
        }

        /// <summary>
        /// Aplica la configuración al renderizador y al gestor (llamado en vivo
        /// desde el panel de ajustes).
        /// </summary>
        private static void ApplySettings()
        {
            espRenderer?.UpdateColors(
                ParseColor(settings.BoxColor),
                ParseColor(settings.HurtBoxColor),
                ParseColor(settings.NameColor),
                ParseColor(settings.LineColor),
                ParseColor(settings.HealthColor));
            espManager?.SetMaxRange(settings.MaxRange);
            espManager?.SetFov(settings.Fov);
            espManager?.SetProjectionFlip(settings.ProjectionFlipX, settings.ProjectionFlipY);
        }

        /// <summary>
        /// Carga la configuración desde settings.json, con valores por defecto
        /// si el archivo no existe o no es válido.
        /// </summary>
        private static Settings LoadSettings()
        {
            string[] candidates =
            {
                SettingsPath,
                "settings.json",
                Path.Combine(AppContext.BaseDirectory, "settings.json"),
            };

            foreach (string path in candidates)
            {
                if (!File.Exists(path))
                    continue;
                try
                {
                    return JsonSerializer.Deserialize<Settings>(File.ReadAllText(path));
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[WARN] settings.json no válido ({ex.Message}); usando valores por defecto.");
                    break;
                }
            }

            return new Settings();
        }

        /// <summary>
        /// Obtiene el ID del primer proceso que coincide con
        /// <paramref name="processName"/>. Devuelve 0 si no se encuentra.
        /// </summary>
        private static int GetProcessId(string processName)
        {
            Process[] processes = Process.GetProcessesByName(processName);
            if (processes.Length == 0)
                return 0;

            int id = processes[0].Id;
            for (int i = 1; i < processes.Length; i++)
                processes[i].Dispose();
            return id;
        }

        /// <summary>
        /// Convierte un color (hex "#RRGGBB" o nombre HTML) a un objeto Color.
        /// </summary>
        private static Color ParseColor(string color)
        {
            try
            {
                return ColorTranslator.FromHtml(color);
            }
            catch (Exception)
            {
                return Color.Yellow;
            }
        }
    }
}
