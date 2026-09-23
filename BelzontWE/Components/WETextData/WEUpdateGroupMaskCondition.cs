using System;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// Pending unfreeze condition: match buffer id <c>g</c> when <c>(g &amp; Flags) == Base</c>.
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

        /// <summary>
        /// WE system feature band <c>0x00</c>–<c>0x0F</c> under ns <c>0x0000</c> — ids <c>0x00000XXX</c>.
        /// Observer-owned (NeverUpdating / Calendar / Locale / City / Module / Simulation / Effects + reserved); modules must not Refresh.
        /// </summary>
        public const uint WeSystemProtectedIdMask = 0xFFFFF000u;

        /// <summary>True for ids in <c>0x00000000</c>..<c>0x00000FFF</c> (WE features <c>0x00</c>–<c>0x0F</c>).</summary>
        public static bool IsWeSystemProtectedGroup(uint groupId)
            => (groupId & WeSystemProtectedIdMask) == 0u;

        /// <summary>
        /// True when this mask must not be used for unfreeze: zero <paramref name="flags"/>,
        /// matches <c>NeverUpdating</c> (<c>0</c>), or would match any WE system-protected id (<c>0x00000XXX</c>).
        /// </summary>
        public static bool IsUnsafeMask(uint @base, uint flags)
            => flags == 0u
               || MatchesNeverUpdating(@base, flags)
               || MaskAffectsWeSystemProtectedGroups(@base, flags);

        /// <summary>True when <c>(0 &amp; flags) == base</c> — i.e. the mask would unfreeze NeverUpdating.</summary>
        public static bool MatchesNeverUpdating(uint @base, uint flags)
            => (0u & flags) == @base;

        /// <summary>
        /// True when some id in the WE system band could match <c>(g &amp; flags) == base</c>.
        /// With a consistent mask (<c>(base &amp; flags) == base</c>), that is equivalent to <paramref name="base"/> itself lying in <c>0x00000XXX</c>
        /// (every match preserves base’s 1-bits, and <c>g == base</c> is always a match).
        /// </summary>
        public static bool MaskAffectsWeSystemProtectedGroups(uint @base, uint flags)
            => (flags != 0u) && ((@base & flags) == @base) && IsWeSystemProtectedGroup(@base);

        public bool Equals(WEUpdateGroupMaskCondition other)
            => Base == other.Base && Flags == other.Flags && Subject.Equals(other.Subject);

        public override bool Equals(object obj) => obj is WEUpdateGroupMaskCondition other && Equals(other);

        public override int GetHashCode()
            => unchecked((int)(Base * 397u) ^ (int)Flags ^ Subject.GetHashCode());
    }
}
