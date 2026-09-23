# Observer / Refresh placement research

*Part of pack `2026091618_psl-builtin-update-groups`. Docs only — no product code, no Kanban tasks created here.*

## Purpose

For each **feature family** in [04-group-catalog.md](../04-group-catalog.md), recommend **where** WE should detect domain changes and call `WEUpdateGroupSystem` / future entity Refresh (system update phase, vanilla event, Harmony postfix, existing WE hook). Include concrete code sketches.

## Convention

| Doc | Feature |
|-----|---------|
| [feature-0x06-effects.md](feature-0x06-effects.md) | Effects — **systemwide** (feature `0x06`; NeverUpdating on `0x00`) |
| [feature-0x01-calendar.md](feature-0x01-calendar.md) | Calendar — **systemwide** |
| [feature-0x02-locale-culture.md](feature-0x02-locale-culture.md) | Locale / culture — **systemwide** |
| [feature-0x03-city.md](feature-0x03-city.md) | City config + live stats — **systemwide** |
| [feature-0x04-module.md](feature-0x04-module.md) | Loaded mods — **systemwide** |
| [feature-0x05-simulation.md](feature-0x05-simulation.md) | Simulation frame tick — **systemwide** |
| [feature-0x10-route.md](feature-0x10-route.md) | Route — **overridable** (mixed city-wide / subject) |
| [feature-0x11-vehicle.md](feature-0x11-vehicle.md) | Vehicle — **overridable** (mostly subject) |
| [feature-0x12-building.md](feature-0x12-building.md) | Building — **overridable** (Address city-wide, MainRenter subject) |
| [feature-0x13-company.md](feature-0x13-company.md) | Company / trade cost — **overridable** city-wide band **1024** |
| [feature-0x14-road-net.md](feature-0x14-road-net.md) | Road / net — **overridable** (subject) |
| [feature-0x15-named-mesh.md](feature-0x15-named-mesh.md) | Named entity / mesh color — **overridable** (subject) |

## Status

Research complete — feature docs filled. **Band lock:** `0x0X` = systemwide; `0x1X`+ = externally overridable. **Refresh overload lock (2026-09-17):** subject only when signal lives on subject entity; derivative → city-wide — canonical table in [02-systemwide-vs-overridable.md](../02-systemwide-vs-overridable.md).

**Subject-hook lock (2026-09-18; flex):** Harmony / inline write-path **or EntityQuery-bounded observer** (no city-wide ChangeFilter). See [02 § Subject-hook implementation policy](../02-systemwide-vs-overridable.md#subject-hook-implementation-policy-locked-2026-09-18-flex-2026-09-18).

## Update interval policy (locked for implement)

Vanilla `GameSystemBase.GetUpdateInterval` defaults to **`1`** (every sim/phase tick). `UpdateSystem` requires a **power of 2**.

| Rule | Detail |
|------|--------|
| **Default (systemwide / city-wide observers)** | Every WE observer `GameSystemBase` that polls must override `GetUpdateInterval` to a **power of 2 ≥ 2**. Never ship the default `1` for poll / edge-detect / ChangeFilter / dirty-flag drains. |
| **Special case `1`** | Allowed when draining **one-frame** tags (`Created`, `Updated`, `Event`, …) — city-wide or EntityQuery-bounded subject observers. Document why. Always **early-out** when the query is empty. |
| **Subject — preferred** | Harmony / inline when easy; **EntityQuery observer** when writes are Burst. |
| **Enqueue vs poll** | Interval is how often we *check*; still enqueue **only on change** (except `SimulationFrame`, which is the tick itself). |

### Locked defaults by feature

| Feature | Hook | Interval | Why |
|---------|------|----------|-----|
| x00 | NeverUpdating | **N/A** | Membership only — no observer |
| x06 | DayNightEffect | **128** | Night threshold flips slowly — **systemwide** |
| `0x01` | Calendar | **64** | Minute/date buckets — **systemwide** |
| `0x02` | GameLocale | **N/A** — direct event enqueue | Locale changes are rare — **systemwide** |
| `0x02` | WeFormatCulture | **N/A** (setter hook) | **systemwide** |
| `0x03` | Live stats (pop/money/XP) | **64** | Live but display-tolerant — **systemwide** |
| `0x03` | City config (`UnlockAll`, money, theme, LHT, …) | **N/A** — Harmony (modules blocked at bridge) | **systemwide** |
| `0x04` | LoadedMods | **N/A** (Paradox event) | **systemwide** |
| `0x05` | SimulationFrame | **32** | The band *is* the product; **forbid `1`** — **systemwide** |
| `0x10` | Route Created / ColorUpdated / topology | **1** (special, city-wide) | One-frame tags — **overridable** |
| `0x10` | RouteDestination | **1** (EntityQuery + LayoutElement fan-out) | Target Updated — subject |
| `0x11` | VehicleTarget / Consist / AssignedLine | **1** (EntityQuery) or **N/A** (Harmony) | Burst writes → prefer EntityQuery |
| `0x11` | VehicleIdentity | **N/A** — mod city-wide Refresh | overridable |
| `0x12` | BuildingAddress | **1** (special, city-wide) — RoadConnectionUpdated + Aggregate→ConnectedBuilding | One-frame tags |
| `0x12` | BuildingMainRenter | **1** (EntityQuery `RentersUpdated`) | subject |
| `0x13` | CompanyTradeCost | **1024** | Dedicated city-wide band — **overridable** |
| `0x14` | RoadNodeExtraData | **N/A** — inline ModEnd rebuild + 2B erase | Owned write path |
| `0x14` | RoadAggregation / AttachedParentNet | EntityQuery / Harmony | subject |
| `0x15` | EntityDisplayName | **N/A** — Harmony `SetCustomName` | Prefer Harmony |
| `0x15` | MeshColorChannels | EntityQuery / Harmony at writer | subject |

Per-doc sections must match this table.

## Future board (non-binding)

**Created on backlog** under epic `psl-fnmap`: [0134]–[0148] — see [08-task-inventory.md](../08-task-inventory.md). Sprint strategy TBD. Entity features need FNMAP-03 [0136] first.

## Shared references

- Unfreeze drain: `BelzontWE/Systems/WEUpdateGroupSystem.cs`
- Existing pattern: `BelzontWE/Systems/WEDayNightEffectObserverSystem.cs` + `WriteEverywhereCS2Mod` `UpdateAfter<…, LightingSystem>(PreCulling)`
- Bridge: `BelzontWE/Bridge/UpdateGroupBridge.cs`
- Entity API sketch: [03-entity-refresh-api.md](../03-entity-refresh-api.md)
