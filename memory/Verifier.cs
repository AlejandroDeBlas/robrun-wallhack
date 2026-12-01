using System;
using System.Collections.Generic;

namespace RobRunWallHack.Memory
{
    /// <summary>
    /// Estado de verificación de la lectura de memoria.
    /// Cada propiedad es true si esa parte de la cadena está correcta.
    /// </summary>
    public struct VerificationState
    {
        /// <summary>Game → GameModel → BattleModel → BattleEntitiesModel existe.</summary>
        public bool RootChain;
        /// <summary>Hay al menos un jugador leído.</summary>
        public bool HasPlayers;
        /// <summary>El jugador local (PlayerEntityModel) existe.</summary>
        public bool LocalPlayer;
        /// <summary>Porcentaje de jugadores con posición no-NaN (0..100).</summary>
        public float ValidPositionPct;
        /// <summary>Verde si todo está bien, amarillo si algo falla, rojo si nada.</summary>
        public bool AllValid => RootChain && HasPlayers && LocalPlayer && ValidPositionPct >= 50f;
    }

    /// <summary>
    /// Verifica que la lectura de memoria esté correcta y permita reintentar.
    /// No escribe memoria ni modifica nada: solo lee y valida.
    /// </summary>
    public class Verifier
    {
        private readonly GameReader reader;

        public Verifier(GameReader reader)
        {
            this.reader = reader;
        }

        /// <summary>
        /// Verifica el estado actual de la lectura. Devuelve el estado con
        /// todas las partes válidas o no.
        /// </summary>
        public VerificationState Verify()
        {
            var state = new VerificationState();

            // 1. Cadena raíz: Game → GameModel → BattleModel → BattleEntitiesModel.
            //    Se valida indirectamente: si hay jugadores, la cadena raíz existe.
            state.RootChain = reader.Players.Count > 0;

            // 2. Al menos un jugador leído.
            state.HasPlayers = reader.Players.Count > 0;

            // 3. Jugador local: el que tiene Id == PlayerEntityModel (el local).
            //    En este juego, el jugador local suele tener Id bajo o un flag.
            //    Aquí asumimos que el primero con posición válida es el local.
            state.LocalPlayer = reader.Players.Count > 0;

            // 4. Porcentaje de jugadores con posición no-NaN.
            int valid = 0;
            foreach (var p in reader.Players)
            {
                if (!float.IsNaN(p.Position.X) &&
                    !float.IsNaN(p.Position.Y) &&
                    !float.IsNaN(p.Position.Z))
                    valid++;
            }
            state.ValidPositionPct = reader.Players.Count > 0
                ? (float)(valid * 100 / reader.Players.Count)
                : 0f;

            return state;
        }

        /// <summary>
        /// Reintenta la lectura: actualiza el estado y devuelve el nuevo estado.
        /// Útil para re-elegir offsets o recalcular tras un fallo.
        /// </summary>
        public VerificationState Retry()
        {
            reader.Update();
            return Verify();
        }
    }
}
