using Belzont.Utils;
using System;
using Unity.Mathematics;

namespace BelzontWE
{
    /// <summary>Four unsigned 16-bit lanes (left, right, top, bottom for nine-slice borders).</summary>
    [Serializable]
    public struct ushort4 : IEquatable<ushort4>
    {
        public ushort x;
        public ushort y;
        public ushort z;
        public ushort w;

        public ushort4(ushort x, ushort y, ushort z, ushort w)
        {
            this.x = x;
            this.y = y;
            this.z = z;
            this.w = w;
        }

        public readonly bool Equals(ushort4 other) => x == other.x && y == other.y && z == other.z && w == other.w;
        public override readonly bool Equals(object obj) => obj is ushort4 other && Equals(other);
        public override readonly int GetHashCode()
        {
            unchecked
            {
                var hash = 17;
                hash = hash * 31 + x;
                hash = hash * 31 + y;
                hash = hash * 31 + z;
                hash = hash * 31 + w;
                return hash;
            }
        }
        public static bool operator ==(ushort4 a, ushort4 b) => a.Equals(b);
        public static bool operator !=(ushort4 a, ushort4 b) => !a.Equals(b);
        public override readonly string ToString() => $"ushort4({x}, {y}, {z}, {w})";

        public static implicit operator ushort4(Vector4Xml v) => new(
            ClampLane(v?.x),
            ClampLane(v?.y),
            ClampLane(v?.z),
            ClampLane(v?.w));

        public static explicit operator Vector4Xml(ushort4 v) => new() { x = v.x, y = v.y, z = v.z, w = v.w };

        private static ushort ClampLane(float? value)
            => (ushort)math.clamp((int)(value ?? 0), 0, ushort.MaxValue);
    }
}
