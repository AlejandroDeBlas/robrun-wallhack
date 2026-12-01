using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using RobRunWallHack.Esp;

namespace RobRunWallHack.Aimbot
{
    /// <summary>
    /// Aimbot basado en mouse: mientras se mantiene la tecla configurada,
    /// mueve el cursor hacia la cabeza del objetivo más cercano al centro
    /// de la pantalla. No escribe memoria del juego (solo SetCursorPos),
    /// lo que lo hace menos huella que escritura directa.
    /// </summary>
    public class MouseAimbot
    {
        private readonly Settings settings;

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out Point pt);

        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int x, int y);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        public MouseAimbot(Settings settings)
        {
            this.settings = settings;
        }

        /// <summary>
        /// Convierte el nombre de tecla de settings.json a código VK.
        /// </summary>
        private static int KeyToVk(string key)
        {
            switch (key?.ToUpperInvariant())
            {
                case "LBUTTON": return 0x01;
                case "RBUTTON": return 0x02;
                case "LSHIFT": return 0xA0;
                case "LCTRL": return 0xA3;
                case "LALT": return 0xA4;
                case "RCTRL": return 0xA5;
                case "RALT": return 0xA5;
                case "F9": return 0x78;
                case "F10": return 0x79;
                case "F11": return 0x7A;
                case "F12": return 0x7B;
                default:
                    if (!string.IsNullOrEmpty(key) && key.Length == 1)
                        return char.ToUpperInvariant(key[0]);
                    return 0xA5; // RCTRL
            }
        }

        /// <summary>
        /// Un frame de aimbot: si la tecla está presionada, aproxima el cursor
        /// al objetivo. Devuelve true si movió el cursor.
        /// </summary>
        public bool Tick(List<AimTarget> targets, int screenWidth, int screenHeight)
        {
            if (!settings.AimbotEnabled || targets.Count == 0)
                return false;

            if ((GetAsyncKeyState(KeyToVk(settings.AimbotKey)) & 0x8000) == 0)
                return false;

            if (!GetCursorPos(out Point cursor))
                return false;

            float centerX = screenWidth * 0.5f;
            float centerY = screenHeight * 0.5f;

            // Objetivo: cabeza más cercana al centro, dentro del FOV (px).
            AimTarget best = null;
            float bestDist = float.MaxValue;
            foreach (AimTarget t in targets)
            {
                if (!t.Alive)
                    continue;

                float dx = t.Head.X - centerX;
                float dy = t.Head.Y - centerY;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d <= settings.AimbotMaxFovPx && d < bestDist)
                {
                    bestDist = d;
                    best = t;
                }
            }

            if (best == null)
                return false;

            float adx = best.Head.X - cursor.X;
            float ady = best.Head.Y - cursor.Y;
            float dist = (float)Math.Sqrt(adx * adx + ady * ady);
            if (dist < 1f)
                return false;

            // Paso suavizado y acotado: no teletransportar el cursor.
            float smooth = Math.Min(Math.Max(settings.AimbotSmooth, 0.01f), 1f);
            float factor = smooth;
            float maxStep = Math.Max(settings.AimbotMaxStepPx, 1f);
            if (dist * factor > maxStep)
                factor = maxStep / dist;

            SetCursorPos((int)(cursor.X + adx * factor), (int)(cursor.Y + ady * factor));
            return true;
        }
    }
}
