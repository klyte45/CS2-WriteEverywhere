using System;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// Pending thaw condition: match buffer id <c>g</c> when <c>(g &amp; Flags) == Base</c>.
    /// Exact RefreshGroup ids are stored as <c>(id, 0xffffffff)</c>.
    /// <see cref="Subject"/> = <see cref="Entity.Null"/> means global (ignore domain filter).
    /// </summary>
    public struct WEUpdateGroupMaskCondition : IEquatable<WEUpdateGroupMaskCondition>
    {
        public uint Base;
        public uint Flags;
        public Entity Subject;

        public static WEUpdateGroupMaskCondition Exact(uint id) => Exact(Entity.Null, id);

        public static WEUpdateGroupMaskCondition Exact(Entity subject, uint id)
            => new() { Base = id, Flags = 0xffffffffu, Subject = subject };

        public bool Matches(uint groupId) => (groupId & Flags) == Base;

        public bool Equals(WEUpdateGroupMaskCondition other)
            => Base == other.Base && Flags == other.Flags && Subject.Equals(other.Subject);

        public override bool Equals(object obj) => obj is WEUpdateGroupMaskCondition other && Equals(other);

        public override int GetHashCode()
            => unchecked((int)(Base * 397u) ^ (int)Flags ^ Subject.GetHashCode());
    }
}
