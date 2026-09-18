using Belzont.Utils;
using Colossal.Entities;
using Game.UI;
using Game.Vehicles;
using HarmonyLib;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// FNMAP-obs-0x15: Harmony postfix on <see cref="NameSystem.SetCustomName"/> →
    /// entity <see cref="WEBuiltinUpdateGroups.EntityDisplayName"/> (Controller remap).
    /// Locale/translated names unfreeze via global <see cref="WEBuiltinUpdateGroups.GameLocale"/> (FNMAP-obs-0x02).
    /// After patch takes <c>bool __runOriginal</c> and <see cref="Priority.Last"/> so it runs after other mods.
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
            if (entity == Entity.Null)
                return;

            var subject = entity;
            var em = __instance.EntityManager;
            if (em.TryGetComponent(entity, out Controller controller) && controller.m_Controller != Entity.Null)
                subject = controller.m_Controller;

            WEUpdateGroupSystem.Instance?.EnqueueExact(subject, (uint)WEBuiltinUpdateGroups.EntityDisplayName);
        }
    }
}
