using System;

namespace RobRunWallHack.Memory
{
    /// <summary>
    /// Representa un punto o vector en el espacio 3D (X, Y, Z).
    /// Se usa para posiciones de cuerpo y cabeza de los jugadores.
    /// </summary>
    public struct Vector3
    {
        public float X;
        public float Y;
        public float Z;

        public Vector3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        /// <summary>
        /// Calcula la distancia horizontal (solo plano XZ) entre este vector y el destino.
        /// Ignora la altura, que es lo que nos interesa para el ESP.
        /// </summary>
        public float DistanceTo2D(Vector3 other)
        {
            float dx = X - other.X;
            float dz = Z - other.Z;
            return (float)Math.Sqrt((dx * dx) + (dz * dz));
        }
    }

    /// <summary>
    /// Representa un jugador (enemigo) en el mundo del juego.
    /// Contiene todos los datos leídos de la memoria para el ESP/wallhack.
    /// </summary>
    public class Player
    {
        public int Id;
        public string Name;
        public Vector3 Position;
        public Vector3 HeadPosition;
        public float Health;
        public bool IsAlive;
        public float Distance;

        public Player(int id, string name, Vector3 position, Vector3 headPosition, float health, bool isAlive, float distance)
        {
            Id = id;
            Name = name;
            Position = position;
            HeadPosition = headPosition;
            Health = health;
            IsAlive = isAlive;
            Distance = distance;
        }

        /// <summary>
        /// Calcula la distancia 2D desde una posición de referencia (por ejemplo, la cámara).
        /// </summary>
        public float GetDistanceFrom(Vector3 reference)
        {
            return Position.DistanceTo2D(reference);
        }
    }
}
