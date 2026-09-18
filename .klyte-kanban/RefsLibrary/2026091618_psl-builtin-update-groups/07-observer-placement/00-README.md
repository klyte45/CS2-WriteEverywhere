# Observer / Refresh placement research

*Part of pack `2026091618_psl-builtin-update-groups`. Docs only — no product code, no Kanban tasks created here.*

## Purpose

For each **feature family** in [04-group-catalog.md](../04-group-catalog.md), recommend **where** WE should detect domain changes and call `WEUpdateGroupSystem` / future entity Refresh (system update phase, vanilla event, Harmony postfix, existing WE hook). Include concrete code sketches.

## Convention

| Doc | Feature |
|-----|---------|
| [feature-0x00-effects.md](feature-0x00-effects.md) | Effects (+ note NeverUpdating: no observer) |
| [feature-0x01-calendar.md](feature-0x01-calendar.md) | Calendar |
| [feature-0x02-locale-culture.md](feature-0x02-locale-culture.md) | Locale / culture |
| [feature-0x03-city.md](feature-0x03-city.md) | City config + live stats |
| [feature-0x04-module.md](feature-0x04-module.md) | Loaded mods |
| [feature-0x05-simulation.md](feature-0x05-simulation.md) | Simulation frame tick |
| [feature-0x10-route.md](feature-0x10-route.md) | Route (**mixed** G/E) |
| [feature-0x11-vehicle.md](feature-0x11-vehicle.md) | Vehicle (E — signal on vehicle) |
| [feature-0x12-building.md](feature-0x12-building.md) | Building (**mixed** — Address G, MainRenter E) |
| [feature-0x13-company.md](feature-0x13-company.md) | Company / trade cost (prefer **SimulationFrame**) |
| [feature-0x14-road-net.md](feature-0x14-road-net.md) | Road / net (E) |
| [feature-0x15-named-mesh.md](feature-0x15-named-mesh.md) | Named entity / mesh color (E) |

## Status

Research complete — feature docs filled. **Scope lock (2026-09-17):** E = signal on subject entity; derivative → G — canonical table in [02-global-vs-entity-bounded.md](../02-global-vs-entity-bounded.md). Product `IsEntityScoped` / annotations may still lag docs until cleanup.

## Update interval policy (locked for implement)

Vanilla `GameSystemBase.GetUpdateInterval` defaults to **`1`** (every sim/phase tick). `UpdateSystem` requires a **power of 2**.

| Rule | Detail |
|------|--------|
| **Default** | Every WE **observer `GameSystemBase`** must override `GetUpdateInterval` to a **power of 2 ≥ 2**. Never ship the default `1` for poll / edge-detect / ChangeFilter / dirty-flag drains. |
| **Special case `1`** | Allowed **only** when the system must drain **one-frame** tags (`Created`, `Updated`, `Event`, `BatchesUpdated`, …) that vanilla clears before the next band. Document why. Always **early-out** when the query is empty. |
| **No system** | Discrete C# events / Harmony / setters that call `EnqueueExact` immediately — no `GetUpdateInterval` (not an observer system). |
| **Enqueue vs poll** | Interval is how often we *check*; still enqueue **only on change** (except `SimulationFrame`, which is the tick itself). |

### Locked defaults by feature

| Feature | Observer | Interval | Why |
|---------|----------|----------|-----|
| `0x00` | DayNightEffect | **128** | Night threshold flips slowly |
| `0x01` | Calendar | **64** | Minute/date buckets |
| `0x02` | GameLocale | **N/A** — direct event enqueue | Locale changes are rare |
| `0x02` | WeFormatCulture | **N/A** (setter hook) | |
| `0x03` | Live stats (pop/money/XP) | **64** | Live but display-tolerant |
| `0x03` | City config (`UnlockAll`, money, theme, LHT, …) | **N/A** — Harmony + mod Refresh | No mid-session gameplay observer for static config |
| `0x04` | LoadedMods | **N/A** (Paradox event) | |
| `0x05` | SimulationFrame | **32** | The band *is* the product; **forbid `1`** |
| `0x10` | Route Created / ColorUpdated / topology | **1** (special) | One-frame `Created`/`Event`/`Updated` |
| `0x11` | VehicleTarget | **N/A** (Harmony on transport AI SetTarget) | Side-cache poll deferred |
| `0x11` | VehicleIdentity | **N/A** — mod Refresh only | |
| `0x11` | Consist Created/teardown | **1** (special) if tag-based | One-frame tags |
| `0x12` | Building event drain | **1** (special) | `Event` lifetime |
| `0x13` | CompanyTradeCost ChangeFilter | **16** | Matches economy writer cadence; **EndFrame** phase |
| `0x13` | Company domain gate fallback | **128** (optional GLOBAL) | Only if domain-intersect at thaw is too complex |
| `0x14` | Agg / parent Updated queries | **1** (special) | One-frame `Updated`/`Created` |
| `0x14` | RoadNodeExtraData | **N/A** (inline ModEnd rebuild + 2B erase) | |
| `0x15` | MeshColor Updated/Event | **1** (special) | One-frame tags |
| `0x15` | EntityDisplayName | **N/A** (Harmony) | |

Per-doc sections must match this table.

## Future board (non-binding)

**Created on backlog** under epic `psl-fnmap`: [0134]–[0148] — see [08-task-inventory.md](../08-task-inventory.md). Sprint strategy TBD. Entity features need FNMAP-03 [0136] first.

## Shared references

- Thaw drain: `BelzontWE/Systems/WEUpdateGroupSystem.cs`
- Existing pattern: `BelzontWE/Systems/WEDayNightEffectObserverSystem.cs` + `WriteEverywhereCS2Mod` `UpdateAfter<…, LightingSystem>(PreCulling)`
- Bridge: `BelzontWE/Bridge/UpdateGroupBridge.cs`
- Entity API sketch: [03-entity-refresh-api.md](../03-entity-refresh-api.md)
