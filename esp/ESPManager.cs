using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using RobRunWallHack.Memory;

namespace RobRunWallHack.Esp
{
    /// <summary>
    /// Representa una posición en la pantalla (2D) junto a la profundidad.
    /// </summary>
    public struct ScreenPoint
    {
        public float X;
        public float Y;
        public float Depth;

        public ScreenPoint(float x, float y, float depth)
        {
            X = x;
            Y = y;
            Depth = depth;
        }
    }

    /// <summary>
    /// Objetivo del aimbot: jugador + su cabeza (y cuerpo) ya proyectados.
    /// </summary>
    public class AimTarget
    {
        public Player Player;
        public ScreenPoint Head;
        public ScreenPoint Body;

        public AimTarget(Player player, ScreenPoint head, ScreenPoint body)
        {
            Player = player;
            Head = head;
            Body = body;
        }

        public bool Alive => Player.IsAlive;
    }

    /// <summary>
    /// Gestiona los jugadores: los actualiza, filtra por rango, los proyecta
    /// del mundo 3D a la pantalla 2D y ordena el dibujo a través del ESPRenderer.
    /// La proyección usa yaw/pitch de la cámara (los saca el GameReader del
    /// cuaternión de Unity) y una base right/forward/up consistente.
    /// </summary>
    public class ESPManager
    {
        private readonly object sync = new object();
        private readonly ESPRenderer renderer;
        private readonly float screenWidth;
        private readonly float screenHeight;
        private float fov;

        // Rango máximo de visualización y flips de calibración (mutables).
        private float maxRange;
        private bool flipX;
        private bool flipY;

        private readonly List<Player> players = new List<Player>();

        // Cámara (se actualiza en cada frame).
        private Vector3 cameraPosition;
        private Vector3 cameraRotation; // (yaw, pitch, 0) en grados

        public ESPManager(ESPRenderer renderer, float maxRange,
            float screenWidth, float screenHeight, float fov)
        {
            this.renderer = renderer;
            this.maxRange = maxRange;
            this.screenWidth = screenWidth;
            this.screenHeight = screenHeight;
            this.fov = fov;
        }

        public int PlayerCount
        {
            get { lock (sync) { return players.Count; } }
        }

        /// <summary>
        /// Actualiza el rango máximo de visualización en vivo.
        /// </summary>
        public void SetMaxRange(float maxRange)
        {
            this.maxRange = maxRange;
        }

        /// <summary>
        /// Actualiza el FOV vertical (calibración de la proyección).
        /// </summary>
        public void SetFov(float fov)
        {
            this.fov = fov;
        }

        /// <summary>
        /// Flips de calibración si el ESP queda espejado.
        /// </summary>
        public void SetProjectionFlip(bool flipX, bool flipY)
        {
            this.flipX = flipX;
            this.flipY = flipY;
        }

        /// <summary>
        /// Actualiza la posición y rotación de la cámara.
        /// </summary>
        public void UpdateCamera(Vector3 cameraPosition, Vector3 cameraRotation)
        {
            lock (sync)
            {
                this.cameraPosition = cameraPosition;
                this.cameraRotation = cameraRotation;
            }
        }

        /// <summary>
        /// Sustituye la lista de jugadores leídos de memoria.
        /// </summary>
        public void UpdatePlayers(List<Player> newPlayers)
        {
            lock (sync)
            {
                players.Clear();
                players.AddRange(newPlayers);
            }
        }

        /// <summary>
        /// Proyecta una posición del mundo a pantalla. Devuelve null si el
        /// objetivo está detrás de la cámara.
        /// </summary>
        public ScreenPoint? Project(Vector3 worldPos)
        {
            Vector3 camPos, camRot;
            lock (sync)
            {
                camPos = cameraPosition;
                camRot = cameraRotation;
            }
            return ProjectAt(worldPos, camPos, camRot);
        }

        /// <summary>
        /// Jugadores dentro de rango, ordenados de más cercano a más lejano
        /// (con proyección ya calculada), para el aimbot.
        /// </summary>
        public List<AimTarget> GetAimTargets()
        {
            List<Player> snapshot;
            Vector3 camPos, camRot;
            lock (sync)
            {
                snapshot = GetSortedPlayersLocked();
                camPos = cameraPosition;
                camRot = cameraRotation;
            }

            List<AimTarget> targets = new List<AimTarget>();
            foreach (Player player in snapshot)
            {
                ScreenPoint? head = ProjectAt(player.HeadPosition, camPos, camRot);
                if (head == null)
                    continue;

                ScreenPoint? body = ProjectAt(player.Position, camPos, camRot);
                targets.Add(new AimTarget(player, head.Value, body ?? head.Value));
            }
            return targets;
        }

        /// <summary>
        /// Dibuja un frame completo: todos los jugadores en rango y sus
        /// líneas de dirección, sobre el Graphics indicado.
        /// </summary>
        public void Render(Graphics g)
        {
            List<Player> snapshot;
            Vector3 camPos, camRot;
            lock (sync)
            {
                snapshot = GetSortedPlayersLocked();
                camPos = cameraPosition;
                camRot = cameraRotation;
            }

            List<ScreenPoint> points = new List<ScreenPoint>();
            foreach (Player player in snapshot)
            {
                ScreenPoint? sp = ProjectAt(player.Position, camPos, camRot);
                if (sp == null)
                    continue;

                points.Add(sp.Value);
                renderer.DrawPlayer(g, player, sp.Value, 1.8f);
            }

            // Líneas de dirección desde el centro hacia cada jugador visible.
            foreach (ScreenPoint sp in points)
                renderer.DrawDirectionLine(g, sp);
        }

        /// <summary>
        /// Proyección sin lock (el caller ya tiene snapshot de cámara/jugadores).
        /// Base de cámara: forward a partir de yaw/pitch, right = cross(up, fwd).
        /// </summary>
        private ScreenPoint? ProjectAt(Vector3 worldPos, Vector3 camPos, Vector3 camRot)
        {
            const float Deg = (float)(Math.PI / 180.0);
            float yaw = camRot.X * Deg;
            float pitch = camRot.Y * Deg;
            float cosPitch = (float)Math.Cos(pitch);

            Vector3 f = new Vector3(
                (float)Math.Sin(yaw) * cosPitch,
                (float)Math.Sin(pitch),
                (float)Math.Cos(yaw) * cosPitch);

            Vector3 up = new Vector3(0f, 1f, 0f);
            Vector3 r = Normalize(Cross(up, f));
            Vector3 u = Cross(f, r);
            if (flipX) r = Neg(r);
            if (flipY) u = Neg(u);

            // Vector desde la cámara hasta el objetivo.
            Vector3 rel = new Vector3(
                worldPos.X - camPos.X,
                worldPos.Y - camPos.Y,
                worldPos.Z - camPos.Z);

            // Detrás de la cámara: no se proyecta.
            float cz = Dot(rel, f);
            if (cz <= 0.001f)
                return null;

            float cx = Dot(rel, r);
            float cy = Dot(rel, u);

            // Proyección en perspectiva (FOV vertical).
            float focal = (screenHeight * 0.5f) / (float)Math.Tan(fov * Deg * 0.5f);
            float sx = screenWidth * 0.5f + (cx / cz) * focal;
            float sy = screenHeight * 0.5f - (cy / cz) * focal;

            return new ScreenPoint(sx, sy, cz);
        }

        private List<Player> GetSortedPlayersLocked()
        {
            return players.Where(IsInRange).OrderBy(p => p.Distance).ToList();
        }

        /// <summary>
        /// Comprueba si un jugador está dentro del rango máximo.
        /// </summary>
        private bool IsInRange(Player player)
        {
            return player.Distance <= maxRange;
        }

        private static Vector3 Cross(Vector3 a, Vector3 b)
        {
            return new Vector3(
                a.Y * b.Z - a.Z * b.Y,
                a.Z * b.X - a.X * b.Z,
                a.X * b.Y - a.Y * b.X);
        }

        private static float Dot(Vector3 a, Vector3 b)
        {
            return a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        }

        private static Vector3 Normalize(Vector3 v)
        {
            float len = (float)Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);
            if (len < 1e-6f)
                return new Vector3(0f, 0f, 1f);
            return new Vector3(v.X / len, v.Y / len, v.Z / len);
        }

        private static Vector3 Neg(Vector3 v)
        {
            return new Vector3(-v.X, -v.Y, -v.Z);
        }
    }
}
