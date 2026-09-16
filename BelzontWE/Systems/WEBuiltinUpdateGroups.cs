using BelzontWE.Utils;
using System;
using System.Reflection;

namespace BelzontWE
{
    /// <summary>
    /// Locked WE-owned update-group ids under namespace <c>0x0000</c>.
    /// Numeric value is the group id. Mods must claim their own namespaces.
    /// </summary>
    public enum WEBuiltinUpdateGroups : uint
    {
        /// <summary>Never-updating membership (valid id; empty buffer remains “off”).</summary>
        NeverUpdating = 0x00000000u,

        /// <summary>Planetary night-light effect on/off (see <see cref="WENightLightSampling"/>).</summary>
        DayNightEffect = 0x00000001u,
    }

    public static class WEBuiltinUpdateGroupsUtil
    {
        /// <summary>Locale entry key is the id’s <c>0xXXXXXXXX</c> form.</summary>
        public static string ToLocaleKey(WEBuiltinUpdateGroups group)
            => WEUpdateGroupIdFormatting.ToXmlHex((uint)group);

        public static string ToLocaleKey(uint groupId)
            => WEUpdateGroupIdFormatting.ToXmlHex(groupId);

        /// <summary>
        /// Registers every enum member. Caller must already own ns <see cref="WEUpdateGroupRegistry.NamespaceWe"/>.
        /// <see cref="WEBuiltinUpdateGroups.DayNightEffect"/> is refreshed by <see cref="WEDayNightEffectObserverSystem"/>; other ids rely on callers invoking <c>RefreshGroup</c>.
        /// </summary>
        public static void RegisterBuiltins(Assembly weAssembly)
        {
            if (weAssembly == null) return;
            foreach (WEBuiltinUpdateGroups group in Enum.GetValues(typeof(WEBuiltinUpdateGroups)))
            {
                var id = (uint)group;
                WEUpdateGroupRegistry.RegisterGroup(weAssembly, id, ToLocaleKey(id));
            }
        }
    }
}
