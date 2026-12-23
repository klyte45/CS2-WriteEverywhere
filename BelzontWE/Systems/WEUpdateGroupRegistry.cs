using Belzont.Utils;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace BelzontWE
{
    /// <summary>
    /// Managed registry for PSL update-group namespaces and picker labels (bridge-facing).
    /// </summary>
    public static class WEUpdateGroupRegistry
    {
        public const ushort NamespaceWe = 0x0000;
        public const ushort NamespaceAddressesCs2 = 0xF450;
        public const ushort NamespaceExtendedTransportManager = 0xF451;
        public const ushort NamespaceForbiddenStart = 0xF452;
        public const ushort NamespaceForbiddenEnd = 0xF45F;
        public const ushort NamespacePtVehiclesModule = 0xF460;
        public const ushort NamespaceVanillaThemeOverride = 0xF461;
        public const ushort NamespaceAddressesRoadMarkerBrPack = 0xF462;
        public const ushort NamespaceTransportFormulaModule = 0xF463;
        public const ushort NamespaceWeModulesForbiddenStart = 0xF464;
        public const ushort NamespaceWeModulesForbiddenEnd = 0xF46F;
        public const int MaxNamespacesPerAssembly = 4;

        private static readonly object Sync = new();
        private static readonly Dictionary<ushort, Assembly> NamespaceOwners = new();
        private static readonly Dictionary<uint, (Assembly Source, string LocaleKey)> RegisteredGroups = new();
        private static bool seeded;

        public static void EnsureSeeded()
        {
            lock (Sync)
            {
                if (seeded) return;
                for (ushort ns = NamespaceForbiddenStart; ns <= NamespaceForbiddenEnd; ns++)
                    NamespaceOwners[ns] = null;
                for (ushort ns = NamespaceWeModulesForbiddenStart; ns <= NamespaceWeModulesForbiddenEnd; ns++)
                    NamespaceOwners[ns] = null;
                seeded = true;
            }
        }

        public static bool RegisterNamespace(Assembly mainAssembly, ushort ns)
        {
            if (mainAssembly == null) return false;
            EnsureSeeded();
            lock (Sync)
            {
                if (NamespaceOwners.TryGetValue(ns, out var existing))
                {
                    if (existing is null) return false;
                    if (ReferenceEquals(existing, mainAssembly)) return true;
                    return false;
                }

                if (!PassesRestrictedNamespaceCheck(ns, mainAssembly)) return false;
                if (CountOwnedNamespaces(mainAssembly) >= MaxNamespacesPerAssembly) return false;

                NamespaceOwners[ns] = mainAssembly;
                return true;
            }
        }

        public static bool RegisterGroup(Assembly mainAssembly, uint updateGroupId, string localeEntryKey)
        {
            if (mainAssembly == null) return false;
            EnsureSeeded();
            var ns = (ushort)(updateGroupId >> 16);
            lock (Sync)
            {
                if (!NamespaceOwners.TryGetValue(ns, out var owner) || owner is null || !ReferenceEquals(owner, mainAssembly))
                    return false;

                if (RegisteredGroups.TryGetValue(updateGroupId, out var prior))
                {
                    LogUtils.DoWarnLog(
                        "PSL: update group 0x{0:X8} already registered by {1} (locale {2}); ignoring register from {3} (locale {4})",
                        updateGroupId,
                        prior.Source?.GetName().Name ?? "?",
                        prior.LocaleKey ?? "",
                        mainAssembly.GetName().Name,
                        localeEntryKey ?? "");
                    return false;
                }

                RegisteredGroups[updateGroupId] = (mainAssembly, localeEntryKey ?? "");
                return true;
            }
        }

        public static bool TryGetLocaleKey(uint updateGroupId, out string localeEntryKey)
        {
            EnsureSeeded();
            lock (Sync)
            {
                if (RegisteredGroups.TryGetValue(updateGroupId, out var entry))
                {
                    localeEntryKey = entry.LocaleKey;
                    return true;
                }
            }
            localeEntryKey = null;
            return false;
        }

        public static IReadOnlyDictionary<uint, string> SnapshotRegisteredLocales()
        {
            EnsureSeeded();
            lock (Sync)
            {
                var copy = new Dictionary<uint, string>(RegisteredGroups.Count);
                foreach (var kv in RegisteredGroups)
                    copy[kv.Key] = kv.Value.LocaleKey;
                return copy;
            }
        }

        /// <summary>Test-only reset of static registry state.</summary>
        internal static void ResetForTests()
        {
            lock (Sync)
            {
                NamespaceOwners.Clear();
                RegisteredGroups.Clear();
                seeded = false;
            }
        }

        private static int CountOwnedNamespaces(Assembly mainAssembly)
        {
            int count = 0;
            foreach (var kv in NamespaceOwners)
            {
                if (kv.Value != null && ReferenceEquals(kv.Value, mainAssembly))
                    count++;
            }
            return count;
        }

        private static bool PassesRestrictedNamespaceCheck(ushort ns, Assembly mainAssembly)
        {
            var shortName = mainAssembly.GetName().Name;
            return ns switch
            {
                NamespaceWe => ReferenceEquals(mainAssembly, typeof(WEUpdateGroupRegistry).Assembly),
                NamespaceAddressesCs2 => string.Equals(shortName, "AddressesCS2", StringComparison.Ordinal),
                NamespaceExtendedTransportManager => string.Equals(shortName, "ExtendedTransportManager", StringComparison.Ordinal),
                NamespacePtVehiclesModule => string.Equals(shortName, "K45WE_PTVehicleModule", StringComparison.Ordinal),
                NamespaceVanillaThemeOverride => string.Equals(shortName, "K45WE_VanillaThemeOverride", StringComparison.Ordinal),
                NamespaceAddressesRoadMarkerBrPack => string.Equals(shortName, "AddressesRoadMarkerBrPack", StringComparison.Ordinal),
                NamespaceTransportFormulaModule => string.Equals(shortName, "WE_TFM", StringComparison.Ordinal),
                _ => true
            };
        }
    }
}
