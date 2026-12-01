using System;
using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Windows.Forms;

namespace RobRunWallHack.Esp
{
    /// <summary>
    /// Panel de ajustes superpuesto al juego (F8). Modifica la configuración en
    /// vivo y la guarda en settings.json. Ocultar/cerrar el panel no cierra la app.
    /// </summary>
    public class SettingsOverlay : Form
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions { WriteIndented = true };

        private readonly Settings settings;
        private readonly string settingsPath;
        private readonly Action applyCallback;

        public SettingsOverlay(Settings settings, string settingsPath, Action applyCallback)
        {
            this.settings = settings;
            this.settingsPath = settingsPath;
            this.applyCallback = applyCallback;

            Text = "Ajustes";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ControlBox = false;
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(20, 20, 20);
            ForeColor = Color.White;
            Font = new Font(ESPRenderer.GetFontFamily(), 9.75f, FontStyle.Regular);
            ClientSize = new Size(460, 500);
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;

            BuildUi();
        }

        private void BuildUi()
        {
            Label title = MakeLabel("Ajustes — ROB RUN Wallhack", 42f, FontStyle.Bold);
            AddControl(title, 12, 10);

            AddCheck("cbBoxes", "Cajas", "DrawBoxes", 12, 50);
            AddCheck("cbNames", "Nombres", "DrawNames", 12, 82);
            AddCheck("cbHealthBar", "Barra de salud", "DrawHealthBar", 12, 114);
            AddCheck("cbDistance", "Distancia", "DrawDistance", 12, 146);
            AddCheck("cbDirectionLine", "Línea de dirección", "DrawDirectionLine", 12, 178);
            AddCheck("cbHurt", "Resaltar heridos", "ShowHurtPlayers", 12, 210);

            Label rangeLabel = MakeLabel("Rango máximo", 9.75f, FontStyle.Regular);
            AddControl(rangeLabel, 12, 252);
            NumericUpDown range = new NumericUpDown
            {
                Minimum = 10,
                Maximum = 1000,
                DecimalPlaces = 0,
                Width = 90,
                Value = (decimal)Math.Round(settings.MaxRange),
                BackColor = Color.FromArgb(40, 40, 40),
                ForeColor = Color.White,
            };
            range.ValueChanged += (s, e) =>
            {
                settings.MaxRange = (float)range.Value;
                Apply();
            };
            AddControl(range, 150, 248);

            Label colorsLabel = MakeLabel("Colores", 9.75f, FontStyle.Regular);
            AddControl(colorsLabel, 12, 288);

            AddColorButton("btnBoxColor", "Caja", settings.BoxColor, v => settings.BoxColor = v, 12, 320);
            AddColorButton("btnHurtColor", "Herido", settings.HurtBoxColor, v => settings.HurtBoxColor = v, 92, 320);
            AddColorButton("btnNameColor", "Nombre", settings.NameColor, v => settings.NameColor = v, 172, 320);
            AddColorButton("btnLineColor", "Línea", settings.LineColor, v => settings.LineColor = v, 252, 320);
            AddColorButton("btnHealthColor", "Salud", settings.HealthColor, v => settings.HealthColor = v, 332, 320);

            AddCheck("cbAimbot", "Aimbot (mantén la tecla de settings.json)", "AimbotEnabled", 12, 352);

            Label hotkeysLabel = MakeLabel("F6 = on/off   ·   F8 = ajustes   ·   ESC = salir", 9f, FontStyle.Italic);
            AddControl(hotkeysLabel, 12, 384);

            Button save = MakeButton("Guardar", 12, 414, 120);
            save.Click += (s, e) => SaveSettings();
            Button close = MakeButton("Cerrar", 142, 414, 120);
            close.Click += (s, e) => Hide();

            Label status = MakeLabel("", 9f, FontStyle.Regular);
            status.Name = "lblStatus";
            AddControl(status, 12, 452);
        }

        private void AddCheck(string name, string text, string propertyName, int x, int y)
        {
            CheckBox cb = new CheckBox
            {
                Name = name,
                Text = text,
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Location = new Point(x, y),
                AutoSize = true,
                Checked = GetBool(propertyName),
            };
            cb.CheckedChanged += (s, e) =>
            {
                SetBool(propertyName, cb.Checked);
                Apply();
            };
            AddControl(cb, x, y);
        }

        private void AddColorButton(string name, string text, string colorName, Action<string> setter, int x, int y)
        {
            Button btn = new Button
            {
                Name = name,
                Width = 76,
                Height = 30,
                TextAlign = ContentAlignment.MiddleCenter,
            };
            btn.BackColor = ParseColorSafe(colorName);
            btn.Text = "";
            btn.Location = new Point(x, y);
            btn.Click += (s, e) =>
            {
                using (ColorDialog dlg = new ColorDialog { Color = btn.BackColor })
                {
                    if (dlg.ShowDialog() == DialogResult.OK)
                    {
                        btn.BackColor = dlg.Color;
                        setter(ToHex(dlg.Color));
                        Apply();
                    }
                }
            };
            AddControl(btn, x, y);
        }

        private void SaveSettings()
        {
            try
            {
                File.WriteAllText(settingsPath, JsonSerializer.Serialize(settings, JsonOptions));
            }
            catch (Exception ex)
            {
                Status(ex.Message);
            }
        }

        private void Status(string text)
        {
            if (Controls["lblStatus"] is Label lbl)
                lbl.Text = text;
        }

        private void Apply()
        {
            applyCallback?.Invoke();
        }

        private bool GetBool(string propertyName)
        {
            return (bool)typeof(Settings).GetProperty(propertyName).GetValue(settings);
        }

        private void SetBool(string propertyName, bool value)
        {
            typeof(Settings).GetProperty(propertyName).SetValue(settings, value);
        }

        private static Color ParseColorSafe(string colorName)
        {
            try
            {
                return ColorTranslator.FromHtml(colorName);
            }
            catch (Exception)
            {
                return Color.Yellow;
            }
        }

        private static string ToHex(Color color)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}", color.R, color.G, color.B);
        }

        private Label MakeLabel(string text, float size, FontStyle style)
        {
            Label label = new Label
            {
                Text = text,
                Font = new Font(ESPRenderer.GetFontFamily(), size, style),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                AutoSize = true,
            };
            return label;
        }

        private Button MakeButton(string text, int x, int y, int width)
        {
            Button btn = new Button
            {
                Text = text,
                Width = width,
                Height = 28,
                Location = new Point(x, y),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(45, 45, 45),
                ForeColor = Color.White,
            };
            return btn;
        }

        private void AddControl(Control control, int x, int y)
        {
            control.Location = new Point(x, y);
            Controls.Add(control);
        }
    }
}
