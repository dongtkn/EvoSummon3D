using System;
using System.Globalization;

namespace EvoSummon.Core.Simulation
{
    /// <summary>
    /// Pure C# 2D horizontal-plane coordinate (X, Z) used in deterministic core simulation
    /// without depending on <c>UnityEngine.Vector2</c> or <c>UnityEngine.Vector3</c>.
    /// </summary>
    public readonly struct SimVector2 : IEquatable<SimVector2>
    {
        public readonly float X;
        public readonly float Z;

        public SimVector2(float x, float z)
        {
            X = x;
            Z = z;
        }

        public float SqrMagnitude => (X * X) + (Z * Z);

        public float SqrDistanceTo(SimVector2 other)
        {
            float dx = X - other.X;
            float dz = Z - other.Z;
            return (dx * dx) + (dz * dz);
        }

        public static SimVector2 operator +(SimVector2 left, SimVector2 right)
        {
            return new SimVector2(left.X + right.X, left.Z + right.Z);
        }

        public static SimVector2 operator -(SimVector2 left, SimVector2 right)
        {
            return new SimVector2(left.X - right.X, left.Z - right.Z);
        }

        public static SimVector2 operator *(SimVector2 value, float scalar)
        {
            return new SimVector2(value.X * scalar, value.Z * scalar);
        }

        public static SimVector2 operator *(float scalar, SimVector2 value)
        {
            return new SimVector2(value.X * scalar, value.Z * scalar);
        }

        public static bool operator ==(SimVector2 left, SimVector2 right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(SimVector2 left, SimVector2 right)
        {
            return !left.Equals(right);
        }

        public bool Equals(SimVector2 other)
        {
            return X.Equals(other.X) && Z.Equals(other.Z);
        }

        public override bool Equals(object obj)
        {
            return obj is SimVector2 other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(X, Z);
        }

        public override string ToString()
        {
            return "("
                + X.ToString("F2", CultureInfo.InvariantCulture)
                + ", "
                + Z.ToString("F2", CultureInfo.InvariantCulture)
                + ")";
        }
    }
}
