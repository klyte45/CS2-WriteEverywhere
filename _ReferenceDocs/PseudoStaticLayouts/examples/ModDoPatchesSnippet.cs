// Example only — adapt to your Mod class (Harmony instance, logging, BindingFlags).
// Pattern matches VanillaThemeOverrides / PTVehiclesModule / _BaseModule DoPatches().

using BridgeWE;
using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace YourModule
{
    public partial class Mod /* : IMod */
    {
        // private Harmony Harmony;
        // private ILog log;
        private static readonly BindingFlags allFlags =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static
            | BindingFlags.DeclaredOnly | BindingFlags.GetField | BindingFlags.GetProperty;

        private bool DoPatches()
        {
            var weAsset = AssetDatabase.global.GetAsset(
                SearchFilter<ExecutableAsset>.ByCondition(asset =>
                    asset.isLoaded && asset.name.Equals("BelzontWE")));
            if (weAsset?.assembly is null)
            {
                // log.Warn($"The module {GetType().Assembly.GetName().Name} requires Write Everywhere mod to work!");
                return false;
            }

            var exportedTypes = weAsset.assembly.ExportedTypes;
            foreach (var (type, sourceClassName) in new List<(Type, string)>
            {
                // …existing bridges (Font / Image / Templates / …)…
                (typeof(WEUpdateGroupBridge), "UpdateGroupBridge"),
            })
            {
                var targetType = exportedTypes.FirstOrDefault(x => x.Name == sourceClassName);
                if (targetType is null)
                {
                    // log.Warn($"WE type not found: {sourceClassName} (PSL requires a newer Write Everywhere).");
                    continue;
                }

                foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Static))
                {
                    var srcMethod = targetType.GetMethod(
                        method.Name,
                        allFlags,
                        null,
                        method.GetParameters().Select(x => x.ParameterType).ToArray(),
                        null);
                    if (srcMethod != null)
                        Harmony.ReversePatch(srcMethod, method);
                    else
                    {
                        // log.Warn($"Method not found while patching WE: {targetType.FullName}.{method.Name}");
                    }
                }
            }

            return true;
        }

        private void RegisterPseudoStaticLayoutGroups()
        {
            // After DoPatches() succeeded and WEUpdateGroupBridge methods are live:
            const ushort ns = 0xA1B2; // your stable namespace
            if (!WEUpdateGroupBridge.RegisterUpdateGroupNamespace(typeof(Mod).Assembly, ns))
                return;

            uint fuelPrice = ((uint)ns << 16) | 0x000201u;
            WEUpdateGroupBridge.RegisterUpdateGroup(
                typeof(Mod).Assembly,
                fuelPrice,
                "0x" + fuelPrice.ToString("X8"));

            // On mutation:
            // WEUpdateGroupBridge.RefreshGroup(fuelPrice);
            // WEUpdateGroupBridge.RefreshGroup(buildingEntity, myEntityScopedId);
        }
    }
}
