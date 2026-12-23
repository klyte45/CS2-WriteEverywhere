using Belzont.Utils;
using System;
using System.Collections.Generic;
using System.Reflection;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// Managed subscribers notified when deferred update-group conditions are promoted to unfreeze.
    /// </summary>
    public static class WEUpdateGroupSubscriptions
    {
        private sealed class Entry
        {
            public Assembly Owner;
            public uint Base;
            public uint Flags;
            public Action<uint, uint, Entity> Callback;
        }

        private static readonly object Sync = new();
        private static readonly List<Entry> Entries = new();

        public static bool Subscribe(Assembly owner, uint b, uint f, Action<uint, uint, Entity> callback)
        {
            if (owner == null || callback == null || f == 0u) return false;
            if (WEUpdateGroupMaskCondition.IsUnsafeMask(b, f))
            {
                LogUtils.DoWarnLog(
                    "PSL: SubscribeUpdateGroupRefresh rejected (b=0x{0:X8}, f=0x{1:X8}) — unsafe mask",
                    b, f);
                return false;
            }

            lock (Sync)
            {
                Entries.Add(new Entry { Owner = owner, Base = b, Flags = f, Callback = callback });
            }
            return true;
        }

        public static void Unsubscribe(Assembly owner)
        {
            if (owner == null) return;
            lock (Sync)
            {
                for (int i = Entries.Count - 1; i >= 0; i--)
                {
                    if (ReferenceEquals(Entries[i].Owner, owner))
                        Entries.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Invokes matching subscribers once per unique promoted condition per subscriber (de-duplicated on b,f,subject).
        /// </summary>
        internal static void NotifyPromoted(IReadOnlyList<WEUpdateGroupMaskCondition> promoted)
        {
            if (promoted == null || promoted.Count == 0) return;

            Entry[] snapshot;
            lock (Sync)
            {
                if (Entries.Count == 0) return;
                snapshot = Entries.ToArray();
            }

            var seen = new HashSet<(int subIndex, WEUpdateGroupMaskCondition cond)>();

            for (int p = 0; p < promoted.Count; p++)
            {
                var cond = promoted[p];
                for (int s = 0; s < snapshot.Length; s++)
                {
                    var entry = snapshot[s];
                    if (!MasksOverlap(entry.Base, entry.Flags, cond.Base, cond.Flags))
                        continue;

                    var key = (s, cond);
                    if (!seen.Add(key))
                        continue;

                    try
                    {
                        entry.Callback(cond.Base, cond.Flags, cond.Subject);
                    }
                    catch (Exception ex)
                    {
                        LogUtils.DoWarnLog(
                            "PSL: UpdateGroupRefresh subscriber {0} threw: {1}",
                            entry.Owner?.GetName().Name ?? "?",
                            ex.Message);
                    }
                }
            }
        }

        internal static void ResetForTests()
        {
            lock (Sync)
                Entries.Clear();
        }

        /// <summary>True when some group id could satisfy both mask predicates.</summary>
        internal static bool MasksOverlap(uint b1, uint f1, uint b2, uint f2)
        {
            if (f1 == 0u || f2 == 0u) return false;
            if (f1 == 0xffffffffu)
                return (b1 & f2) == b2;
            if (f2 == 0xffffffffu)
                return (b2 & f1) == b1;
            if ((b1 & f2) == b2) return true;
            if ((b2 & f1) == b1) return true;
            return false;
        }
    }
}