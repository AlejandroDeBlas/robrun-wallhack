using System;
using System.Drawing;
using RobRunWallHack.Memory;

namespace RobRunWallHack.Esp
{
    /// <summary>
    /// Clase encargada de dibujar los elementos visuales (ESP) sobre un Graphics:
    /// cajas, nombres, barras de salud, distancia y líneas de dirección.
    /// No proyecta nada por sí misma: recibe posiciones ya proyectadas.
    /// </summary>
    public class ESPRenderer : IDisposable
    {
        // Fuentes (Inter si está instalada, sans-serif genérica si no).
        private readonly Font nameFont = new Font(GetFontFamily(), 10f, FontStyle.Bold);
        private readonly Font smallFont = new Font(GetFontFamily(), 8f, FontStyle.Regular);

        /// <summary>
        /// Devuelve la familia Inter si está instalada, o una sans-serif genérica.
        /// </summary>
        public static FontFamily GetFontFamily()
        {
            // Inter si está instalada; si no, sans-serif genérica.
            try
            {
                return new FontFamily("Inter");
            }
            catch (ArgumentException)
            {
                return FontFamily.GenericSansSerif;
            }
        }

        // Colores configurables (actualizables en vivo desde el panel de ajustes).
        private Color boxColor;
        private Color hurtBoxColor;
        private Color nameColor;
        private Color lineColor;
        private Color healthColor;

        public ESPRenderer(Color boxColor, Color hurtBoxColor, Color nameColor,
            Color lineColor, Color healthColor)
        {
            UpdateColors(boxColor, hurtBoxColor, nameColor, lineColor, healthColor);
        }

        /// <summary>
        /// Actualiza los colores en vivo (el panel de ajustes lo llama al cambiar).
        /// </summary>
        public void UpdateColors(Color boxColor, Color hurtBoxColor, Color nameColor,
            Color lineColor, Color healthColor)
        {
            this.boxColor = boxColor;
            this.hurtBoxColor = hurtBoxColor;
            this.nameColor = nameColor;
            this.lineColor = lineColor;
            this.healthColor = healthColor;
        }

        /// <summary>
        /// Dibuja un jugador completo: caja, barra de salud, nombre y distancia.
        /// </summary>
        public void DrawPlayer(Graphics g, Player player, ScreenPoint screenPoint, float halfHeight)
        {
            float centerX = screenPoint.X;
            float centerY = screenPoint.Y;

            // Dimensiones de la caja según la profundidad (más pequeña si está lejos).
            float boxWidth = 50f / screenPoint.Depth;
            float boxHeight = (halfHeight * 100f) / screenPoint.Depth;
            if (boxWidth < 5f) boxWidth = 5f;
            if (boxHeight < 5f) boxHeight = 5f;

            Rectangle box = new Rectangle(
                (int)(centerX - boxWidth * 0.5f),
                (int)(centerY - boxHeight * 0.5f),
                (int)boxWidth,
                (int)boxHeight);

            // Caja (roja si el jugador está herido).
            Color currentBox = player.Health < 50f ? hurtBoxColor : boxColor;
            g.DrawRectangle(new Pen(currentBox, 1.5f), box);

            // Barra de salud en la parte inferior de la caja.
            DrawHealthBar(g, player.Health, box);

            // Nombre encima de la caja, distancia debajo.
            using (Brush brush = new SolidBrush(nameColor))
            {
                g.DrawString(player.Name, nameFont, brush, box.Left, box.Top - 15f);
                g.DrawString(player.Distance.ToString("0.0") + "m", smallFont, brush, box.Left, box.Top - 5f);
            }
        }

        /// <summary>
        /// Dibuja la barra de salud rellena según el porcentaje de vida.
        /// </summary>
        private void DrawHealthBar(Graphics g, float health, Rectangle box)
        {
            float pct = Math.Clamp(health, 0f, 100f) / 100f;
            int barWidth = (int)(box.Width * pct);
            Rectangle bar = new Rectangle(box.Left, box.Bottom - 5, barWidth, 3);
            using (Brush brush = new SolidBrush(healthColor))
                g.FillRectangle(brush, bar);
        }

        /// <summary>
        /// Dibuja la línea de dirección desde el centro de la pantalla al jugador.
        /// </summary>
        public void DrawDirectionLine(Graphics g, ScreenPoint screenPoint)
        {
            Point start = new Point((int)(g.VisibleClipBounds.Width * 0.5f), (int)(g.VisibleClipBounds.Height * 0.5f));
            Point end = new Point((int)screenPoint.X, (int)screenPoint.Y);
            using (Pen pen = new Pen(lineColor, 1f))
                g.DrawLine(pen, start, end);
        }

        public void Dispose()
        {
            nameFont?.Dispose();
            smallFont?.Dispose();
        }
    }
}
