using Belzont.Utils;
using Game.City;
using Game.UI.InGame;
using Game.UI.Menu;
using HarmonyLib;
using System.Collections.Generic;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// FNMAP-obs-0x03: Harmony apply-path Refresh for city config options (no config safety poll).
    /// <see cref="MenuUISystem.ApplyOptions"/> enqueues only ids whose override/name actually changed.
    /// Theme is not written by ApplyOptions — no CityTheme enqueue here.
    /// After patches take <c>bool __runOriginal</c> so they still run when another mod skips the original.
    /// Comparison Prefix (<see cref="BeforeApplyOptions"/>) uses <see cref="Priority.First"/>;
    /// After patches use <see cref="Priority.Last"/> so they observe other mods' changes.
    /// </summary>
    public class WECityConfigRefreshPatches : Redirector, IRedirectableWorldless
    {
        private struct ApplyOptionsSnapshot
        {
            public bool valid;
            public string cityName;
            public bool leftHandTraffic;
            public bool naturalDisasters;
            public bool unlockAll;
            public bool unlimitedMoney;
            public bool unlockMapTiles;
        }

        public void Awake()
        {
            AddRedirect(
                typeof(MenuUISystem).GetMethod("ApplyOptions", RedirectorUtils.allFlags),
                GetType().GetMethod(nameof(BeforeApplyOptions), RedirectorUtils.allFlags),
                GetType().GetMethod(nameof(AfterApplyOptions), RedirectorUtils.allFlags),
                null,
                Priority.First,
                Priority.Last);
            AddRedirect(
                typeof(ToolbarBottomUISystem).GetMethod("SetCityName", RedirectorUtils.allFlags),
                null,
                GetType().GetMethod(nameof(AfterSetCityName), RedirectorUtils.allFlags),
                null,
                Priority.Normal,
                Priority.Last);
        }

        private static void BeforeApplyOptions(out ApplyOptionsSnapshot __state)
        {
            __state = default;
            var conf = ResolveCityConfiguration();
            if (conf == null) return;
            __state = new ApplyOptionsSnapshot
            {
                valid = true,
                cityName = conf.overrideCityName,
                leftHandTraffic = conf.overrideLeftHandTraffic,
                naturalDisasters = conf.overrideNaturalDisasters,
                unlockAll = conf.overrideUnlockAll,
                unlimitedMoney = conf.overrideUnlimitedMoney,
                unlockMapTiles = conf.overrideUnlockMapTiles,
            };
        }

        private static void AfterApplyOptions(string cityName, Dictionary<string, bool> options, ApplyOptionsSnapshot __state, bool __runOriginal)
        {
            if (!__state.valid) return;

            // Cap small: at most name + 5 bool options from ApplyOptions.
            var pending = new uint[6];
            int n = 0;

            if (!string.Equals(cityName, __state.cityName, System.StringComparison.Ordinal))
                pending[n++] = (uint)WEBuiltinUpdateGroups.CityName;

            if (options != null)
            {
                if (options.TryGetValue("leftHandTraffic", out var lht) && lht != __state.leftHandTraffic)
                    pending[n++] = (uint)WEBuiltinUpdateGroups.CityLeftHandTraffic;
                if (options.TryGetValue("naturalDisasters", out var disasters) && disasters != __state.naturalDisasters)
                    pending[n++] = (uint)WEBuiltinUpdateGroups.CityNaturalDisasters;
                if (options.TryGetValue("unlockAll", out var unlockAll) && unlockAll != __state.unlockAll)
                    pending[n++] = (uint)WEBuiltinUpdateGroups.CityUnlockAll;
                if (options.TryGetValue("unlimitedMoney", out var unlimited) && unlimited != __state.unlimitedMoney)
                    pending[n++] = (uint)WEBuiltinUpdateGroups.CityUnlimitedMoney;
                if (options.TryGetValue("unlockMapTiles", out var tiles) && tiles != __state.unlockMapTiles)
                    pending[n++] = (uint)WEBuiltinUpdateGroups.CityUnlockMapTiles;
            }

            if (n == 0) return;
            if (n == pending.Length)
            {
                WEUpdateGroupSystem.Instance?.EnqueueExact(pending);
                return;
            }
            var trimmed = new uint[n];
            for (int i = 0; i < n; i++)
                trimmed[i] = pending[i];
            WEUpdateGroupSystem.Instance?.EnqueueExact(trimmed);
        }

        private static void AfterSetCityName(string name, bool __runOriginal)
        {
            if (!__runOriginal) return;
            // Enqueue only — drain is after MainLoop (must not Complete jobs from UI).
            WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.CityName);
        }

        private static CityConfigurationSystem ResolveCityConfiguration()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            return world?.GetExistingSystemManaged<CityConfigurationSystem>();
        }
    }
}
