using System;
using System.Drawing;
using System.Windows.Forms;

namespace RobRunWallHack.Esp
{
    /// <summary>
    /// Ventana superpuesta donde se dibuja el ESP. Transparente (por clave de
    /// color), sin bordes y siempre encima. Un Timer de WinForms redibuja cada
    /// frame; los hotkeys globales (F6/F8/ESC) se registran sobre esta ventana.
    /// </summary>
    public class OverlayForm : Form
    {
        // Ids de hotkey.
        private const int HOTKEY_ESP = 1;
        private const int HOTKEY_SETTINGS = 2;
        private const int HOTKEY_EXIT = 3;

        private readonly ESPManager espManager;
        private readonly Settings settings;
        private readonly string settingsPath;
        private readonly Action applySettings;

        private readonly Bitmap bitmap;
        private readonly Graphics baseGraphics;
        private readonly Timer renderTimer;
        private readonly Hotkeys hotkeys;

        private SettingsOverlay settingsForm;

        /// <summary>
        /// Si el ESP está activo (F6 lo alterna).
        /// </summary>
        public bool EspEnabled { get; set; }

        public OverlayForm(ESPManager espManager, Settings settings,
            string settingsPath, Action applySettings)
        {
            this.espManager = espManager;
            this.settings = settings;
            this.settingsPath = settingsPath;
            this.applySettings = applySettings;
            EspEnabled = settings.Enabled;

            // Configuración de la ventana superpuesta.
            FormBorderStyle = FormBorderStyle.None;
            BackColor = Color.Black;
            TransparencyKey = Color.Black;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(0, 0);
            Size = new Size(Screen.PrimaryScreen.Bounds.Width, Screen.PrimaryScreen.Bounds.Height);
            WindowState = FormWindowState.Maximized;
            TopMost = true;
            ShowInTaskbar = false;
            DoubleBuffered = true;

            // Bitmap intermedio: se dibuja en memoria y se vuelca a pantalla.
            bitmap = new Bitmap(Screen.PrimaryScreen.Bounds.Width, Screen.PrimaryScreen.Bounds.Height);
            baseGraphics = Graphics.FromImage(bitmap);

            // Refresco del overlay (~60 FPS).
            renderTimer = new Timer();
            renderTimer.Interval = 16;
            renderTimer.Tick += (s, e) => RenderFrame();
            renderTimer.Start();

            // Hotkeys globales: F6 = on/off, F8 = ajustes, ESC = salir.
            // Acceder a Handle fuerza la creación del handle con los estilos ya fijados.
            IntPtr windowHandle = Handle;
            hotkeys = new Hotkeys(windowHandle);
            hotkeys.Register(HOTKEY_ESP, Hotkeys.VK_F6);
            hotkeys.Register(HOTKEY_SETTINGS, Hotkeys.VK_F8);
            hotkeys.Register(HOTKEY_EXIT, Hotkeys.VK_ESCAPE);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Hotkeys.WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == HOTKEY_ESP)
                    EspEnabled = !EspEnabled;
                else if (id == HOTKEY_SETTINGS)
                    ToggleSettings();
                else if (id == HOTKEY_EXIT)
                    Application.Exit();
            }
            base.WndProc(ref m);
        }

        /// <summary>
        /// Abre o cierra el panel de ajustes (F8).
        /// </summary>
        private void ToggleSettings()
        {
            if (settingsForm == null)
                settingsForm = new SettingsOverlay(settings, settingsPath, applySettings);

            if (settingsForm.Visible)
                settingsForm.Hide();
            else
            {
                settingsForm.Show();
                settingsForm.BringToFront();
            }
        }

        /// <summary>
        /// Dibuja el frame completo sobre la ventana.
        /// </summary>
        public void RenderFrame()
        {
            if (Handle == IntPtr.Zero)
                return;

            // Limpiar con el color de transparencia.
            baseGraphics.Clear(Color.Black);

            if (EspEnabled)
            {
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    espManager.Render(g);
                }
            }

            // Volcar el bitmap a la ventana.
            using (Graphics screen = Graphics.FromHwnd(Handle))
            {
                screen.DrawImage(bitmap, 0, 0);
            }
        }

        /// <summary>
        /// Libera los recursos (timer, hotkeys, gráficos y bitmap).
        /// </summary>
        public void Cleanup()
        {
            renderTimer?.Stop();
            hotkeys?.Dispose();
            baseGraphics?.Dispose();
            bitmap?.Dispose();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                Cleanup();
            base.Dispose(disposing);
        }
    }
}
