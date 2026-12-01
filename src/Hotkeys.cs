using System;
using System.Runtime.InteropServices;

namespace RobRunWallHack
{
    /// <summary>
    /// Teclas globales vía RegisterHotKey: funcionan aunque el juego tenga el foco.
    /// Las pulsaciones llegan a la ventana indicada como WM_HOTKEY (id en WParam).
    /// </summary>
    public class Hotkeys : IDisposable
    {
        public const uint WM_HOTKEY = 0x0312;

        // Códigos de tecla (user32).
        public const uint VK_ESCAPE = 0x1B;
        public const uint VK_F6 = 0x75;
        public const uint VK_F8 = 0x77;

        // MOD_NOREPEAT: el hotkey no repite mientras la tecla se mantiene pulsada.
        private const uint MOD_NOREPEAT = 0x4000;

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private readonly IntPtr window;
        private readonly System.Collections.Generic.List<int> registered = new System.Collections.Generic.List<int>();

        public Hotkeys(IntPtr window)
        {
            this.window = window;
        }

        /// <summary>
        /// Registra un hotkey global; WM_HOTKEY llega a la ventana con ese id.
        /// </summary>
        public void Register(int id, uint vk)
        {
            if (RegisterHotKey(window, id, MOD_NOREPEAT, vk))
                registered.Add(id);
        }

        public void Dispose()
        {
            foreach (int id in registered)
                UnregisterHotKey(window, id);
            registered.Clear();
        }
    }
}
