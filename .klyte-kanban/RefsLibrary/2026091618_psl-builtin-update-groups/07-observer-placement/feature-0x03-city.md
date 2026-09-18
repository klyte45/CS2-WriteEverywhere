# Feature `0x03` — City (config + live stats)

**Task:** `FNMAP-obs-0x03` ([0140])  
**Band:** Systemwide — `EnqueueExact` / `RefreshGroup` (modules blocked at bridge).  
**Catalog:** [04-group-catalog.md](../04-group-catalog.md) § Feature `0x03`.  
**No misc bucket** — one event per field; new city fields → next free event (`0x0B`…).

**Implemented (2026-09-17):** `WECityLiveStatsObserverSystem` (interval **64**, after `CitySystem` Modification1) for Population/Money/XP. `WECityConfigRefreshPatches` Harmony prefix+postfix on `MenuUISystem.ApplyOptions` enqueues **only changed** name/option keys (`leftHandTraffic`, `naturalDisasters`, `unlockAll`, `unlimitedMoney`, `unlockMapTiles`); `SetCityName` → CityName. Theme is not set by ApplyOptions. No config safety poll; no mid-session UnlockAll/UnlimitedMoney/Theme observers beyond changed ApplyOptions keys.

---

## Events table

| Enum | Id | Vanilla source | Recommended observer |
|------|-----|----------------|----------------------|
| `CityLeftHandTraffic` | `0x00000301` | `CityConfigurationSystem.leftHandTraffic` (+ `overrideLeftHandTraffic`) | Harmony postfix on apply / Debug setter; optional low-rate poll safety net |
| `CityName` | `0x00000302` | `cityName` / `overrideCityName` | Harmony postfix `ToolbarBottomUISystem.SetCityName`; also menu `ApplyOptions` |
| `CityTheme` | `0x00000303` | `defaultTheme` / `overrideThemeName` / `loadedDefaultTheme` | Harmony on theme writers (`PostDeserialize` resolve, editor `MapPanelSystem`, Debug “Select next theme”) |
| `CityNaturalDisasters` | `0x00000304` | `naturalDisasters` (+ override) | Harmony on `MenuUISystem.ApplyOptions` / preload apply; optional poll |
| `CityUnlockAll` | `0x00000305` | `unlockAll` (+ override); Debug also flips `UnlockAllSystem.Enabled` | Harmony on ApplyOptions + Debug unlock; optional poll of `unlockAll` |
| `CityUnlimitedMoney` | `0x00000306` | `unlimitedMoney` (+ override); mirrored to `PlayerMoney.m_Unlimited` on load | Harmony on ApplyOptions / `CitySystem.PostDeserialize`; optional poll |
| `CityUnlockMapTiles` | `0x00000307` | `unlockMapTiles` (+ override) | Harmony on ApplyOptions / preload; optional poll |
| `CityPopulation` | `0x00000308` | `Population.m_Population` on `CitySystem.City` | Poll (edge-detect) after `CountHouseholdDataSystem` / on sim band |
| `CityMoney` | `0x00000309` | `CitySystem.moneyAmount` ← `PlayerMoney.money` | Poll (edge-detect) after `CitySystem` |
| `CityXP` | `0x0000030A` | `CitySystem.XP` ← `XP.m_XP` | Poll (edge-detect) after `CitySystem` (fed by `XPSystem`) |

`0x00000300` reserved (feature base).

---

## Summary

Vanilla city **options** (LHT, disasters, unlock-all, unlimited money, unlock tiles, initial name/theme) are applied mainly at **new/load** via `MenuUISystem.ApplyOptions` → `override*` → `CityConfigurationSystem.OnGamePreload` copies overrides into live fields; deserialize / `PostDeserialize` finalize theme and LHT side-effects (`FlipTrafficHandednessSystem`). Mid-session, the only first-party **rename** path found is `ToolbarBottomUISystem.SetCityName`; mid-session **LHT / theme / unlock-all** appear on **Debug UI** (and editor theme on `MapPanelSystem`). There is **no** vanilla event bus for these properties — prefer **Harmony postfix on apply methods**, plus an optional low-rate **poll** so mods that write properties directly still unfreeze.

Live stats have no discrete “changed” event either: `CountHouseholdDataSystem` (GameSimulation, interval **16**) writes `Population` on the city entity; `CitySystem` (Modification1) caches `moneyAmount` / `XP` from `PlayerMoney` / `XP` each update; `XPSystem` (ModificationEnd) drains the XP queue into `XP.m_XP`. Prefer a single **WECityLiveStatsObserverSystem** that edge-detects the three live values at **`GetUpdateInterval` = 64** (locked) and `EnqueueExact` only on change. Optional config safety poll: **256**. Harmony apply paths: no interval. See [interval policy](00-README.md).

All enqueue calls: `WEUpdateGroupSystem.Instance?.EnqueueExact(...)` (global).

---

## Per-event recommendations

### Config / cheat settings (`0x301`–`0x307`) — group similar apply paths

**Shared vanilla apply funnel**

| Step | Type | Role |
|------|------|------|
| `MenuUISystem.ApplyOptions(string cityName, Dictionary<string,bool> options)` | UI | Sets `overrideCityName` + `overrideLeftHandTraffic` / `overrideNaturalDisasters` / `overrideUnlockAll` / `overrideUnlimitedMoney` / `overrideUnlockMapTiles` (+ `UserState`) before load |
| `CityConfigurationSystem.OnGamePreload` | System | `cityName = overrideCityName`; same for LHT, disasters, unlockAll, unlimitedMoney, unlockMapTiles |
| `CityConfigurationSystem.Deserialize` / `SetDefaults` | Serialize | When `!overrideLoadedOptions`, restore live fields from loaded/`m_Loaded*` |
| `CityConfigurationSystem.OnGameLoaded` | System | `m_UnlockAllSystem.Enabled = unlockAll` |
| `CityConfigurationSystem.PostDeserialize` | System | Resolve `defaultTheme` from `overrideThemeName`; if LHT/theme ≠ loaded, mark sublanes Updated + `FlipTrafficHandednessSystem.Update()` |
| `CitySystem.PostDeserialize` | System | `PlayerMoney.m_Unlimited = unlimitedMoney` on NewGame/LoadGame |

**Mid-session / specialty writers**

| Writer | Events |
|--------|--------|
| `ToolbarBottomUISystem.SetCityName` (`toolbarBottom` / `setCityName`) | `CityName` only |
| `DebugSystem` BoolField “Lefthand traffic” | `CityLeftHandTraffic` |
| `DebugSystem` “Select next theme” | `CityTheme` |
| `DebugSystem` “Unlock all” → `UnlockAllSystem.Enabled = true` (does **not** set `unlockAll` property) | Prefer also enqueue `CityUnlockAll` if formulae read the effective cheat; document mismatch |
| `MapPanelSystem` (editor) sets `defaultTheme` | `CityTheme` |

**Recommendation:** one Harmony patch class covering the high-signal apply methods; optional `WECityConfigPoll` edge-detect as safety net (**`GetUpdateInterval` = 256** — rarely changes; never `1`).

```csharp
// Sketch — Harmony postfix on discrete apply paths
[HarmonyPatch(typeof(ToolbarBottomUISystem), "SetCityName")]
static class Patch_SetCityName
{
    static void Postfix() =>
        WEUpdateGroupSystem.Instance?.EnqueueExact(0x00000302u); // CityName
}

[HarmonyPatch(typeof(MenuUISystem), "ApplyOptions")]
static class Patch_MenuApplyOptions
{
    // After overrides are written; load will copy in OnGamePreload.
    // Enqueue all option ids that may have changed (or always enqueue 0x301–0x307 + name).
    static void Postfix() =>
        WEUpdateGroupSystem.Instance?.EnqueueExact(
            0x00000301u, 0x00000302u, 0x00000303u, 0x00000304u,
            0x00000305u, 0x00000306u, 0x00000307u);
}

// Debug LHT setter is a compiler-generated delegate — prefer:
//  - postfix CityConfigurationSystem.set_leftHandTraffic if property setter is patchable, or
//  - poll leftHandTraffic, or
//  - postfix FlipTrafficHandednessSystem.OnUpdate / Update when used as side-effect of LHT change
```

**Per-id notes**

| Id | Edge cases |
|----|------------|
| `CityLeftHandTraffic` | Vanilla often fixed in-session; Debug + mods can flip. Still annotate. Optional poll. Consumers today: `WEAttachedFn` RHW offset. |
| `CityName` | Live rename = `SetCityName`. Preload name via `overrideCityName`. |
| `CityTheme` | Resolved in `PostDeserialize`; cleared `overrideThemeName` after resolve. Editor + Debug can change live `defaultTheme`. |
| `CityNaturalDisasters` / `CityUnlockMapTiles` | No mid-game vanilla UI writer found beyond ApplyOptions / deserialize. |
| `CityUnlockAll` | Property vs `UnlockAllSystem.Enabled` can diverge (Debug). Decide whether formulae read property, system Enabled, or both — enqueue when either changes. |
| `CityUnlimitedMoney` | Property drives `PlayerMoney.m_Unlimited` only in `CitySystem.PostDeserialize` — mid-session property flips may not update money display until reload unless mods sync. |

### Live stats (`0x308`–`0x30A`) — poll with cadence

| Id | Read path | Vanilla updater | Cadence note |
|----|-----------|-----------------|--------------|
| `CityPopulation` | `EM.GetComponentData<Population>(city).m_Population` | `CountHouseholdDataSystem.ResultJob` @ GameSimulation, vanilla interval **16** | WE poll **64** (locked) — display-tolerant |
| `CityMoney` | `CitySystem.moneyAmount` | `CitySystem.OnUpdate` @ Modification1 copies `PlayerMoney.money` | Edge-detect; WE interval **64** (same system) |
| `CityXP` | `CitySystem.XP` | `XPSystem` @ ModificationEnd → `XP.m_XP`; `CitySystem` caches | Edge-detect; same **64** |

```csharp
// Sketch — WECityLiveStatsObserverSystem (pattern: WEDayNightEffectObserverSystem)
public partial class WECityLiveStatsObserverSystem : GameSystemBase
{
    CitySystem m_city;
    int m_prevPop = int.MinValue, m_prevMoney = int.MinValue, m_prevXp = int.MinValue;

    protected override void OnCreate()
    {
        base.OnCreate();
        m_city = World.GetOrCreateSystemManaged<CitySystem>();
    }

    protected override void OnUpdate()
    {
        var city = m_city.City;
        if (city == Entity.Null) return;

        int pop = EntityManager.HasComponent<Population>(city)
            ? EntityManager.GetComponentData<Population>(city).m_Population : 0;
        int money = m_city.moneyAmount;
        int xp = m_city.XP;

        // First sample: seed only
        if (m_prevPop == int.MinValue) { Seed(pop, money, xp); return; }

        if (pop != m_prevPop)
            WEUpdateGroupSystem.Instance?.EnqueueExact(0x00000308u);
        if (money != m_prevMoney)
            WEUpdateGroupSystem.Instance?.EnqueueExact(0x00000309u);
        if (xp != m_prevXp)
            WEUpdateGroupSystem.Instance?.EnqueueExact(0x0000030Au);

        Seed(pop, money, xp);
    }

    void Seed(int p, int m, int x) { m_prevPop = p; m_prevMoney = m; m_prevXp = x; }

    public override int GetUpdateInterval(SystemUpdatePhase phase) => 64; // locked — see 07 interval policy
}

// Register e.g. UpdateAfter<WECityLiveStatsObserverSystem, CitySystem>(…)
// or GameSimulation after CountHouseholdDataSystem for population freshness.
```

Harmony postfix on `XPSystem` queue drain / money Add paths is possible but **noisy** (many writers to `PlayerMoney`); poll of `CitySystem` caches is preferred.

---

## Dependencies

| Dep | Why |
|-----|-----|
| FNMAP-01 | Enum members `0x301`–`0x30A` + i18n keys |
| FNMAP-obs-0x03 | Wire this feature’s observer / Harmony patches |
| Existing `WEUpdateGroupSystem.EnqueueExact` | City-wide unfreeze only — no FNMAP-03 entity API |
| Pattern ref | `WEDayNightEffectObserverSystem` + `WriteEverywhereCS2Mod` `UpdateAfter` registration |
| Formulae | `WECityFn` getters stay **unannotated**; field readers / future helpers take the matching City* id; `WEAttachedFn` LHT → `CityLeftHandTraffic` |

---

## Open questions

**Settled (review):**

| Topic | Decision |
|-------|----------|
| Config safety poll (`0x301`–`0x307`) | **Harmony-only** + mod `RefreshGroup`; no config poll |
| `CityUnlockAll` / `CityUnlimitedMoney` / `CityTheme` observers | **No gameplay observer** — values don't change mid-session; groups stay for formulae / mod Refresh; Harmony `ApplyOptions` at load/preload only where applicable |
| `CityLeftHandTraffic`, `CityName`, disasters, unlock tiles | Harmony on apply paths (+ optional mod Refresh) |
| Live-stats poll | **64** (unchanged) |
| Preload `ApplyOptions` enqueue | **Only ids whose name/option value actually changed** (prefix snapshot vs args); Theme not written by ApplyOptions |

---

## Sources (kcs2m + in-repo)

- kcs2m `Game.dll`: `Game/City/CityConfigurationSystem.cs`, `Game/Simulation/CitySystem.cs`, `Game/City/Population.cs`, `Game/City/PlayerMoney.cs`, `Game/City/XP.cs`, `Game/Simulation/CountHouseholdDataSystem.cs`, `Game/Simulation/XPSystem.cs`, `Game/UI/Menu/MenuUISystem.cs` (`ApplyOptions`), `Game/UI/InGame/ToolbarBottomUISystem.cs` (`SetCityName`), `Game/Debug/DebugSystem.cs`, `Game/Net/FlipTrafficHandednessSystem.cs`, `Game/Common/SystemOrder.cs`
- In-repo: `BelzontWE/BuiltinFn/WECityFn.cs`, `WEAttachedFn.cs`, `WEDayNightEffectObserverSystem.cs`, `WEUpdateGroupSystem.cs`
