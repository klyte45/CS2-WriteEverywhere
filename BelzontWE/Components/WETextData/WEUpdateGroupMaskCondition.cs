using System;

namespace BelzontWE
{
    /// <summary>
    /// Pending thaw condition: match buffer id <c>g</c> when <c>(g &amp; Flags) == Base</c>.
    /// Exact RefreshGroup ids are stored as <c>(id, 0xffffffff)</c>.
    /// </summary>
    public struct WEUpdateGroupMaskCondition : IEquatable<WEUpdateGroupMaskCondition>
    {
        public uint Base;
        public uint Flags;

        public static WEUpdateGroupMaskCondition Exact(uint id) => new() { Base = id, Flags = 0xffffffffu };

        public bool Matches(uint groupId) => (groupId & Flags) == Base;

        public bool Equals(WEUpdateGroupMaskCondition other) => Base == other.Base && Flags == other.Flags;

        public override bool Equals(object obj) => obj is WEUpdateGroupMaskCondition other && Equals(other);

        public override int GetHashCode() => unchecked((int)(Base * 397u) ^ (int)Flags);
    }
}
