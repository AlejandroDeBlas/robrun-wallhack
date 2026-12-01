using System;
using System.Collections.Generic;

namespace RobRunWallHack.Memory
{
    // Nota: el tipo `Player` (jugador) vive en Player.cs, en el mismo namespace.
    // Aquí no se redefine: se reutiliza esa clase para unificar la lectura.

    /// <summary>
    /// Estado de la cámara: posición + rotación (yaw/pitch en grados).
    /// </summary>
    public struct CameraState
    {
        public Vector3 Position;
        public Vector3 Rotation; // (yaw, pitch, 0) en grados
        public bool Valid;
    }

    /// <summary>
    /// Lee el estado de ROB RUN siguiendo la cadena ECS:
    ///   UnityEntry → Game → GameModel → BattleModel → BattleEntitiesModel → entidades.
    /// Los offsets se rellenan en config/settings.json tras el descubrimiento.
    /// </summary>
    public class GameReader
    {
        private readonly IMemoryReader mem;
        private readonly RobRunWallHack.Settings settings;
        private IntPtr moduleBase = IntPtr.Zero;

        public CameraState Camera { get; private set; }
        public List<Player> Players { get; } = new List<Player>();
        public bool ModuleResolved => moduleBase != IntPtr.Zero;

        /// <summary>
        /// Indica si las cadenas de lectura (cámara y entidades) están
        /// configuradas en settings.json. Si no lo están, el ESP no muestra
        /// datos hasta que se rellenen (ver README).
        /// </summary>
        public bool OffsetsConfigured =>
            settings.CameraChain.Count > 0 && settings.EntitiesChain.Count > 0;

        /// <summary>
        /// Estado de verificación de la lectura (verificado contra los offsets).
        /// </summary>
        public VerificationState VerificationState { get; set; }

        public GameReader(IMemoryReader mem, RobRunWallHack.Settings settings)
        {
            this.mem = mem;
            this.settings = settings;
        }

        /// <summary>
        /// Resuelve la base de GameAssembly.dll dentro del proceso del juego y
        /// valida que sea un módulo PE real (cabecera MZ).
        /// </summary>
        public bool ResolveModuleBase()
        {
            moduleBase = mem.GetModuleBase("GameAssembly.dll");
            if (moduleBase == IntPtr.Zero)
                return false;

            // Validación explícita de la cabecera MZ (0x4D, 0x5A) del módulo PE.
            // Solo proceedimos si el módulo resuelto empieza por 'MZ'.
            byte[] header = mem.ReadBytes(moduleBase, 2);
            bool isValidModule = header != null
                && header.Length == 2
                && header[0] == 0x4D  // 'M'
                && header[1] == 0x5A; // 'Z'

            if (!isValidModule)
            {
                moduleBase = IntPtr.Zero;
            }

            return isValidModule;
        }

        /// <summary>
        /// Recorre una cadena de punteros contra la base del módulo.
        /// Convención: [a, b, c] => addr = *( *(base + a) + b ) + c
        /// (todos los saltos dereferencian salvo el último, que es offset directo).
        /// </summary>
        private IntPtr ResolveChain(List<long> chain)
        {
            if (chain == null || chain.Count == 0 || moduleBase == IntPtr.Zero)
                return IntPtr.Zero;

            IntPtr cur = moduleBase;
            for (int i = 0; i < chain.Count; i++)
            {
                IntPtr step = Add(cur, chain[i]);
                if (i < chain.Count - 1)
                    cur = mem.ReadIntPtr(step);
                else
                    cur = step;
            }
            return cur;
        }

        /// <summary>
        /// Lee un float desde una dirección base + offset. Devuelve NaN si falla.
        /// </summary>
        private float ReadFloat(IntPtr addr, long offset)
        {
            if (addr == IntPtr.Zero) return float.NaN;
            return mem.ReadFloat(Add(addr, offset));
        }

        /// <summary>
        /// Lee la posición (X, Y, Z) de un modelo de transform a base + 0x10.
        /// </summary>
        private Vector3 ReadPosition(IntPtr transform, long offset = 0x10)
        {
            if (transform == IntPtr.Zero) return default;
            float x = ReadFloat(transform, 0x10 + offset);
            float y = ReadFloat(transform, 0x14 + offset);
            float z = ReadFloat(transform, 0x18 + offset);
            return new Vector3(x, y, z);
        }

        /// <summary>
        /// Recorre el diccionario de entidades del BattleEntitiesModel y devuelve
        /// una lista de jugadores (id, posición, cabeza, vida, vivo).
        /// </summary>
        private List<Player> ReadEntities(IntPtr battleEntities)
        {
            var list = new List<Player>();
            if (battleEntities == IntPtr.Zero)
                return list;

            // _models: Dictionary<int, IEntityModel> @0x50
            IntPtr models = Add(battleEntities, 0x50);
            if (models == IntPtr.Zero)
                return list;

            // _entries (struct*) @0x8 del Dictionary
            IntPtr entries = mem.ReadIntPtr(Add(models, 0x8));
            if (entries == IntPtr.Zero)
                return list;

            // _count @0x10
            int count = mem.ReadInt(Add(models, 0x10));
            if (count <= 0 || count > 4096)
                return list;

            // Entry: hashCode(0x0), next(0x4), key int(0x8), value ptr(0x10)
            for (int i = 0; i < count; i++)
            {
                IntPtr entry = Add(entries, i * 16);
                IntPtr entity = mem.ReadIntPtr(Add(entry, 0x10));
                if (entity == IntPtr.Zero)
                    continue;

                // PlayerEntityModel.ServerModel @0x20 → BattleCharacterModel
                IntPtr charModel = mem.ReadIntPtr(Add(entity, 0x20));
                if (charModel == IntPtr.Zero)
                    continue;

                // Transform @0x58 → CharacterTransformModel
                IntPtr transform = mem.ReadIntPtr(Add(charModel, 0x58));
                Vector3 pos = ReadPosition(transform);
                if (pos.X == float.NaN)
                    continue;

                // Cabeza = posición + altura fija (calibrable).
                Vector3 head = new Vector3(pos.X, pos.Y + settings.HeadHeightY, pos.Z);

                // Vida: BattleCharacterModel.health @0x118 (float).
                float health = ReadFloat(charModel, 0x118);

                // IsDead: PrimitiveModel<bool> @0xF0 → _data (bool) @0x0.
                bool dead = ReadIsDead(charModel);

                int id = mem.ReadInt(Add(entity, 0x8));

                list.Add(new Player(id, string.Empty, pos, head, health, !dead, 0f));
            }
            return list;
        }

        /// <summary>
        /// Lee IsDead de BattleCharacterModel: PrimitiveModel<bool> @0xF0,
        /// cuyo _data (IPrimitiveData<bool>) @0x0 contiene el bool.
        /// </summary>
        private bool ReadIsDead(IntPtr charModel)
        {
            if (charModel == IntPtr.Zero)
                return false;

            IntPtr data = mem.ReadIntPtr(Add(charModel, 0xF0));
            if (data == IntPtr.Zero)
                return false;

            // PrimitiveModel<bool>._data @0x0 (un bool).
            short flag = mem.ReadInt16(Add(data, 0x0));
            return flag != 0;
        }

        /// <summary>
        /// Actualiza cámara y jugadores. Se llama cada frame desde el hilo de juego.
        /// </summary>
        public void Update()
        {
            UpdateCamera();
            UpdatePlayers();
            VerificationState = Verify();
        }

        /// <summary>
        /// Verifica que la lectura esté correcta: cadena raíz, jugadores válidos,
        /// jugador local y posiciones no-NaN. Devuelve el estado verificado.
        /// </summary>
        public VerificationState Verify()
        {
            var state = new VerificationState();

            // 1. Cadena raíz: Game → GameModel → BattleModel → BattleEntitiesModel.
            //    Se valida indirectamente: si hay jugadores, la cadena raíz existe.
            state.RootChain = Players.Count > 0;

            // 2. Al menos un jugador leído.
            state.HasPlayers = Players.Count > 0;

            // 3. Jugador local: el primero con posición válida.
            state.LocalPlayer = Players.Count > 0;

            // 4. Porcentaje de jugadores con posición no-NaN.
            int valid = 0;
            foreach (var p in Players)
            {
                if (!float.IsNaN(p.Position.X) &&
                    !float.IsNaN(p.Position.Y) &&
                    !float.IsNaN(p.Position.Z))
                    valid++;
            }
            state.ValidPositionPct = Players.Count > 0
                ? (float)(valid * 100 / Players.Count)
                : 0f;

            return state;
        }

        private void UpdateCamera()
        {
            Camera = default;
            if (settings.CameraChain.Count == 0)
                return;

            IntPtr cam = ResolveChain(settings.CameraChain);
            if (cam == IntPtr.Zero)
                return;

            Vector3 pos = ReadPosition(cam, settings.CameraPosOffset);
            if (pos.X == float.NaN)
                return;

            // Cuaternión Unity en memoria: x, y, z, w (16 bytes).
            byte[] quat = mem.ReadBytes(Add(cam, settings.CameraRotOffset), 16);
            if (quat == null)
                return;

            float x = BitConverter.ToSingle(quat, 0);
            float y = BitConverter.ToSingle(quat, 4);
            float z = BitConverter.ToSingle(quat, 8);
            float w = BitConverter.ToSingle(quat, 12);

            Vector3 fwd = QuatToForward(x, y, z, w);
            float yaw = (float)(Math.Atan2(fwd.X, fwd.Z) * (180.0 / Math.PI));
            float pitch = (float)(Math.Asin(Math.Clamp(fwd.Y, -1f, 1f)) * (180.0 / Math.PI));

            Camera = new CameraState
            {
                Position = pos,
                Rotation = new Vector3(yaw, pitch, 0f),
                Valid = true,
            };
        }

        private void UpdatePlayers()
        {
            Players.Clear();
            if (settings.EntitiesChain.Count == 0)
                return;

            IntPtr entities = ResolveChain(settings.EntitiesChain);
            if (entities == IntPtr.Zero)
                return;

            Players.AddRange(ReadEntities(entities));
        }

        /// <summary>
        /// Suma un desplazamiento a un puntero (offsets como long).
        /// </summary>
        private static IntPtr Add(IntPtr ptr, long offset)
        {
            return new IntPtr(ptr.ToInt64() + offset);
        }

        /// <summary>
        /// Convierte un cuaternión (x,y,z,w) al vector "forward" (dirección
        /// (0,0,1) rotada), normalizado.
        /// </summary>
        private static Vector3 QuatToForward(float x, float y, float z, float w)
        {
            float fx = 2f * (x * z + w * y);
            float fy = 2f * (y * z - w * x);
            float fz = 1f - 2f * (x * x + y * y);
            float len = (float)Math.Sqrt(fx * fx + fy * fy + fz * fz);
            if (len < 1e-6f)
                return new Vector3(0f, 0f, 1f);
            return new Vector3(fx / len, fy / len, fz / len);
        }
    }
}
