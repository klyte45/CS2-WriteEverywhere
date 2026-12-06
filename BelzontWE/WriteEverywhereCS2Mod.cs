using Belzont.Interfaces;
using Belzont.Utils;
using BelzontWE.Sprites;
using BelzontWE.UI;
using BelzontWE.Utils;
using Colossal;
using Colossal.Core;
using Colossal.IO.AssetDatabase;
using Colossal.IO.AssetDatabase.VirtualTexturing;
using Colossal.PSI.Common;
using Colossal.PSI.PdxSdk;
using Game;
using Game.Buildings;
using Game.Modding;
using Game.Net;
using Game.Rendering;
using Game.Routes;
using Game.SceneFlow;
using Game.Simulation;
using Game.UI.InGame;
using HarmonyLib;
using Unity.Entities;

namespace BelzontWE
{
    public class WriteEverywhereCS2Mod : BasicIMod, IMod
    {
        private static readonly AccessTools.FieldRef<PdxSdkPlatform, bool> s_ongoingPleaseWait =
            AccessTools.FieldRefAccess<PdxSdkPlatform, bool>("m_OnGoingPleaseWait");

        public override string Acronym => "WE";

        public override void DoOnCreateWorld(UpdateSystem updateSystem)
        {
            // ┌──────────────────────────────────────────────────────────────────────────┐
            // │              SYSTEM DEPENDENCY GRAPH — Write Everywhere                  │
            // │  Update this comment when adding, moving, or removing systems.           │
            // ├──────────────────────────────────────────────────────────────────────────┤
            // │                                                                          │
            // │  Phase: UITooltip                                                        │
            // │    WEWorldPickerTooltip → reads WEWorldPickerTool hover state            │
            // │                                                                          │
            // │  Phase: ModificationEnd                                                  │
            // │    WEWorldPickerController → reads WEWorldPickerTool selection           │
            // │                                                                          │
            // │  Phase: UIUpdate                                                         │
            // │    WEUISystem          → toggles WEWorldPickerTool via keyboard          │
            // │    WEMainUISystem      → registers UI panel (no WE deps)                 │
            // │    WELayoutController  → reads WETemplateManager, WEWorldPickerController│
            // │    WETemplateQuerySystem → reads WETemplateManager (on-demand queries)   │
            // │                                                                          │
            // │  Phase: Rendering (ordered)                                              │
            // │    FontServer          → produces font data (no WE deps)                 │
            // │    WEAtlasesLibrary    → produces texture atlases (no WE deps)           │
            // │    WECustomMeshLibrary → produces custom meshes (no WE deps)             │
            // │    WETemplateManager   → produces templates; reads WETemplateQuerySystem │
            // │      ↓ [UpdateAfter]                                                     │
            // │    WETemplateUpdateSystem → reads WETemplateManager; writes WETextData   │
            // │      ↓ [UpdateAfter]                                                     │
            // │    WEPrefabLayoutSystem  → reads WETemplateManager; loads prefab layouts │
            // │                                                                          │
            // │  Phase: PreCulling (ordered)                                             │
            // │    WEDayNightEffectObserverSystem → after LightingSystem writes night     │
            // │      light intensity; samples PlanetarySystem.NightLight (interval 128) │
            // │      ↓ [UpdateAfter LightingSystem]                                    │
            // │    WERouteColorObserverSystem → ColorUpdated → RouteColor global (1)   │
            // │    WEBuildingMainRenterObserverSystem → RentersUpdated → E renter (1) │
            // │    WEMeshColorChannelsObserverSystem → after MeshColorSystem (1)       │
            // │    WEPreCullingSystem → reads WEWorldPickerTool, WEWorldPickerController │
            // │                         produces m_availToDraw for WERendererSystem      │
            // │                                                                          │
            // │  Phase: GameSimulation (ordered)                                         │
            // │    WECalendarObserverSystem → after TimeSystem; minute/date edge (64)   │
            // │    WESimulationFrameObserverSystem → band 32; pause early-out           │
            // │    WECompanyTradeCostObserverSystem → band 1024; pause early-out        │
            // │    WEVehicleTargetObserverSystem → WEPreviousTarget → Target+Dest (1)  │
            // │    WEVehicleAssignedLineObserverSystem → WEPreviousCurrentRoute (1)    │
            // │    WEVehicleConsistObserverSystem → WEPreviousLayoutHash / Ctrl Del    │
            // │                                                                          │
            // │  Phase: Modification1 (ordered)                                          │
            // │    WECityLiveStatsObserverSystem → after CitySystem; pop/money/XP (64)  │
            // │                                                                          │
            // │  Phase: Modification2B (ordered)                                         │
            // │    WERoadAggregationObserverSystem → after AggregateSystem (1)          │
            // │                                                                          │
            // │  Phase: Modification3 (ordered)                                          │
            // │    WEAttachedParentNetObserverSystem → after CompositionSelectSystem   │
            // │                                                                          │
            // │  Phase: Modification4 (ordered)                                          │
            // │    WERouteNumberObserverSystem → after Routes.InitializeSystem (Created)│
            // │    WEAttachedParentNetObserverSystem → after GeometrySystem (curve)    │
            // │                                                                          │
            // │  Phase: Modification4B (ordered)                                         │
            // │    WEBuildingAddressObserverSystem → after RoadConnectionSystem (1)     │
            // │      RoadConnectionUpdated + Aggregate→ConnectedBuilding → G address  │
            // │                                                                          │
            // │  Phase: Modification5 (ordered)                                          │
            // │    WERouteTopologyObserverSystem → after WaypointConnectionSystem       │
            // │                                                                          │
            // │  Phase: Cleanup (ordered)                                                │
            // │    WETemplateDisposalSystem → CleanupEntity remnants + Deleted orphans  │
            // │      (runs on city unload / main menu; no Deserialize required)         │
            // │                                                                          │
            // │  Self-registered (Modification2B via BelzontBasicSystem):                │
            // │    WENodeExtraDataUpdater2B → erase WENetNodeInformation on agg nodes   │
            // │    WEGamePropSpawnSystem  → reads WETemplateManager; spawns game props   │
            // │                                                                          │
            // │  Self-registered (ModificationEnd via BelzontBasicSystem):               │
            // │    WENodeExtraDataUpdater → rebuild + EnqueueExact RoadNodeExtraData    │
            // │                                                                          │
            // │  Self-registered (EndFrame via BelzontBasicSystem):                      │
            // │    WERendererSystem       → reads WEPreCullingSystem, WEWorldPicker*     │
            // │    WEPostRendererSystem   → reads WETemplateManager; resolves text/image │
            // │    WEEmissiveLightSystem  → reads WEPreCullingSystem; emissive lighting  │
            // │                                                                          │
            // └──────────────────────────────────────────────────────────────────────────┘
            updateSystem.UpdateAfter<WEWorldPickerTooltip>(SystemUpdatePhase.UITooltip);

            updateSystem.UpdateAt<WEWorldPickerController>(SystemUpdatePhase.ModificationEnd);
            updateSystem.UpdateAt<WEUISystem>(SystemUpdatePhase.UIUpdate);
            updateSystem.UpdateAt<WEMainUISystem>(SystemUpdatePhase.UIUpdate);
            updateSystem.UpdateAt<WELayoutController>(SystemUpdatePhase.UIUpdate);

            updateSystem.UpdateAt<FontServer>(SystemUpdatePhase.Rendering);
            updateSystem.UpdateAt<WEAtlasesLibrary>(SystemUpdatePhase.Rendering);
            updateSystem.UpdateAt<WECustomMeshLibrary>(SystemUpdatePhase.Rendering);
            updateSystem.UpdateAfter<WETemplateManager>(SystemUpdatePhase.Rendering);
            updateSystem.UpdateAfter<WETemplateUpdateSystem>(SystemUpdatePhase.Rendering);
            updateSystem.UpdateAt<WETemplateQuerySystem>(SystemUpdatePhase.UIUpdate);
            updateSystem.UpdateAfter<WEPrefabLayoutSystem>(SystemUpdatePhase.Rendering);
            updateSystem.UpdateAt<WETemplateDisposalSystem>(SystemUpdatePhase.Cleanup);

            // FNMAP-obs Effects (feature 0x06): DayNight only — never EnqueueExact(NeverUpdating); no ByMask(0,…).
            updateSystem.UpdateAfter<WEDayNightEffectObserverSystem, LightingSystem>(SystemUpdatePhase.PreCulling);
            // FNMAP-obs-0x10: RouteColor — ColorUpdated → global RouteColor (interval 1).
            updateSystem.UpdateAt<WERouteColorObserverSystem>(SystemUpdatePhase.PreCulling);
            // FNMAP-obs-0x12: BuildingMainRenter — RentersUpdated → E subject = property (interval 1).
            updateSystem.UpdateAt<WEBuildingMainRenterObserverSystem>(SystemUpdatePhase.PreCulling);
            // FNMAP-obs-0x15: MeshColorChannels — after MeshColorSystem applies buffer writes (interval 1).
            updateSystem.UpdateAfter<WEMeshColorChannelsObserverSystem, MeshColorSystem>(SystemUpdatePhase.PreCulling);
            updateSystem.UpdateAt<WEPreCullingSystem>(SystemUpdatePhase.PreCulling);

            // FNMAP-obs-0x01: Calendar — GameSimulation only (no EditorSimulation).
            updateSystem.UpdateAfter<WECalendarObserverSystem, TimeSystem>(SystemUpdatePhase.GameSimulation);

            // FNMAP-obs-0x05: SimulationFrame — GameSimulation only; interval 32; pause early-out.
            updateSystem.UpdateAt<WESimulationFrameObserverSystem>(SystemUpdatePhase.GameSimulation);
            // FNMAP-obs-0x13: CompanyTradeCost — dedicated G band 1024; pause early-out; not SimulationFrame.
            updateSystem.UpdateAt<WECompanyTradeCostObserverSystem>(SystemUpdatePhase.GameSimulation);

            // FNMAP-obs-0x10+0x11: Target value change (WEPreviousTarget) → VehicleTarget + RouteDestination.
            updateSystem.UpdateAt<WEVehicleTargetObserverSystem>(SystemUpdatePhase.GameSimulation);
            // FNMAP-obs-0x11: CurrentRoute value / abandon (WEPreviousCurrentRoute); Consist layout hash.
            updateSystem.UpdateAt<WEVehicleAssignedLineObserverSystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateAt<WEVehicleConsistObserverSystem>(SystemUpdatePhase.GameSimulation);

            // FNMAP-obs-0x03: live city stats (pop/money/XP); config via Harmony ApplyOptions / SetCityName.
            updateSystem.UpdateAfter<WECityLiveStatsObserverSystem, CitySystem>(SystemUpdatePhase.Modification1);

            // FNMAP-obs-0x14: RoadAggregation — edges after AggregateSystem (interval 1).
            updateSystem.UpdateAfter<WERoadAggregationObserverSystem, AggregateSystem>(SystemUpdatePhase.Modification2B);
            // FNMAP-obs-0x14: AttachedParentNet — composition path (Mod3) + curve path (Mod4).
            updateSystem.UpdateAfter<WEAttachedParentNetObserverSystem, CompositionSelectSystem>(SystemUpdatePhase.Modification3);

            // FNMAP-obs-0x10: RouteNumber — global on Created; VehicleAssignedLine is CurrentRoute (0x11).
            updateSystem.UpdateAfter<WERouteNumberObserverSystem, Game.Routes.InitializeSystem>(SystemUpdatePhase.Modification4);
            updateSystem.UpdateAfter<WEAttachedParentNetObserverSystem, Game.Net.GeometrySystem>(SystemUpdatePhase.Modification4);
            // FNMAP-obs-0x12: BuildingAddress G — RoadConnectionUpdated + Aggregate→ConnectedBuilding (interval 1).
            updateSystem.UpdateAfter<WEBuildingAddressObserverSystem, RoadConnectionSystem>(SystemUpdatePhase.Modification4B);
            // FNMAP-obs-0x10: RouteWaypoints + RouteDestination global on topology change.
            updateSystem.UpdateAfter<WERouteTopologyObserverSystem, WaypointConnectionSystem>(SystemUpdatePhase.Modification5);

            SubscribeParadoxPlaysetReload();
            ReloadAssetsWeStuff();
        }

        private static bool s_gameLocaleSubscribed;
        private static bool s_paradoxPlaysetSubscribed;

        /// <summary>
        /// FNMAP-obs-0x04: clear module enable cache + unfreeze LoadedMods, then schedule WE asset-folder reload.
        /// </summary>
        private static void ReloadAssetsWeStuff()
        {
            Builtin.WEModuleFn.ClearModuleStates();
            WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.LoadedMods);
            WEAssetsSettingsLoaderUtility.ResetCooldown();
            MainThreadDispatcher.RegisterUpdater(WEAssetsSettingsLoaderUtility.ReloadAssetsSettings);
        }

        private static void SubscribeParadoxPlaysetReload()
        {
            if (s_paradoxPlaysetSubscribed) return;
            var ds = AssetDatabase<ParadoxMods>.instance?.dataSource as ParadoxModsDataSource;
            if (ds == null) return;
            ds.onAfterActivePlaysetOrModStatusChanged += ReloadAssetsWeStuff;
            s_paradoxPlaysetSubscribed = true;
        }

        private static void UnsubscribeParadoxPlaysetReload()
        {
            if (!s_paradoxPlaysetSubscribed) return;
            var ds = AssetDatabase<ParadoxMods>.instance?.dataSource as ParadoxModsDataSource;
            if (ds != null)
                ds.onAfterActivePlaysetOrModStatusChanged -= ReloadAssetsWeStuff;
            s_paradoxPlaysetSubscribed = false;
        }

        public override void OnDispose()
        {
            UnsubscribeGameLocaleRefresh();
            UnsubscribeParadoxPlaysetReload();
        }

        public unsafe override void DoOnLoad()
        {
            LogUtils.DoInfoLog("WETextDataMaterial = " + sizeof(WETextDataMaterial));
            World.DefaultGameObjectInjectionWorld.GetOrCreateSystemManaged<GamePanelUISystem>().SetDefaultArgs(new WEMainPanel());
            LogUtils.DoInfoLog($"Registered panel: {typeof(WEMainPanel).FullName}");

            SubscribeGameLocaleRefresh();

            MainThreadDispatcher.RegisterUpdater(() =>
            {
                var asset = AssetDatabase.global.GetAsset(SearchFilter<UIModuleAsset>.ByCondition(asset => asset.name == "k45-we-vuio"));
                LogUtils.DoInfoLog($"Forcing loading UI asset: {asset?.name} ({asset?.path})");
                GameManager.instance.modManager.AddUIModule(asset);
            });
        }

        /// <summary>
        /// FNMAP-obs-0x02: always EnqueueExact(GameLocale) on dictionary rebuild (even if locale id unchanged).
        /// Does not touch FormatCulture / WeFormatCulture.
        /// </summary>
        private static void SubscribeGameLocaleRefresh()
        {
            if (s_gameLocaleSubscribed) return;
            var lm = GameManager.instance?.localizationManager;
            if (lm == null) return;
            lm.onActiveDictionaryChanged += OnActiveDictionaryChanged;
            s_gameLocaleSubscribed = true;
        }

        private static void UnsubscribeGameLocaleRefresh()
        {
            if (!s_gameLocaleSubscribed) return;
            var lm = GameManager.instance?.localizationManager;
            if (lm != null)
                lm.onActiveDictionaryChanged -= OnActiveDictionaryChanged;
            s_gameLocaleSubscribed = false;
        }

        private static void OnActiveDictionaryChanged()
            => WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.GameLocale);

        internal static bool IsInitializationComplete
        {
            get
            {
                var tss = World.DefaultGameObjectInjectionWorld?.GetExistingSystemManaged<TextureStreamingSystem>();
                var pdx = PlatformManager.instance?.GetPSI<PdxSdkPlatform>("PdxSdk");
                return tss != null
                    && tss.VTMaterialsCountAssetsCount > 0
                    && tss.VTMaterialsLeftToLoadCount == 0
                    && tss.VTMaterialsDuplicatesToProcessCount == 0
                    && GameManager.instance.modManager.isInitialized
                    && GameManager.instance.modManager.AreCodeModsLoaded()
                    && TaskManager.instance.GetTaskProgress("Boot") >= 1
                    && (pdx == null || !s_ongoingPleaseWait(pdx));
            }
        }

        public override BasicModData CreateSettingsFile()
        {
            return new WEModData(this);
        }

        internal static WEModData WeData => ModData as WEModData;
    }
}
