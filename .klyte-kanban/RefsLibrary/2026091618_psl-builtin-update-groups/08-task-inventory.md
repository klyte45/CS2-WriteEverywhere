# Task inventory — `psl-fnmap`

*Part of pack `2026091618_psl-builtin-update-groups`.*

**Board status (2026-09-16):** All **15** first-wave tasks created on **backlog** under epic **`psl-fnmap`** (detailing matched Sprint_016 / `psl-layout`). Sprint strategy still TBD — not pulled into a sprint.

| Inventory id | Board id | Title |
|--------------|----------|-------|
| FNMAP-01 | [0134] | FNMAP-01-Lock-id-layout-expand-WEBuiltinUpdateGroups |
| FNMAP-02 | [0135] | FNMAP-02-Annotate-RequiredUpdateGroups-all-builtins |
| FNMAP-03 | [0136] | FNMAP-03-Entity-scoped-Refresh-domain-binding |
| FNMAP-obs-0x00 | [0137] | FNMAP-obs-0x00-Effects-DayNight-verification |
| FNMAP-obs-0x01 | [0138] | FNMAP-obs-0x01-Calendar-minute-date-observer |
| FNMAP-obs-0x02 | [0139] | FNMAP-obs-0x02-Locale-GameLocale-WeFormatCulture |
| FNMAP-obs-0x03 | [0140] | FNMAP-obs-0x03-City-config-Harmony-live-stats-poll |
| FNMAP-obs-0x04 | [0141] | FNMAP-obs-0x04-Module-LoadedMods-cache-clear |
| FNMAP-obs-0x05 | [0142] | FNMAP-obs-0x05-SimulationFrame-band-observer |
| FNMAP-obs-0x10 | [0143] | FNMAP-obs-0x10-Route-number-destination-color |
| FNMAP-obs-0x11 | [0144] | FNMAP-obs-0x11-Vehicle-Target-AssignedLine-Consist |
| FNMAP-obs-0x12 | [0145] | FNMAP-obs-0x12-Building-address-renter-events |
| FNMAP-obs-0x13 | [0146] | FNMAP-obs-0x13-Company-TradeCost-ChangeFilter |
| FNMAP-obs-0x14 | [0147] | FNMAP-obs-0x14-Road-node-agg-attached-parent |
| FNMAP-obs-0x15 | [0148] | FNMAP-obs-0x15-Named-entity-MeshColor |

Derived from [00-README](00-README.md), [01](01-id-layout-feature-event.md)–[06](06-research-gaps.md), and [07-observer-placement](07-observer-placement/00-README.md) (settled AskQuestion tables included).

---

## How to read this list

| Column | Meaning |
|--------|---------|
| **Id** | Inventory / board title prefix under epic **`psl-fnmap`** |
| **Depends** | Hard prerequisites before meaningful DoD |
| **Scope** | Band: systemwide (`0x0X`) vs overridable (`0x1X+`); Refresh: city-wide vs subject ([02](02-systemwide-vs-overridable.md)) |
| **Refs** | Authoritative research docs |

Interval policy for all observer systems: [07-observer-placement/00-README.md](07-observer-placement/00-README.md) (pow2 ≥ 2; special-case `1` only for one-frame tags).

---

## Dependency sketch

```text
FNMAP-01  [0134]  (enum + i18n keys)
    │
    ├─► FNMAP-02  [0135]  (annotations on builtins)
    │
    ├─► FNMAP-obs-0x00 … 0x05   [0137]…[0142]  (global observers)
    │
    └─► FNMAP-03  [0136]  (entity EnqueueExact + domain buffer)
            │
            └─► FNMAP-obs-0x10 … 0x15  [0143]…[0148]  (entity observers)
                    │
                    └─► FNMAP-obs-0x15 also soft-depends on FNMAP-obs-0x02 [0139]
```

Cross-links (not hard blockers): `0x11` ↔ `0x10` / `0x05`; `0x12` ↔ `0x14` (duplicate agg fan-out); `0x13` ↔ `0x12` (renter binding).

---

## Foundation tasks

### FNMAP-01 — Lock id layout + expand enum + locale keys — board **[0134]**

| | |
|--|--|
| **Depends** | Research pack review; PSL-07 [0132] |
| **Scope** | Product: `WEBuiltinUpdateGroups` + pending i18n |
| **Refs** | [01](01-id-layout-feature-event.md), [04](04-group-catalog.md) |

**Deliverables**

- Keep `NeverUpdating` (`0`), `DayNightEffect` (`1`); add remaining catalog members with **exact** hex from [04](04-group-catalog.md).
- Confirm `RegisterBuiltins` enumerates all enum values.
- One row per id in `updateGroups_builtin_entries.txt` (7-col pending i18n — agents never edit CSV).
- Document family mask `0xFFFFFF00`; avoid family unfreeze of feature `0x00` matching NeverUpdating ([06](06-research-gaps.md) §7).

---

### FNMAP-02 — Annotate `RequiredUpdateGroups` on all builtins — board **[0135]**

| | |
|--|--|
| **Depends** | FNMAP-01 [0134] |
| **Scope** | Product: `[WEFormula]` / autosuggest |
| **Refs** | [05](05-formula-to-groups.md), [04](04-group-catalog.md) |

**Deliverables**

- Map every builtin method ↔ group(s) per [05](05-formula-to-groups.md).
- Policies: pure transforms → `NeverUpdating`; `WENumberFormattingFn` → `WeFormatCulture` only; city getters → per-field `City*` (no misc).
- Autosuggest / stub notes in [05](05-formula-to-groups.md) “Autosuggest notes”.

---

### FNMAP-03 — Subject Refresh + domain binding — board **[0136]**

| | |
|--|--|
| **Depends** | FNMAP-01 [0134] recommended; PSL-05 [0130]; design locked in [03](03-entity-refresh-api.md) |
| **Scope** | Product: `WEUpdateGroupSystem` + `UpdateGroupBridge` + freeze-time domain buffer |
| **Refs** | [02](02-systemwide-vs-overridable.md), [03](03-entity-refresh-api.md), [06](06-research-gaps.md) §1 / §6 |

**Deliverables**

- Internal: `EnqueueExact(Entity subject, …)` / `EnqueueMask(Entity, …)` with `Subject = Null` = global.
- Bridge: matching `RefreshGroup(Entity, …)` overloads (Obsolete + reverse-patch pattern unchanged for existing APIs).
- Freeze-time `WEUpdateGroupDomain` (or equivalent) **B-lite** binders per feature (route, vehicle, building, company, road, named mesh).
- Unfreeze: entity condition matches only when domain row `Domain == Subject`.
- Allow multiple domain rows per layout / same GroupId different Domain ([06](06-research-gaps.md) §6).
- Optional spike before lock: buffer cost vs reverse index on a busy save ([06](06-research-gaps.md) §1).

**Blocks:** all `FNMAP-obs-0x10`…`0x15` ([0143]…[0148]).

---

## Systemwide observer tasks (`FNMAP-obs-0x0*`)

### FNMAP-obs-0x00 — Effects (feature `0x06`) + NeverUpdating (`0x00`) — board **[0137]**

| | |
|--|--|
| **Depends** | FNMAP-01 [0134]; FNMAP-03 **not** required |
| **Scope** | G — mostly verification |
| **Refs** | [feature-0x06-effects.md](07-observer-placement/feature-0x06-effects.md) |

**Deliverables**

- Confirm existing `WEDayNightEffectObserverSystem` (interval **128**, after `LightingSystem` PreCulling; id `DayNightEffect` = `0x00000601`).
- Feature `0x00` reserved for `NeverUpdating` only (no Effects events).
- Playtest day↔night / load; **no** photo-mode case required.
- No `EnqueueExact(0)` / `ByMask(0,…)`; reserve future Effects events under `0x06` as `0x02+` in catalog only.

---

### FNMAP-obs-0x01 — Calendar — board **[0138]**

| | |
|--|--|
| **Depends** | FNMAP-01 [0134]; FNMAP-02 [0135] for `WECalendarFn` |
| **Scope** | G |
| **Refs** | [feature-0x01-calendar.md](07-observer-placement/feature-0x01-calendar.md) |

**Deliverables**

- Poll observer: interval **64**, GameSimulation only; date via `GetCurrentDateTime()`; enqueue on minute-band / date change.
- Product goal: frozen minute-band clock is intentional.
- Culture reformat stays on `WeFormatCulture` (`FNMAP-obs-0x02` [0139]), not Calendar.

---

### FNMAP-obs-0x02 — Locale / culture — board **[0139]**

| | |
|--|--|
| **Depends** | FNMAP-01 [0134]; FNMAP-02 [0135] for translate / format / name formulae |
| **Scope** | G — event + setter (no poll system) |
| **Refs** | [feature-0x02-locale-culture.md](07-observer-placement/feature-0x02-locale-culture.md) |

**Deliverables**

- `GameLocale`: direct `EnqueueExact` in `onActiveDictionaryChanged` (**always**, even if locale id unchanged).
- `WeFormatCulture`: dedupe enqueue in culture setter; enqueue on invalid-culture attempt (fallback en-US).
- **No** auto-sync FormatCulture ↔ game locale.
- Soft prerequisite for correct name unfreeze under locale switches (`FNMAP-obs-0x15` [0148]).

---

### FNMAP-obs-0x03 — City config + live stats — board **[0140]**

| | |
|--|--|
| **Depends** | FNMAP-01 [0134]; FNMAP-02 [0135] for city formulae |
| **Scope** | G |
| **Refs** | [feature-0x03-city.md](07-observer-placement/feature-0x03-city.md) |

**Deliverables**

- Live stats (`CityPopulation` / `CityMoney` / `CityXP`): edge-detect poll interval **64**.
- Config: **Harmony-only** on apply paths; **no** config safety poll.
- **No gameplay observer** for UnlockAll / UnlimitedMoney / Theme mid-session (groups remain for formulae / mod Refresh); LHT / CityName / disasters / unlock tiles → Harmony (+ mod Refresh).
- Preload `ApplyOptions`: **always** enqueue (even before city loaded).

---

### FNMAP-obs-0x04 — Loaded mods / module cache — board **[0141]**

| | |
|--|--|
| **Depends** | FNMAP-01 [0134]; FNMAP-02 [0135] for `WEModuleFn` |
| **Scope** | G — Paradox event extend |
| **Refs** | [feature-0x04-module.md](07-observer-placement/feature-0x04-module.md) |

**Deliverables**

- Bootstrap `reloadAssetsWeStuff`: **clear + EnqueueExact** (`ClearModuleStates()`).
- Paradox `onAfterActivePlaysetOrModStatusChanged` only (document mod Refresh elsewhere).
- Fix OnDispose unsubscribe.
- No FNMAP-03.

---

### FNMAP-obs-0x05 — Simulation frame — board **[0142]**

| | |
|--|--|
| **Depends** | FNMAP-01 [0134]; FNMAP-02 [0135] for dynamic destination (and any live-sim helpers) |
| **Scope** | G |
| **Refs** | [feature-0x05-simulation.md](07-observer-placement/feature-0x05-simulation.md) |

**Deliverables**

- Observer enqueue `SimulationFrame` at interval **32** (forbid `1`).
- Explicit early-out when `selectedSpeed == 0`.
- GameSimulation only (no EditorSimulation).
- Soft couple: dynamic destination also uses entity groups from `FNMAP-obs-0x11` [0144].

---

## Entity observer tasks (`FNMAP-obs-0x1*`)

All hard-depend on **FNMAP-03 [0136]**. Prefer FNMAP-01/02 landed first so ids and annotations exist.

### FNMAP-obs-0x10 — Route — board **[0143]**

| | |
|--|--|
| **Depends** | FNMAP-03 [0136]; FNMAP-01/02 [0134]/[0135] |
| **Scope** | E |
| **Refs** | [feature-0x10-route.md](07-observer-placement/feature-0x10-route.md) |

**Deliverables**

- `RouteNumber`: Created-after-InitializeSystem only; mod renumber → `RefreshGroup`.
- `RouteDestination` / blinds: topology observer + mod Refresh for custom blinds.
- `RouteColor`: `ColorUpdated` event drain (interval **1** special); ship even without formula today.
- Optional: also Refresh `VehicleAssignedLine` on route Created/renumber.
- Soft: overlaps `FNMAP-obs-0x11` / names via `0x15`.

---

### FNMAP-obs-0x11 — Vehicle — board **[0144]**

| | |
|--|--|
| **Depends** | FNMAP-03 [0136]; FNMAP-01/02; soft `FNMAP-obs-0x05` [0142], `0x10` [0143] |
| **Scope** | E |
| **Refs** | [feature-0x11-vehicle.md](07-observer-placement/feature-0x11-vehicle.md) |

**Deliverables**

- `VehicleTarget`: **Harmony on transport AI / SetTarget** primary; side-cache poll deferred unless playtest misses.
- `VehicleIdentity`: **mod Refresh only** — no first-party observer.
- `VehicleAssignedLine`: fire with Target when Target→route resolves (Refresh **route** domain).
- No extra Harmony layer beyond primary SetTarget hook.
- Consist Created/teardown: interval **1** special if tag-based.

---

### FNMAP-obs-0x12 — Building — board **[0145]**

| | |
|--|--|
| **Depends** | FNMAP-03 [0136]; FNMAP-01/02 |
| **Scope** | E |
| **Refs** | [feature-0x12-building.md](07-observer-placement/feature-0x12-building.md) |

**Deliverables**

- Event drains: `RoadConnectionUpdated` + `RentersUpdated` (interval **1**); phase **`UpdateAfter` RoadConnectionSystem**.
- Aggregate → `BuildingAddress` fan-out: **duplicate** in this task (not shared helper with `0x14`).
- No curve-only poll (vanilla doesn’t; mods Refresh).
- Accept tourist/hotel renter gap.

---

### FNMAP-obs-0x13 — Company / trade cost — board **[0146]**

| | |
|--|--|
| **Depends** | FNMAP-03 [0136]; FNMAP-01/02 |
| **Scope** | E |
| **Refs** | [feature-0x13-company.md](07-observer-placement/feature-0x13-company.md) |

**Deliverables**

- ChangeFilter on `TradeCost` at interval **16**; phase **late EndFrame** after economy Burst.
- Include **all** TradeCost holders (OC + city) in query.
- Prefer domain-intersect at unfreeze; **fallback:** 128-frame GLOBAL unfreeze if gate too complex.
- Verify ChangeVersion on buffer Clear; no poll unless gap.
- Defer resource-keyed builtins (Refresh-on-Add documented only).

---

### FNMAP-obs-0x14 — Road / net — board **[0147]**

| | |
|--|--|
| **Depends** | FNMAP-03 [0136]; FNMAP-01/02 |
| **Scope** | E (+ inline WE hooks) |
| **Refs** | [feature-0x14-road-net.md](07-observer-placement/feature-0x14-road-net.md) |

**Deliverables**

- `RoadNodeExtraData`: enqueue on **ModEnd rebuild + 2B erase**.
- `RoadAggregation`: ECS `UpdateAfter AggregateSystem` (interval **1**); expand aggregate-entity Updated → member edges; Harmony only if playtest misses.
- `AttachedParentNet`: Mod3 after CompositionSelectSystem **+** Mod4 GeometrySystem follow-up; LHT stays on city/global path.
- Building address fan-out remains in `0x12` (duplicate).

---

### FNMAP-obs-0x15 — Named entity / mesh color — board **[0148]**

| | |
|--|--|
| **Depends** | FNMAP-03 [0136]; FNMAP-01/02; soft **FNMAP-obs-0x02 [0139]** |
| **Scope** | E |
| **Refs** | [feature-0x15-named-mesh.md](07-observer-placement/feature-0x15-named-mesh.md) |

**Deliverables**

- `EntityDisplayName`: Harmony postfix `NameSystem.SetCustomName` → entity Refresh; locale via `0x02`.
- `MeshColorChannels`: observer after `MeshColorSystem` (confirm phase via kcs2m at implement); interval **1** special if tag-based.
- Refresh entity when **any** `MeshColor` buffer index changes.
- Off-geometry `GetEntityName`: rely on FNMAP-03 domain rows only (no extra binder tests in v1).

---

## Optional / deferred follow-ups (not first-wave tasks)

| Item | Source | Notes |
|------|--------|-------|
| Domain buffer cost spike | [06](06-research-gaps.md) §1 | May fold into FNMAP-03 or a spike task |
| RouteColor formula | [06](06-research-gaps.md) §4 | Observer ships in `0x10`; formula later |
| Resource-keyed TradeCost getters | `0x13` settled | Backlog after v1 |
| VehicleTarget side-cache poll | `0x11` settled | Only if Harmony misses |
| Company 128 GLOBAL safety unfreeze | `0x13` settled | Only if domain gate too hard |
| Refresh stale `02_BuiltinFunctionsReference.md` | [06](06-research-gaps.md) §12 | Docs chore, not FNMAP |
| Future Effects events `0x06` / `0x02+` | `0x06` settled (DayNight); `0x00` = NeverUpdating only | Catalog reserve only |

---

## Count summary

| Tier | Task ids | Board | Count |
|------|----------|-------|-------|
| Foundation | FNMAP-01, 02, 03 | [0134]–[0136] | 3 |
| Global observers | FNMAP-obs-0x00 … 0x05 | [0137]–[0142] | 6 |
| Entity observers | FNMAP-obs-0x10 … 0x15 | [0143]–[0148] | 6 |
| **Total first-wave** | | | **15** |

Plus optional deferred items above (create only if needed after playtest / spike).

---

## Explicitly out of scope for this inventory

- Pulling tasks into a sprint (discuss next).
- Product code in this pack.
- Reopening PSL-01…08 DoD.

---

## Acceptance before sprint pull

Reviewers confirm:

1. Fifteen first-wave ids and dependency sketch are enough granularity (merge/split OK later).
2. Settled observer decisions in [07](07-observer-placement/00-README.md) match intended DoD.
3. FNMAP-03 [0136] remains the hard gate for all entity observers.
4. Sprint strategy (which subset, order, parallel tracks) is a **separate** discussion.
