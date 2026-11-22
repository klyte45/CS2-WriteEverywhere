using Belzont.Utils;
using BelzontWE.Sprites;
using Colossal.IO.AssetDatabase.VirtualTexturing;
using Game.Rendering;
using HarmonyLib;
using Unity.Entities;
using VtFilterMode = UnityEngine.Rendering.VirtualTexturing.FilterMode;

namespace BelzontWE
{
    /// <summary>
    /// When Texture Quality (or ReloadVT) rebuilds the game VT database, soft-clear WE
    /// atlas registrations and re-queue uploads so <c>RequestRegion</c> does not hit stale indices.
    /// </summary>
    public class WEVTResetPatches : Redirector, IRedirectableWorldless
    {
        public void Awake()
        {
            AddRedirect(
                typeof(ManagedBatchSystem).GetMethod(nameof(ManagedBatchSystem.ResetVT), RedirectorUtils.allFlags),
                GetType().GetMethod(nameof(BeforeResetVT), RedirectorUtils.allFlags),
                GetType().GetMethod(nameof(AfterResetVT), RedirectorUtils.allFlags),
                null,
                Priority.Normal,
                Priority.Last);
            AddRedirect(
                typeof(ManagedBatchSystem).GetMethod(nameof(ManagedBatchSystem.ReloadVT), RedirectorUtils.allFlags),
                null,
                GetType().GetMethod(nameof(AfterReloadVT), RedirectorUtils.allFlags),
                null,
                Priority.Normal,
                Priority.Last);
        }

        /// <summary>
        /// Capture whether vanilla will actually call <c>TextureStreamingSystem.Initialize</c>
        /// (only when mip bias / filter mode change).
        /// </summary>
        private static void BeforeResetVT(int desiredMipBias, VtFilterMode filterMode, out bool __state)
        {
            __state = false;
            var tss = World.DefaultGameObjectInjectionWorld?.GetExistingSystemManaged<TextureStreamingSystem>();
            if (tss == null) return;
            __state = tss.ShouldResetVT(desiredMipBias, filterMode);
        }

        private static void AfterResetVT(int desiredMipBias, VtFilterMode filterMode, bool __state, bool __runOriginal)
        {
            if (!__state) return;
            WEAtlasesLibrary.Instance?.NotifyGameVTReset();
        }

        private static void AfterReloadVT(bool __runOriginal)
        {
            WEAtlasesLibrary.Instance?.NotifyGameVTReset();
        }
    }
}
