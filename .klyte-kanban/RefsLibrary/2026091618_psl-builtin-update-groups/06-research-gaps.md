# Research gaps and follow-up

## Why multiple tasks / later sprint

Annotation alone is small (FNMAP-02). Entity Refresh + domain buffer (FNMAP-03) and per-domain observers (FNMAP-04/05) are larger and may need playtest. Board plan: epic **`psl-fnmap`**, tasks to **backlog** after this pack is reviewed — not Sprint_016.

Suggested slices: [00-README.md](00-README.md).

---

## Open spikes

### 1. Domain-entity buffer vs reverse index

[03](03-entity-refresh-api.md) prefers freeze-time `WEUpdateGroupDomain` pairs. Alternatives:

- Reverse map subject → WE nodes (memory + maintenance)
- Resolve only from `TargetEntityEffective` (wrong for vehicle→route)

**Need:** prototype cost on a busy save before locking FNMAP-03.

### 2. Continuous clock vs minute band

`GetTimeStringWeLocale` updates every minute (or faster). PSL freeze after first eval fights a ticking clock.

Options:

- Suggest `CalendarClockMinute` + observer at minute boundaries only
- Leave calendar time **unannotated** / empty groups (stay live)
- Special “soft freeze” (deferred — out of PSL v1)

**Need:** product call — is a frozen clock layout a real author goal?

### 3. VehicleIdentity / usually-static domains — **settled**

Vanilla plate/serial (and LHT) may rarely change, but formulae **still** use domain groups (`VehicleIdentity`, `CityLeftHandTraffic`, route destination, …). Other mods can make them dynamic and call Refresh. First-party observers may be optional/cheap. Pure transforms use `NeverUpdating` instead — [04](04-group-catalog.md).

### 4. RouteColor without a builtin formula

Reserved `0x00001004` for line color / future masks. No WE formula reads color today.

**Need:** confirm vanilla component for line color via kcs2m at implement time; keep reserved or drop until a formula exists.

### 5. `GetTargetDestinationDynamic` + `SimulationFrame` cadence — **settled default**

Dynamic destination suggests entity groups **and** global `SimulationFrame` (`0x00000501`), driven by `SimulationSystem.frameIndex` via observer **`GetUpdateInterval` = 32** (forbid `1`). See [07 interval policy](07-observer-placement/00-README.md).

Binding overrides should still Refresh `VehicleTarget` / name when they change discretely; `SimulationFrame` covers continuous sim-time drift.

### 6. Multi-domain rows per membership

One formula may need **two** domain entities (e.g. destination name: route topology + named stop). Buffer may store multiple rows per group id or multiple groups.

**Need:** allow duplicate GroupId with different Domain, or split groups only.

### 7. Feature `0x00` family mask hazard

`ByMask(0, 0xFFFFFF00)` matches NeverUpdating. Documented avoidance; consider registering Effects events starting at feature `0x00` only for `0x01+` and never documenting family thaw for feature 0.

### 8. WEModuleFn static cache

Cache never invalidates until process restart unless playset hook clears it.

**Need:** clear `moduleStates` on playset/mod status + `LoadedMods` Refresh (hook already adjacent in `WriteEverywhereCS2Mod`).

### 9. NumberFormatting + culture — **settled**

All `WENumberFormattingFn` methods suggest **`WeFormatCulture`** only (not `NeverUpdating`).

### 10. Attached + LHT — **settled**

Sidewalk offset → `AttachedParentNet` + `CityLeftHandTraffic`. Keep LHT group even if vanilla is fixed in-session (mods may Refresh). Pure helpers → `NeverUpdating`, not LHT/identity substitution.

### 11. City per-field groups (no misc) — **settled direction**

`CityConfigurationMisc` removed. Feature `0x03` is one event per `CityConfigurationSystem` / `CitySystem` field (`CityName`, `CityPopulation`, …).

**Need:** when adding city-name / population builtins, annotate the matching id only; decide whether live stats (`CityPopulation` / `CityMoney`) also union `SimulationFrame` or use their own poll band.

### 12. Stale formula reference doc

`02_BuiltinFunctionsReference.md` is incomplete. Optionally refresh in a separate docs chore — not required for FNMAP.

### 13. Harmony vs poll for entity domains

Many E-domain changes lack a clean event. Options: Harmony postfix on vanilla systems, ECS query of modified components, or mod-side Refresh from Addresses/ETM.

**Need:** per-group choice in FNMAP-05; prefer first-party WE observers only where cheap (node extra data already WE-owned).

---

## Explicitly out of this pack

- Product code / enum expansion
- Kanban epic/task creation
- Sprint close
- Reverse-index performance work until profiling demands it

## Acceptance of this research pack

Reviewers should confirm:

1. 8+8 layout + feature table ([01](01-id-layout-feature-event.md))
2. Global vs entity rules + API sketch ([02](02-global-vs-entity-bounded.md), [03](03-entity-refresh-api.md))
3. Catalog ids + formula matrix ([04](04-group-catalog.md), [05](05-formula-to-groups.md))
4. Spike list priority for backlog ([this file](06-research-gaps.md))
