using System;
using System.Collections.Generic;
using System.Reflection;
using Unity.Entities;

namespace BridgeWE
{
    /// <summary>
    /// Soft-dependency stub for Write Everywhere Pseudo-Static Layouts (PSL).
    /// Copy into your module's WEBridge/ folder. Do <b>not</b> reference BelzontWE.dll.
    /// At runtime, Harmony ReversePatch these methods onto BelzontWE.Bridge.UpdateGroupBridge
    /// (exported type name: <c>UpdateGroupBridge</c>) — see ModDoPatchesSnippet.cs.
    /// </summary>
    public static class WEUpdateGroupBridge
    {
        /// <summary>Claim a namespace ushort for this assembly (max 4 namespaces per assembly).</summary>
        public static bool RegisterUpdateGroupNamespace(Assembly mainAssembly, ushort ns)
            => throw new NotImplementedException("Stub only!");

        /// <summary>
        /// Register a group id under a namespace this assembly owns.
        /// <paramref name="localeEntryKey"/> is the picker label key (often <c>0xXXXXXXXX</c>).
        /// </summary>
        public static bool RegisterUpdateGroup(Assembly mainAssembly, uint updateGroupId, string localeEntryKey)
            => throw new NotImplementedException("Stub only!");

        /// <summary>City-wide unfreeze — every Frozen layout listing any of these ids.</summary>
        public static void RefreshGroup(params uint[] updateGroupIds)
            => throw new NotImplementedException("Stub only!");

        /// <summary>City-wide family-mask unfreeze (typically mask <c>0xFFFFFF00</c>).</summary>
        public static void RefreshGroupByMask(uint b, uint f)
            => throw new NotImplementedException("Stub only!");

        /// <summary>
        /// Subject unfreeze — layouts whose TargetEntity equals <paramref name="subject"/>.
        /// </summary>
        public static void RefreshGroup(Entity subject, params uint[] updateGroupIds)
            => throw new NotImplementedException("Stub only!");

        /// <summary>Subject family-mask unfreeze.</summary>
        public static void RefreshGroupByMask(Entity subject, uint b, uint f)
            => throw new NotImplementedException("Stub only!");

        /// <summary>Snapshot of all registered group id → locale key (WE + modules).</summary>
        public static Dictionary<uint, string> GetRegisteredUpdateGroups()
            => throw new NotImplementedException("Stub only!");

        /// <summary>
        /// Soft-dep formula host class. <paramref name="category"/> = full i18n key for Formulae picker.
        /// Call before <see cref="RegisterFormulaRequiredUpdateGroups"/>.
        /// </summary>
        public static bool RegisterFormulaUtilityClass(Type utilityClass, string category)
            => throw new NotImplementedException("Stub only!");

        /// <summary>Remove a previously registered utility class and its method group entries.</summary>
        public static bool UnregisterFormulaUtilityClass(Type utilityClass)
            => throw new NotImplementedException("Stub only!");

        /// <summary>
        /// Soft-dep RequiredUpdateGroups for a formula method.
        /// Declaring type must already be registered via <see cref="RegisterFormulaUtilityClass"/>.
        /// </summary>
        public static bool RegisterFormulaRequiredUpdateGroups(MethodInfo method, uint[] groups)
            => throw new NotImplementedException("Stub only!");

        /// <summary>
        /// Subscribe to promoted unfreeze conditions (after WE's defer ticks). Exact id: <c>b=id, f=0xFFFFFFFF</c>.
        /// </summary>
        public static bool SubscribeUpdateGroupRefresh(Assembly owner, uint b, uint f, Action<uint, uint, Entity> callback)
            => throw new NotImplementedException("Stub only!");

        /// <summary>Removes every refresh subscription registered for <paramref name="owner"/>.</summary>
        public static void UnsubscribeUpdateGroupRefresh(Assembly owner)
            => throw new NotImplementedException("Stub only!");
    }
}
