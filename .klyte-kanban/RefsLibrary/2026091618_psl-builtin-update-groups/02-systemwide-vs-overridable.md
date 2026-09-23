# Systemwide vs externally overridable (+ Refresh overloads)

> Formerly titled “Global vs entity-bounded.” **Do not** treat WE feature bands `0x0X` / `0x1X` as global vs entity — that naming was wrong. Bands describe **who owns Refresh**. City-wide vs subject is a separate **API overload** axis (mostly for overridable ids).

Distributed module reference: `_ReferenceDocs/PseudoStaticLayouts/` (same taxonomy).

## Band ownership (WE ns `0x0000`)

| Band | Features | Meaning | Module bridge Refresh |
|------|----------|---------|------------------------|
| **Systemwide** | `0x00`–`0x0F` → ids `0x00000XXX` | NeverUpdating (`0x00` only), calendar, locale, city, loaded-mods, simulation, Effects (`0x06`), (+ reserved). Driven only by WE observers / internal systems | **Blocked** (exact dropped; masks whose base is in-band rejected) |
| **Externally overridable** | `0x10`+ | Route, vehicle, building, company, road, name/mesh, … WE still observes vanilla; **modules may Refresh** when they write outside those paths | **Allowed** |

Kind is a **property of the catalog / feature band**, not a bit in the id. Do **not** assume whole-feature subject Refresh for `0x10`–`0x15` — see matrix below.

## Refresh overloads (API — not the band name)

| Overload | Meaning | Bridge / system call |
|----------|---------|----------------------|
| **City-wide** | Any Frozen WE node that lists the id unfreezes | `RefreshGroup` / `RefreshGroupByMask` (no Entity) |
| **Subject** | Only nodes whose layout owner (`WETextDataMain.TargetEntity`) equals `Subject` | `RefreshGroup(Entity subject, …)` / `RefreshGroupByMask(Entity subject, …)` — [03](03-entity-refresh-api.md) |

### When subject Refresh is appropriate (locked review 2026-09-17)

**Subject** = the layout’s domain owner would trigger **on itself** — the mutation is discoverable on that subject entity.

**City-wide instead** = the displayed value only moves because of a **derivative** signal (another entity, city-wide policy, hard-to-attribute graph, or city-scale buffer cost where per-entity observe is worse than a sim band).

### Subject-hook implementation policy (locked 2026-09-18; flex 2026-09-18)

Remaining subject-overload groups must **not** use city-wide ChangeFilter / fingerprint polls as the primary path.

Implement each as **one** of:

1. **Harmony** postfix/prefix on a **setter / mutate method** that already has the subject entity (or can recover it), then `EnqueueExact(subject, …)`; or
2. **Inline** `EnqueueExact` in **WE’s own code** at the moment the subjected component/buffer is written; or
3. **EntityQuery-bounded observer** — a `GameSystemBase` whose query is scoped to the signal (`Updated`/`Created`/`Deleted`/`Event` on the subject component/buffer). Empty-query early-out. Interval **1** only for one-frame tags. Prefer this when the write path is Burst (Harmony cannot see `VehicleUtils.SetTarget` / ECB from jobs).

| Id | Name | Preferred hook shape |
|----|------|----------------------|
| `0x1101` | `VehicleTarget` | EntityQuery `Target`+`Updated` + **`WEPreviousTarget`** (value filter) |
| `0x1103` | `VehicleConsist` | EntityQuery layout Created/Updated + **`WEPreviousLayoutHash`**; `Controller`+`Deleted` |
| `0x1104` | `VehicleAssignedLine` | EntityQuery `CurrentRoute` Created/Updated + **`WEPreviousCurrentRoute`** (incl. abandon) |
| `0x1202` | `BuildingMainRenter` | EntityQuery `Event`+`RentersUpdated` (`m_Property`); previous-renter only if Updated-noisy fallback |
| `0x1401` | `RoadNodeExtraData` | **Inline** in `WENodeExtraDataUpdater` rebuild + `WENodeExtraDataUpdater2B` erase |
| `0x1402` | `RoadAggregation` | EntityQuery after `AggregateSystem`; expand `AggregateElement` → member edges |
| `0x1403` | `AttachedParentNet` | EntityQuery Composition/Curve+Updated on parent edge; consider previous `Attached.m_Parent` if retarget-noisy |
| `0x1501` | `EntityDisplayName` | Harmony on `NameSystem.SetCustomName` (Controller remap) |
| `0x1502` | `MeshColorChannels` | EntityQuery after `MeshColorSystem` (Updated/BatchesUpdated + event fan-out) |

**Shipped:** `VehicleTarget` + `RouteDestination` share `WEVehicleTargetObserverSystem` (`WEPreviousTarget`). `VehicleAssignedLine` / `VehicleConsist` use `WEPreviousCurrentRoute` / `WEPreviousLayoutHash`.

**Not needed (signal already precise):** `Created`-only drains, `ColorUpdated` events, Deleted entity teardown, inline WE write paths.

## Overridable Refresh matrix (builtins `0x10`–`0x15`)

| Id | Name | Refresh overload | Domain subject (if subject) | Signal / notes |
|----|------|------------------|-----------------------------|----------------|
| `0x1001` | `RouteNumber` | City-wide | — | Rare Created / mod renumber; route graph too messy for subject |
| `0x1002` | `RouteWaypoints` | City-wide | — | Rare topology; ConnectedRoute / multi-hop not worth subject |
| `0x1003` | `RouteDestination` | Subject (+ city-wide on topology) | **Vehicle** (lead + composition cars) | `Target` on the vehicle; fan-out via `LayoutElement` (skip controller row) |
| `0x1004` | `RouteColor` | City-wide | — | `ColorUpdated` / rare recolor |
| `0x1101` | `VehicleTarget` | Subject | **Vehicle** | `Target` on the vehicle |
| `0x1102` | `VehicleIdentity` | City-wide | — | Never changes individually; mod Refresh → city-wide `RefreshGroup(VehicleIdentity)` |
| `0x1103` | `VehicleConsist` | Subject | **Controller** lead | `LayoutElement` / consist on lead |
| `0x1104` | `VehicleAssignedLine` | Subject | **Vehicle** (Controller lead) | **`CurrentRoute` mutation** on the vehicle (not Route entity) |
| `0x1201` | `BuildingAddress` | City-wide | — | Road / aggregate / numbering — **not** discoverable on the building itself |
| `0x1202` | `BuildingMainRenter` | Subject | **Building** | `Renter` buffer on the building |
| `0x1301` | `CompanyTradeCost` | City-wide | — | Own slow band (**`GetUpdateInterval` 1024**); keep the id — do **not** fold into `SimulationFrame` |
| `0x1401` | `RoadNodeExtraData` | Subject | **Net node** | WE node cache rebuild for that node |
| `0x1402` | `RoadAggregation` | Subject | **Edge / net** | `Aggregated` on that entity |
| `0x1403` | `AttachedParentNet` | Subject | **Parent edge** | Curve / composition / attach on that net; LHT stays systemwide `CityLeftHandTraffic` |
| `0x1501` | `EntityDisplayName` | Subject | **Named entity** | `SetCustomName` on that entity; locale → systemwide `GameLocale` |
| `0x1502` | `MeshColorChannels` | Subject | **Meshed entity** | `MeshColor` / custom color on that entity |

\*Trade costs use dedicated city-wide `CompanyTradeCost` at interval **1024**, not `SimulationFrame`.

### Subject-overload shortlist

`RouteDestination` (vehicle), `VehicleTarget`, `VehicleConsist`, `VehicleAssignedLine`, `BuildingMainRenter`, `RoadNodeExtraData`, `RoadAggregation`, `AttachedParentNet`, `EntityDisplayName`, `MeshColorChannels`.

### Prefer city-wide among overridable (derivative / rare / expensive)

`RouteNumber`, `RouteWaypoints`, `RouteColor`, `BuildingAddress`, `CompanyTradeCost` (slow band), `VehicleIdentity`.

## When to use which

| Situation | Use |
|-----------|-----|
| Night light toggles | Systemwide `DayNightEffect` (WE observer; modules blocked) |
| Player changes UI locale / WE FormatCulture | Systemwide LocaleCulture events |
| Transport line renumbered / recolored / topology | Overridable city-wide `RouteNumber` / `RouteColor` / `RouteWaypoints` |
| Vehicle `Target` / `CurrentRoute` / consist | Overridable subject `VehicleTarget` / `VehicleAssignedLine` / `VehicleConsist` + **subject = vehicle (lead)** |
| Dynamic destination while simulating | Subject `VehicleTarget` / `RouteDestination` **plus** systemwide `SimulationFrame` (WE only) |
| Building house number / road name from agg | City-wide `BuildingAddress` (derivative) |
| Building main renter slot | Subject `BuildingMainRenter` + **subject = building** |
| Trade costs live display | City-wide `CompanyTradeCost` observer (**interval 1024**) |
| Author edits layout vars / instance count | **No RefreshGroup** — editor dirty / ForceReload / natural re-eval |

## Subject vs layout owner

Formula evaluation typically receives a **geometry / target** entity (`WETextDataMain.TargetEntity` / `GetTargetEntityEffective`).

Subject Refresh passes the **signal-bearing** entity. Unfreeze does **not** re-resolve a separate domain — it compares `Subject` to `layout.TargetEntity` exactly. Consist propagation (e.g. `RouteDestination`) enqueues the lead **and** each other `LayoutElement` car (skip the controller entry).

| Formula class | Typical layout owner | Enqueue for subject overload |
|---------------|----------------------|------------------------------|
| `WEVehicleFn` Target / identity / assigned line | Vehicle (or car) | That vehicle; consist / `CurrentRoute` → fan-out lead + cars when required |
| `WERouteFn` destination helpers | Vehicle (layout on vehicle) | **Vehicle** for `RouteDestination` (lead + `LayoutElement` cars); topology → city-wide |
| `WERouteFn.GetTransportLineNumber` | (any) | City-wide `RouteNumber` |
| `WEBuildingFn` address | Building | City-wide `BuildingAddress` |
| `WEBuildingFn` main renter | Building | **Building** |
| `WERenterFn` trade cost | Company / building | City-wide `CompanyTradeCost` (band 1024) |
| `WERoadFn.*` | Prop / net | Node / edge / aggregate — see [04](04-group-catalog.md) |
| `WEUtitlitiesFn.GetEntityName` | Named entity | That entity |
| Systemwide (`WECalendarFn`, `WEEffectsFn`, …) | Often ignored | N/A — WE observers only |

**Many-to-many:** one formula can list both a city-wide and a subject group. Callers fire the API that matches the change; over-unfreeze is acceptable, under-unfreeze is not.

## Calling the wrong overload

| Mistake | Result |
|---------|--------|
| City-wide Refresh for a true subject group | Every layout listing that group unfreezes city-wide (usually too broad) |
| Subject Refresh with wrong entity | No unfreeze (miss) |
| Subject Refresh for a city-wide-only catalog id | Subject ignored for those ids (unfreeze job treats them like city-wide) — prefer city-wide API |
| Module Refresh of systemwide (`0x0X`) id | Bridge drops / rejects |

**Rule:** Prefer the overload documented per id. Subject catalog groups → subject APIs with a subject that equals the layout’s **TargetEntity** (write-path / Harmony fan-out consist members when needed).

## UnfreezeAll / editor

- `UnfreezeAll` remains **city-wide** (every enabled Frozen).
- Editor selection bypass remains preview-only; does not replace subject Refresh.
- `propagateFormulaeFrozen` unchanged: inheritance is walk-bit, not membership.

## Summary matrix (families)

| Feature | Band | Primary Refresh |
|---------|------|-----------------|
| `0x00` NeverUpdating | **Systemwide** | Membership only; never enqueue; modules blocked |
| `0x01` Calendar | **Systemwide** | WE observers; modules blocked |
| `0x02` LocaleCulture | **Systemwide** | WE observers; modules blocked |
| `0x03` City | **Systemwide** | WE observers; modules blocked |
| `0x04` Module | **Systemwide** | WE observers; modules blocked |
| `0x05` Simulation | **Systemwide** | `SimulationFrame`; modules blocked |
| `0x06` Effects | **Systemwide** | Exact DayNight (`0x00000601`); modules blocked |
| `0x10` Route | **Overridable** | City-wide number / waypoints / color; subject vehicle for `RouteDestination` |
| `0x11` Vehicle | **Overridable** | Subject Target / Consist / AssignedLine; city-wide `VehicleIdentity` |
| `0x12` Building | **Overridable** | City-wide `BuildingAddress`; subject `BuildingMainRenter` |
| `0x13` Company | **Overridable** | City-wide `CompanyTradeCost` (**interval 1024**) |
| `0x14` RoadNet | **Overridable** | Subject (node / edge / parent net) |
| `0x15` NamedMesh | **Overridable** | Subject (named / meshed object) |
