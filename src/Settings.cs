using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace RobRunWallHack
{
    /// <summary>
    /// Estructura de configuración cargada desde settings.json.
    /// Las cadenas de punteros ("cameraChain", "playerArrayChain",
    /// "playerCountChain") usan la convención:
    ///   [a, b, c] => addr = *( *(GameAssemblyBase + a) + b ) + c
    /// (todos los saltos dereferencian salvo el último).
    /// Los offsets se rellenan tras el descubrimiento (ver README).
    /// </summary>
    public class Settings
    {
        // ---- ESP ----
        [JsonPropertyName("maxRange")]
        public float MaxRange { get; set; } = 200.0f;

        [JsonPropertyName("drawBoxes")]
        public bool DrawBoxes { get; set; } = true;

        [JsonPropertyName("drawNames")]
        public bool DrawNames { get; set; } = true;

        [JsonPropertyName("drawHealthBar")]
        public bool DrawHealthBar { get; set; } = true;

        [JsonPropertyName("drawDistance")]
        public bool DrawDistance { get; set; } = true;

        [JsonPropertyName("drawDirectionLine")]
        public bool DrawDirectionLine { get; set; } = true;

        [JsonPropertyName("showHurtPlayers")]
        public bool ShowHurtPlayers { get; set; } = true;

        [JsonPropertyName("boxColor")]
        public string BoxColor { get; set; } = "Lime";

        [JsonPropertyName("hurtBoxColor")]
        public string HurtBoxColor { get; set; } = "Red";

        [JsonPropertyName("nameColor")]
        public string NameColor { get; set; } = "White";

        [JsonPropertyName("lineColor")]
        public string LineColor { get; set; } = "Yellow";

        [JsonPropertyName("healthColor")]
        public string HealthColor { get; set; } = "Green";

        [JsonPropertyName("toggleKey")]
        public string ToggleKey { get; set; } = "F6";

        [JsonPropertyName("enabled")]
        public bool Enabled { get; set; } = true;

        // ---- Proyección ----
        // FOV vertical de la cámara del juego (grados). Ajustar hasta que
        // las cajas "enganchen" con los modelos.
        [JsonPropertyName("fov")]
        public float Fov { get; set; } = 60f;

        // Si el ESP aparece espejado, activar estos flips para calibrar.
        [JsonPropertyName("projectionFlipX")]
        public bool ProjectionFlipX { get; set; }

        [JsonPropertyName("projectionFlipY")]
        public bool ProjectionFlipY { get; set; }

        // Imprime la cámara leída en consola (cada ~2 s) para calibrar.
        [JsonPropertyName("cameraDebug")]
        public bool CameraDebug { get; set; } = true;

        // ---- Offsets (se rellenan tras el descubrimiento, ver README) ----
        [JsonPropertyName("cameraChain")]
        public List<long> CameraChain { get; set; } = new List<long>();

        [JsonPropertyName("cameraPosOffset")]
        public long CameraPosOffset { get; set; }

        [JsonPropertyName("cameraRotOffset")]
        public long CameraRotOffset { get; set; }

        // Cadena hasta el modelo de entidades de la batalla (BattleEntitiesModel).
        // Convención: [a, b, c] => addr = *( *(base + a) + b ) + c
        // (todos los saltos dereferencian salvo el último).
        [JsonPropertyName("entitiesChain")]
        public List<long> EntitiesChain { get; set; } = new List<long>();

        [JsonPropertyName("playerArrayChain")]
        public List<long> PlayerArrayChain { get; set; } = new List<long>();

        [JsonPropertyName("playerCountChain")]
        public List<long> PlayerCountChain { get; set; } = new List<long>();

        // Bytes entre slots del array (8 si son punteros).
        [JsonPropertyName("playerStride")]
        public long PlayerStride { get; set; } = 8;

        // true: cada slot es un puntero al objeto jugador (IL2CPP típico).
        [JsonPropertyName("playerIndirect")]
        public bool PlayerIndirect { get; set; } = true;

        [JsonPropertyName("playerPosOffset")]
        public long PlayerPosOffset { get; set; }

        [JsonPropertyName("playerHealthOffset")]
        public long PlayerHealthOffset { get; set; }

        [JsonPropertyName("playerHealthIsInt")]
        public bool PlayerHealthIsInt { get; set; }

        // 0 = derivar "vivo" de health > 0.
        [JsonPropertyName("playerAliveOffset")]
        public long PlayerAliveOffset { get; set; }

        // 0 = usar el índice del array como id.
        [JsonPropertyName("playerIdOffset")]
        public long PlayerIdOffset { get; set; }

        // Altura de la cabeza sobre la posición (para el aimbot).
        [JsonPropertyName("headHeightY")]
        public float HeadHeightY { get; set; } = 1.6f;

        // ---- Aimbot ----
        [JsonPropertyName("aimbotEnabled")]
        public bool AimbotEnabled { get; set; } = true;

        // Tecla que hay que mantener para que active (RCTRL, RBUTTON, C, V, F9...).
        [JsonPropertyName("aimbotKey")]
        public string AimbotKey { get; set; } = "RCTRL";

        // Radio (px) alrededor del centro donde se busca objetivo.
        [JsonPropertyName("aimbotMaxFovPx")]
        public float AimbotMaxFovPx { get; set; } = 40f;

        // Fracción del salto por frame (0..1). Menor = más lento y natural.
        [JsonPropertyName("aimbotSmooth")]
        public float AimbotSmooth { get; set; } = 0.25f;

        // Tope de movimiento por frame (px).
        [JsonPropertyName("aimbotMaxStepPx")]
        public float AimbotMaxStepPx { get; set; } = 120f;
    }
}
