# PSL builtin update-group mapping

*Research pack. Docs only — no product code, no Kanban tasks created here.*

## Purpose

Map every Write Everywhere `[WEFormula]` builtin to one or more PSL update-group ids, lock a WE-local **feature/event** id layout, separate **global** vs **entity-bounded** thaw, and sketch **entity-scoped Refresh** APIs for internal use and the bridge.

## Relation to prior packs

| Pack | Role |
|------|------|
| [`2026091518_pseudo-static-layout`](../2026091518_pseudo-static-layout/00-README.md) | Settled PSL v1: buffer, Frozen, mask thaw, namespaces, VUIO, builtins stub (`NeverUpdating`, `DayNightEffect`) |
| This pack | Expand builtin annotations + id layout + entity Refresh design |

Does **not** reopen PSL-01…08 product DoD. Consumes PSL-07 annotation shape (`WEFormulaAttribute.RequiredUpdateGroups`) and PSL-05 bridge thaw.

## Locked decisions (from planning)

| Topic | Decision |
|-------|----------|
| Deliverable | RefsLibrary markdown only |
| Future board | One epic **`psl-fnmap`**, several tasks → **backlog** after review (no new sprint yet) |
| Local id layout | Bits **15..8** = feature family; bits **7..0** = event; family mask **`0xFFFFFF00`** |
| Entity thaw subject | **Domain entity the formula reads** (route, vehicle, building, …), not necessarily the layout WE node |

## Pack index

| Doc | Contents |
|-----|----------|
| [01-id-layout-feature-event.md](01-id-layout-feature-event.md) | Bit layout, family masks, `0`/`1` migration, free-form hex collision |
| [02-global-vs-entity-bounded.md](02-global-vs-entity-bounded.md) | Global vs entity-bounded taxonomy; when to use which Refresh |
| [03-entity-refresh-api.md](03-entity-refresh-api.md) | Proposed internal + bridge signatures; domain-entity filter |
| [04-group-catalog.md](04-group-catalog.md) | Proposed groups: id, scope, domain entity, observer hooks |
| [05-formula-to-groups.md](05-formula-to-groups.md) | Every builtin method ↔ groups (many-to-many) |
| [06-research-gaps.md](06-research-gaps.md) | Open spikes; why work may split across tasks |
| [07-observer-placement/](07-observer-placement/00-README.md) | **Where** each feature’s Refresh hooks live (one doc per feature; code sketches) |
| [08-task-inventory.md](08-task-inventory.md) | Proposed `psl-fnmap` task list — **board [0134]–[0148]** on backlog; sprint TBD |

## Non-goals

- Creating Kanban tasks / epics / sprints
- Changing `WEBuiltinUpdateGroups`, annotations, observers, or bridge code
- Shipping i18n locale strings (catalog lists keys only)

## Suggested future board slices (`psl-fnmap`)

Full inventory (deliverables, deps, settled observer DoD): **[08-task-inventory.md](08-task-inventory.md)**.

Non-binding catalog for a later backlog pass:

| Slice | Title (sketch) | Consumes |
|-------|----------------|----------|
| FNMAP-01 | Lock id layout + expand `WEBuiltinUpdateGroups` + `*_entries.txt` locale keys | [01](01-id-layout-feature-event.md), [04](04-group-catalog.md) |
| FNMAP-02 | Annotate `RequiredUpdateGroups` on all builtins from [05](05-formula-to-groups.md) | [05](05-formula-to-groups.md) |
| FNMAP-03 | Entity-scoped Refresh (system + bridge) + domain-entity filter / binding | [02](02-global-vs-entity-bounded.md), [03](03-entity-refresh-api.md) |
| FNMAP-obs-0x00 … 0x05 | One task per **global** feature observer wiring | [07](07-observer-placement/00-README.md) matching doc |
| FNMAP-obs-0x10 … 0x15 | One task per **entity** feature observer wiring (after FNMAP-03) | [07](07-observer-placement/00-README.md) matching doc |

Prefer **one backlog task per feature doc** under `07-observer-placement/` rather than a single FNMAP-04/05 mega-task. User may merge/split; create via Kanban only when requested. Sprint strategy TBD.

~~FNMAP-04 / FNMAP-05~~ superseded by per-feature `FNMAP-obs-*` slices above.

## Source of truth

- Product formulae: `BelzontWE/BuiltinFn/*.cs` (`[WEBuiltinFunction]` + `[WEFormula]`)
- Current builtins enum: `BelzontWE/Systems/WEBuiltinUpdateGroups.cs`
- Thaw: `WEUpdateGroupSystem`, `UpdateGroupBridge`
- Stale catalog (do not treat as authoritative): `2026033023_CodeStructureAnalysis/02_Formulaes/02_BuiltinFunctionsReference.md`

## MCP / sources used

- In-repo C#: all `BuiltinFn` classes; `WEUpdateGroupSystem`; `WETextDataMesh.GetTargetEntityEffective`
- kcs2m: `LocalizationManager.onActiveDictionaryChanged`; `CityConfigurationSystem.leftHandTraffic` (often fixed in vanilla — still a formula group; mods may Refresh)
