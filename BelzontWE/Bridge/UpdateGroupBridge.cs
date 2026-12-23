using Belzont.Utils;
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
        {
            var filtered = FilterModuleExactIds(updateGroupIds);
            if (filtered == null) return;
            ResolveSystem()?.EnqueueExact(filtered);
        }

        public static void RefreshGroupByMask(uint b, uint f)
        {
            if (!TryAcceptModuleMask(b, f)) return;
            ResolveSystem()?.EnqueueMask(b, f);
        }

        public static void RefreshGroup(Entity subject, params uint[] updateGroupIds)
        {
            var filtered = FilterModuleExactIds(updateGroupIds);
            if (filtered == null) return;
            ResolveSystem()?.EnqueueExact(subject, filtered);
        }

        public static void RefreshGroupByMask(Entity subject, uint b, uint f)
        {
            if (!TryAcceptModuleMask(b, f)) return;
            ResolveSystem()?.EnqueueMask(subject, b, f);
        }

        public static Dictionary<uint, string> GetRegisteredUpdateGroups()
        {
            var snap = WEUpdateGroupRegistry.SnapshotRegisteredLocales();
            return snap is Dictionary<uint, string> dict ? dict : new Dictionary<uint, string>(snap);
        }

        /// <summary>
        /// Subscribe to WE/module update-group unfreeze promotions (after <see cref="WEUpdateGroupSystem.DeferFrames"/>).
        /// Exact id: <c>b=id, f=0xFFFFFFFF</c>. Callback receives the promoted condition (<paramref name="b"/>/<paramref name="f"/> filter on subscribe; fired values are the promoted mask and subject).
        /// </summary>
        public static bool SubscribeUpdateGroupRefresh(Assembly owner, uint b, uint f, Action<uint, uint, Entity> callback)
            => WEUpdateGroupSubscriptions.Subscribe(owner, b, f, callback);

        /// <summary>Removes every refresh subscription registered for <paramref name="owner"/>.</summary>
        public static void UnsubscribeUpdateGroupRefresh(Assembly owner)
            => WEUpdateGroupSubscriptions.Unsubscribe(owner);

        /// <summary>
        /// Soft-dep equivalent of <see cref="WEBuiltinFunctionAttribute"/> on a formula utility class.
        /// <paramref name="category"/> must be a full i18n key (same shape as <see cref="WEFormulaCategoryI18n"/>).
        /// Call this before <see cref="RegisterFormulaRequiredUpdateGroups"/>.
        /// </summary>
        public static bool RegisterFormulaUtilityClass(Type utilityClass, string category)
            => WEUpdateGroupFormulaBridgeRegistry.RegisterUtilityClass(utilityClass, category);

        /// <summary>
        /// Removes a previously registered utility class and its formula method group entries.
        /// </summary>
        public static bool UnregisterFormulaUtilityClass(Type utilityClass)
            => WEUpdateGroupFormulaBridgeRegistry.UnregisterUtilityClass(utilityClass);

        /// <summary>
        /// Soft-dep equivalent of <see cref="WEFormulaAttribute.RequiredUpdateGroups"/>.
        /// <paramref name="method"/> must be a registerable formula method and its declaring type must already be registered via <see cref="RegisterFormulaUtilityClass"/>.
        /// Re-registering the same method replaces prior groups.
        /// </summary>
        public static bool RegisterFormulaRequiredUpdateGroups(MethodInfo method, uint[] groups)
            => WEUpdateGroupFormulaBridgeRegistry.RegisterFormulaRequiredUpdateGroups(method, groups);

        /// <summary>
        /// Drops WE system-band ids (<c>0x00000XXX</c>, features <c>0x00</c>–<c>0x0F</c>). Returns null if nothing left to enqueue.
        /// </summary>
        private static uint[] FilterModuleExactIds(uint[] updateGroupIds)
        {
            if (updateGroupIds == null || updateGroupIds.Length == 0) return null;

            var kept = new List<uint>(updateGroupIds.Length);
            for (int i = 0; i < updateGroupIds.Length; i++)
            {
                var id = updateGroupIds[i];
                if (WEUpdateGroupMaskCondition.IsWeSystemProtectedGroup(id))
                {
                    LogUtils.DoWarnLog(
                        "PSL: RefreshGroup ignored system-protected id 0x{0:X8} (WE features 0x00–0x0F are observer-owned; modules must not Refresh them)",
                        id);
                    continue;
                }
                kept.Add(id);
            }
            return kept.Count == 0 ? null : kept.ToArray();
        }

        private static bool TryAcceptModuleMask(uint b, uint f)
        {
            if (!WEUpdateGroupMaskCondition.IsUnsafeMask(b, f)) return true;
            LogUtils.DoWarnLog(
                "PSL: RefreshGroupByMask rejected (b=0x{0:X8}, f=0x{1:X8}) — zero flag, NeverUpdating, and/or WE system band 0x00000XXX (features 0x00–0x0F)",
                b, f);
            return false;
        }

        private static WEUpdateGroupSystem ResolveSystem()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null) return null;
            return world.GetOrCreateSystemManaged<WEUpdateGroupSystem>();
        }
    }
}
