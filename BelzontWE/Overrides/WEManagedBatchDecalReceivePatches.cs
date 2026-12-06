using Belzont.Utils;
using Game.Rendering;

namespace BelzontWE
{
    /// <summary>
    /// Game patch: <see cref="ManagedBatchSystem.MaterialKey.receivesDecals"/> only accepts
    /// Terrain|Roads|Buildings (<c>&amp; 7</c>), then strips HDRP decal reception for Vehicles/Creatures/Other.
    /// Force any non-zero <see cref="DecalLayers"/> mask to receive; keep mask <c>0</c> as non-receiving.
    /// Unset (<c>-1</c>) still receives (same as vanilla).
    /// </summary>
    public class WEManagedBatchDecalReceivePatches : Redirector, IRedirectableWorldless
    {
        public void Awake()
        {
            var getter = typeof(ManagedBatchSystem.MaterialKey)
                .GetProperty(nameof(ManagedBatchSystem.MaterialKey.receivesDecals), RedirectorUtils.allFlags)
                ?.GetGetMethod(true);
            AddRedirect(
                getter,
                GetType().GetMethod(nameof(BeforeGetReceivesDecals), RedirectorUtils.allFlags));
        }

        /// <returns><c>false</c> to skip the original getter.</returns>
        private static bool BeforeGetReceivesDecals(ManagedBatchSystem.MaterialKey __instance, ref bool __result)
        {
            // Vanilla: mask == -1 || (mask & 7) != 0  → Vehicles/Creatures/Other rejected
            // Patch: any non-zero mask receives (incl. unset -1); mask 0 does not.
            __result = __instance.decalLayerMask ==-1 ||  (__instance.decalLayerMask & 0xff) != 0;
            return false;
        }
    }
}
