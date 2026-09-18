# Feature `0x04` — Module observer / Refresh placement

Suggested task id: **`FNMAP-obs-0x04`** ([0141])

*Part of [07-observer-placement](00-README.md). Catalog: [04-group-catalog.md](../04-group-catalog.md). Matrix: [05-formula-to-groups.md](../05-formula-to-groups.md). Gap: [06 §8](../06-research-gaps.md).*

**Implemented (2026-09-17):** `WEModuleFn.ClearModuleStates()`; `WriteEverywhereCS2Mod.ReloadAssetsWeStuff` clears + `EnqueueExact(LoadedMods)` then asset reload; Paradox `onAfterActivePlaysetOrModStatusChanged` subscribe/unsubscribe (`OnDispose`).

---

## Events table

| Enum (proposed) | Id | Scope | Recommended placement |
|-----------------|-----|-------|------------------------|
| `LoadedMods` | `0x00000401` | G | **Extend** existing `WriteEverywhereCS2Mod` handler on `ParadoxModsDataSource.onAfterActivePlaysetOrModStatusChanged`: clear `WEModuleFn.moduleStates`, then `EnqueueExact(LoadedMods)` |

Systemwide — no module Refresh; city-wide enqueue only ([02](../02-systemwide-vs-overridable.md)).

---

## Recommendation summary

- WE **already** subscribes to Paradox playset / mod-status changes in `WriteEverywhereCS2Mod.DoOnCreateWorld` (`reloadAssetsWeStuff`); today that path only schedules `WEAssetsSettingsLoaderUtility` asset-folder reload.
- `WEModuleFn` caches bare mod names **and** full `!module` expressions in private static `moduleStates` with **no** invalidation — stale until process restart ([06 §8](../06-research-gaps.md)).
- **Preferred:** same handler — clear cache, then `WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.LoadedMods)` **before** the existing asset-reload schedule. Do **not** wait on the 50-frame cooldown or fold into `ReloadAssetsSettings` (wrong trigger surface).
- No new ECS observer system and no Harmony: vanilla event already fires after active-mod maps update.
- Depends on FNMAP-01 for enum `LoadedMods`; city-wide unfreeze API already exists (no FNMAP-03).

---

## Per-event

### `LoadedMods` (`0x00000401`)

#### Mechanism

**Existing C# event subscription + cache clear + global enqueue** (not a poll system).

1. Vanilla / Paradox raises `onAfterActivePlaysetOrModStatusChanged` after mod enable/disable or active playset change finishes updating active-mod / entry maps.
2. WE handler clears `WEModuleFn` `moduleStates`.
3. Handler calls `WEUpdateGroupSystem.Instance?.EnqueueExact(LoadedMods)`.
4. `WEUpdateGroupSystem` drains at **EndFrame** and disables matching enabled `WEFormulaeFrozen`.
5. Unfrozen formulae re-run `IsModuleEnabled` → cold cache → re-query `ExecutableAsset` (`isMod && isLoaded && name == …`).

#### UpdateAfter / phase

| Item | Value |
|------|--------|
| Registration | **None new** — extend local `reloadAssetsWeStuff` already wired in `DoOnCreateWorld` |
| Trigger | `ParadoxModsDataSource.onAfterActivePlaysetOrModStatusChanged` (`Action`) |
| Drain | `WEUpdateGroupSystem` — `AllowedPhase.EndFrame` (enqueue is phase-agnostic) |

No `UpdateAfter` / `GetUpdateInterval` — discrete Paradox event → clear + `EnqueueExact` (**not** an observer system; interval policy N/A). See [00-README](00-README.md).

#### Vanilla / WE touchpoints (evidence)

**WE (in-repo)**

| Path | Evidence |
|------|----------|
| `BelzontWE/WriteEverywhereCS2Mod.cs` ~95–101 | `reloadAssetsWeStuff` → `ResetCooldown` + `RegisterUpdater(ReloadAssetsSettings)`; `+= onAfterActivePlaysetOrModStatusChanged`; bootstrap call |
| `BelzontWE/BuiltinFn/WEModuleFn.cs` | `moduleStates` dict; `IsModSingleEnabled` / expression eval cache; public formula `IsModuleEnabled` |
| `BelzontWE/Utils/WEAssetsSettingsLoaderUtility.cs` | Asset `K45_WE` folder reload only; **orthogonal** to module enable cache |
| `BelzontWE/Systems/WEDayNightEffectObserverSystem.cs` | Reference `EnqueueExact` shape (poll-based; Module is event-based instead) |
| `BelzontWE/Systems/WEUpdateGroupSystem.cs` | `EnqueueExact` → pending exact conditions |
| `BelzontWE/Bridge/UpdateGroupBridge.cs` | `RefreshGroup` → same enqueue for external mods |

**Vanilla (kcs2m)**

| Touchpoint | Evidence |
|------------|----------|
| `Colossal.IO.AssetDatabase.dll` → `ParadoxModsDataSource.cs` ~L32 | `public event Action onAfterActivePlaysetOrModStatusChanged;` |
| Same file ~L186 | Invoked from `OnModStatusChanged` after enable/disable when active-mod set actually changed |
| Same file ~L318 | Invoked at end of `OnActivePlaysetChanged` after populate / activate |
| `Game.dll` → `Game/SceneFlow/GameManager.cs` ~L1518 / L1524 | Game also `+=` same event (`OnActivePlaysetChanged` path) during Paradox DB register |

Timing is **after** active-mod / entry updates — safe to re-query `ExecutableAsset.isLoaded`.

```text
ParadoxModsDataSource
  OnModStatusChanged / OnActivePlaysetChanged
       → updates m_ActiveMods / entries
       → onAfterActivePlaysetOrModStatusChanged.Invoke()

WE WriteEverywhereCS2Mod.reloadAssetsWeStuff (extend):
       → WEModuleFn.ClearModuleStates()
       → EnqueueExact(0x00000401)
       → (existing) ResetCooldown + RegisterUpdater(ReloadAssetsSettings)

EndFrame:
  WEUpdateGroupSystem drains → unfreeze Frozen layouts with LoadedMods membership
```

#### Code sketch

```csharp
// BelzontWE/BuiltinFn/WEModuleFn.cs
internal static void ClearModuleStates()
{
    moduleStates.Clear();
}
```

```csharp
// BelzontWE/WriteEverywhereCS2Mod.cs — inside DoOnCreateWorld (extend existing local)
static void reloadAssetsWeStuff()
{
    Builtin.WEModuleFn.ClearModuleStates();
    WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.LoadedMods);
    // Until FNMAP-01: EnqueueExact(0x00000401u);

    WEAssetsSettingsLoaderUtility.ResetCooldown();
    MainThreadDispatcher.RegisterUpdater(WEAssetsSettingsLoaderUtility.ReloadAssetsSettings);
}

(AssetDatabase<ParadoxMods>.instance.dataSource as ParadoxModsDataSource)
    .onAfterActivePlaysetOrModStatusChanged += reloadAssetsWeStuff;
reloadAssetsWeStuff(); // bootstrap: clear harmless; enqueue no-ops if Instance null
```

Bridge / debug:

```csharp
UpdateGroupBridge.RefreshGroup(0x00000401u);
// or WEUpdateGroupSystem.Instance?.EnqueueExact(0x00000401u);
```

#### Alternatives rejected

| Alternative | Why rejected |
|-------------|--------------|
| Clear/enqueue only inside `ReloadAssetsSettings` | 50-frame cooldown; runs only for new `K45_WE` asset folders — misses pure code-mod toggles |
| New `WELoadedModsObserverSystem` poll | Event already exists and is subscribed; poll would lag and duplicate work |
| Harmony postfix on `GameManager` playset handlers | Heavier; WE already has the Paradox data-source event |
| Defer clear until after asset-reload updater | Formulae unfreeze must not wait on cooldown; AssetDatabase is already updated when the event fires |
| Per-key cache invalidate (single mod name) | Expressions share the same dict; full `Clear()` is correct and cheap |
| Subject Refresh | Global loaded-mod set; no domain entity |

#### Risks

- **Bootstrap enqueue** at world create: `Instance` may be null — null-conditional is required; no mass unfreeze until system exists (layouts evaluate normally first).
- **Code mods vs asset packs:** `IsModSingleEnabled` keys on `ExecutableAsset` name + `isLoaded`; playset event covers Paradox active-mod changes. Local/non-Paradox load paths that never raise this event would still leave cache stale — rare for CS2 Paradox Mods flow; note if a second hook is ever needed.
- **`OnDispose` empty:** subscription never unsubscribed today (pre-existing); optional cleanup when touching dispose.
- **Enum not shipped yet:** product code must wait for FNMAP-01 `LoadedMods = 0x00000401u` (or temporary literal only in spikes).

---

## Dependencies

| Slice | Relation to FNMAP-obs-0x04 |
|-------|----------------------------|
| **FNMAP-01** | **Required** — enum `LoadedMods`, registry, locale key `0x00000401` |
| **FNMAP-02** | Annotate `WEModuleFn.IsModuleEnabled` → `LoadedMods` |
| **FNMAP-03** | **Not required** (global only) |
| **FNMAP-obs-0x0*** (other globals) | Sibling; this feature is event-extend, not DayNight-style poll |
| **FNMAP-obs-0x04** | `ClearModuleStates` + extend `reloadAssetsWeStuff` + playtest |

**Playtest:** layout with `!module` for a toggleable mod → enable/disable or switch playset → frozen text unfreezes and flips 0/1 without restart.

---

## Open questions

**Settled (review):**

| Topic | Decision |
|-------|----------|
| Bootstrap `reloadAssetsWeStuff` | **Clear + EnqueueExact** (`?.` safe) |
| OnDispose unsubscribe | **Yes** — fix in FNMAP-obs-0x04 |
| Second hook | **Paradox only** — document mod Refresh elsewhere |
| Clear API name | **`ClearModuleStates()`** |
