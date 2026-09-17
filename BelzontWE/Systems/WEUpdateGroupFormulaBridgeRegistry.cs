using System;
using System.Collections.Generic;
using System.Reflection;

namespace BelzontWE
{
    /// <summary>
    /// Soft-dep equivalent of <see cref="WEBuiltinFunctionAttribute"/> + <see cref="WEFormulaAttribute.RequiredUpdateGroups"/>.
    /// Class registration is required before method group registration.
    /// </summary>
    public static class WEUpdateGroupFormulaBridgeRegistry
    {
        private static readonly object Sync = new();
        private static readonly Dictionary<Type, string> UtilityClasses = new();
        private static readonly Dictionary<RuntimeMethodHandle, uint[]> MethodGroups = new();

        /// <summary>
        /// Registers (or replaces) a formula utility/host class and its Formulae picker category i18n key.
        /// </summary>
        public static bool RegisterUtilityClass(Type utilityClass, string category)
        {
            if (utilityClass == null) return false;
            lock (Sync)
            {
                UtilityClasses[utilityClass] = category ?? string.Empty;
                return true;
            }
        }

        /// <summary>
        /// Removes a utility class. Also drops method group entries whose declaring type is that class.
        /// </summary>
        public static bool UnregisterUtilityClass(Type utilityClass)
        {
            if (utilityClass == null) return false;
            lock (Sync)
            {
                if (!UtilityClasses.Remove(utilityClass)) return false;
                var stale = new List<RuntimeMethodHandle>();
                foreach (var kv in MethodGroups)
                {
                    var mi = MethodBase.GetMethodFromHandle(kv.Key) as MethodInfo;
                    if (mi?.DeclaringType == utilityClass)
                        stale.Add(kv.Key);
                }
                for (int i = 0; i < stale.Count; i++)
                    MethodGroups.Remove(stale[i]);
                return true;
            }
        }

        public static bool IsUtilityClassRegistered(Type utilityClass)
        {
            if (utilityClass == null) return false;
            lock (Sync)
                return UtilityClasses.ContainsKey(utilityClass);
        }

        public static bool TryGetCategory(Type utilityClass, out string category)
        {
            if (utilityClass == null)
            {
                category = null;
                return false;
            }
            lock (Sync)
            {
                if (UtilityClasses.TryGetValue(utilityClass, out category))
                    return true;
            }
            category = null;
            return false;
        }

        /// <summary>
        /// Registers (or replaces) RequiredUpdateGroups for a formula method.
        /// Requires prior <see cref="RegisterUtilityClass"/> for <see cref="MethodInfo.DeclaringType"/>.
        /// </summary>
        public static bool RegisterFormulaRequiredUpdateGroups(MethodInfo method, uint[] groups)
        {
            if (!WEFormulaeHelper.IsRegisterableFormulaMethod(method)) return false;
            lock (Sync)
            {
                if (!UtilityClasses.ContainsKey(method.DeclaringType)) return false;
                MethodGroups[method.MethodHandle] = groups == null ? Array.Empty<uint>() : (uint[])groups.Clone();
                return true;
            }
        }

        public static bool TryGetRequiredGroups(MethodInfo method, out uint[] groups)
        {
            if (method == null)
            {
                groups = null;
                return false;
            }
            lock (Sync)
            {
                if (MethodGroups.TryGetValue(method.MethodHandle, out var stored))
                {
                    groups = (uint[])stored.Clone();
                    return true;
                }
            }
            groups = null;
            return false;
        }

        /// <summary>Test-only reset of static registry state.</summary>
        internal static void ResetForTests()
        {
            lock (Sync)
            {
                UtilityClasses.Clear();
                MethodGroups.Clear();
            }
        }
    }
}
