using Belzont.Utils;
using Game.UI;
using HarmonyLib;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// FNMAP-obs-0x15: Harmony postfix on <see cref="NameSystem.SetCustomName"/> →
    /// global <see cref="WEBuiltinUpdateGroups.EntityDisplayName"/>.
    /// Locale/translated names unfreeze via global <see cref="WEBuiltinUpdateGroups.GameLocale"/> (FNMAP-obs-0x02).
    /// After patch takes <c>bool __runOriginal</c> and <see cref="Priority.Last"/> so it runs after other mods.
    /// <para>
    /// Global (not entity-scoped): street plates and similar layouts call <c>GetEntityName</c> on a
    /// resolved aggregate/destination while <see cref="WETextDataMain.TargetEntity"/> is the prop —
    /// entity Refresh on the named entity would never match those layouts.
    /// </para>
    /// </summary>
    public class WEEntityDisplayNameRefreshPatches : Redirector, IRedirectableWorldless
    {
        public void Awake()
        {
            AddRedirect(
                typeof(NameSystem).GetMethod(nameof(NameSystem.SetCustomName), RedirectorUtils.allFlags),
                null,
                GetType().GetMethod(nameof(AfterSetCustomName), RedirectorUtils.allFlags),
                null,
                Priority.Normal,
                Priority.Last);
        }

        private static void AfterSetCustomName(NameSystem __instance, Entity entity, string name, bool __runOriginal)
        {
            // Skip when a higher-priority prefix aborted the original (name unchanged).
            // Still run for empty/whitespace clears — SetCustomName removes CustomName + m_Names.
            if (!__runOriginal || entity == Entity.Null)
                return;

            // Global EntityDisplayName: TargetEntity (layout owner) is often not the named entity
            // (e.g. street plate prop → edge → aggregate → GetEntityName).
            WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.EntityDisplayName);
        }
    }
}
