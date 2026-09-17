using System;
using System.Collections.Generic;
using System.Reflection;
using Unity.Entities;

namespace BelzontWE.Bridge
{
    [Obsolete("Don't reference methods on this class directly. Always use reverse patch to access them, and don't use this mod DLL as hard dependency of your own mod.", true)]
    public static class UpdateGroupBridge
    {
        public static bool RegisterUpdateGroupNamespace(Assembly mainAssembly, ushort ns)
            => WEUpdateGroupRegistry.RegisterNamespace(mainAssembly, ns);

        public static bool RegisterUpdateGroup(Assembly mainAssembly, uint updateGroupId, string localeEntryKey)
            => WEUpdateGroupRegistry.RegisterGroup(mainAssembly, updateGroupId, localeEntryKey);

        public static void RefreshGroup(params uint[] updateGroupIds)
            => ResolveSystem()?.EnqueueExact(updateGroupIds);

        public static void RefreshGroupByMask(uint b, uint f)
            => ResolveSystem()?.EnqueueMask(b, f);

        public static void RefreshGroup(Entity subject, params uint[] updateGroupIds)
            => ResolveSystem()?.EnqueueExact(subject, updateGroupIds);

        public static void RefreshGroupByMask(Entity subject, uint b, uint f)
            => ResolveSystem()?.EnqueueMask(subject, b, f);

        public static Dictionary<uint, string> GetRegisteredUpdateGroups()
        {
            var snap = WEUpdateGroupRegistry.SnapshotRegisteredLocales();
            return snap is Dictionary<uint, string> dict ? dict : new Dictionary<uint, string>(snap);
        }

        private static WEUpdateGroupSystem ResolveSystem()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null) return null;
            return world.GetOrCreateSystemManaged<WEUpdateGroupSystem>();
        }
    }
}
