# Global vs entity-bounded groups

## Definitions

| Kind | Meaning | Refresh API |
|------|---------|-------------|
| **Global (G)** | A domain change can affect **any** Frozen WE node that lists the group id, city-wide | `RefreshGroup` / `RefreshGroupByMask` (no Entity) |
| **Entity-bounded (E)** | The **signal lives on the subject entity itself** (component / buffer mutation on that entity). Only WE nodes whose **layout owner** (`WETextDataMain.TargetEntity`) equals `Subject` thaw | `RefreshGroup(Entity subject, …)` / `RefreshGroupByMask(Entity subject, …)` — [03](03-entity-refresh-api.md) |

### What counts as real E (locked review 2026-09-17)

**E** = the layout’s domain owner would trigger **on itself** — the mutation is discoverable on that subject entity.

**Not E (use G or another global band)** = the displayed value only moves because of a **derivative** signal (another entity, city-wide policy, hard-to-attribute graph, or city-scale buffer cost where per-entity observe is worse than a sim band).

### E implementation policy (locked 2026-09-18; flex 2026-09-18)

Remaining E groups must **not** use city-wide ChangeFilter / fingerprint polls as the primary path.

Implement each remaining E Refresh as **one** of:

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

Membership stays on the WE text node’s `WEUpdateGroup` buffer. Kind is a **property of the group id / catalog**, not a bit in the id. Feature bands `0x00`–`0x0F` are global by convention; `0x10`–`0x15` are **mixed** (see matrix below) — do **not** assume whole-feature E.

## Scope verdict table (builtins `0x10`–`0x15`)

| Id | Name | Scope | Domain subject (if E) | Signal / notes |
|----|------|-------|------------------------|----------------|
| `0x1001` | `RouteNumber` | **G** | — | Rare Created / mod renumber; route graph too messy for E |
| `0x1002` | `RouteWaypoints` | **G** | — | Rare topology; ConnectedRoute / multi-hop not worth E |
| `0x1003` | `RouteDestination` | **E** | **Vehicle** (lead + composition cars) | `Target` on the vehicle; fan-out via `LayoutElement` (skip controller row); topology may also **global**-enqueue |
| `0x1004` | `RouteColor` | **G** | — | `ColorUpdated` / rare recolor |
| `0x1101` | `VehicleTarget` | **E** | **Vehicle** | `Target` on the vehicle |
| `0x1102` | `VehicleIdentity` | **G** | — | Never changes individually; mod Refresh → global `RefreshGroup(VehicleIdentity)` |
| `0x1103` | `VehicleConsist` | **E** | **Controller** lead | `LayoutElement` / consist on lead |
| `0x1104` | `VehicleAssignedLine` | **E** | **Vehicle** (Controller lead) | **`CurrentRoute` mutation** on the vehicle (not Route entity) |
| `0x1201` | `BuildingAddress` | **G** | — | Road / aggregate / numbering — **not** discoverable on the building itself |
| `0x1202` | `BuildingMainRenter` | **E** | **Building** | `Renter` buffer on the building |
| `0x1301` | `CompanyTradeCost` | **G** | — | Own slow global band (**`GetUpdateInterval` 1024**); keep the id — do **not** fold into `SimulationFrame` |
| `0x1401` | `RoadNodeExtraData` | **E** | **Net node** | WE node cache rebuild for that node |
| `0x1402` | `RoadAggregation` | **E** | **Edge / net** | `Aggregated` on that entity |
| `0x1403` | `AttachedParentNet` | **E** | **Parent edge** | Curve / composition / attach on that net; LHT stays global `CityLeftHandTraffic` |
| `0x1501` | `EntityDisplayName` | **E** | **Named entity** | `SetCustomName` on that entity; locale → global `GameLocale` |
| `0x1502` | `MeshColorChannels` | **E** | **Meshed entity** | `MeshColor` / custom color on that entity |

\*Trade costs use dedicated global `CompanyTradeCost` at interval **1024**, not `SimulationFrame`.

### Real-E shortlist

`RouteDestination` (vehicle), `VehicleTarget`, `VehicleConsist`, `VehicleAssignedLine`, `BuildingMainRenter`, `RoadNodeExtraData`, `RoadAggregation`, `AttachedParentNet`, `EntityDisplayName`, `MeshColorChannels`.

### Mis-scoped under old “whole feature E” (fix to G)

`RouteNumber`, `RouteWaypoints`, `RouteColor`, `BuildingAddress`, `CompanyTradeCost` (global slow band), `VehicleIdentity`.

## When to use which

| Situation | Use |
|-----------|-----|
| Night light toggles | Global `DayNightEffect` |
| Player changes UI locale / WE FormatCulture | Global LocaleCulture events |
| Transport line renumbered / recolored / topology | Global `RouteNumber` / `RouteColor` / `RouteWaypoints` |
| Vehicle `Target` / `CurrentRoute` / consist | Entity `VehicleTarget` / `VehicleAssignedLine` / `VehicleConsist` + **subject = vehicle (lead)** |
| Dynamic destination while simulating | Entity `VehicleTarget` / `RouteDestination` **plus** global `SimulationFrame` |
| Building house number / road name from agg | Global `BuildingAddress` (derivative) |
| Building main renter slot | Entity `BuildingMainRenter` + **subject = building** |
| Trade costs live display | Global `CompanyTradeCost` observer (**interval 1024**) |
| Author edits layout vars / instance count | **No RefreshGroup** — editor dirty / ForceReload / natural re-eval |

## Subject vs layout owner

Formula evaluation typically receives a **geometry / target** entity (`WETextDataMain.TargetEntity` / `GetTargetEntityEffective`).

Entity-bounded Refresh passes the **signal-bearing** subject. Thaw does **not** re-resolve a separate domain — it compares `Subject` to `layout.TargetEntity` exactly. Consist propagation (e.g. `RouteDestination`) enqueues the lead **and** each other `LayoutElement` car (skip the controller entry).

| Formula class | Typical layout owner | Enqueue subject for E |
|---------------|----------------------|------------------------|
| `WEVehicleFn` Target / identity / assigned line | Vehicle (or car) | That vehicle; consist / `CurrentRoute` → fan-out lead + cars when required |
| `WERouteFn` destination helpers | Vehicle (layout on vehicle) | **Vehicle** for `RouteDestination` (lead + `LayoutElement` cars); topology → **G** |
| `WERouteFn.GetTransportLineNumber` | (any) | **G** `RouteNumber` (no entity subject) |
| `WEBuildingFn` address | Building | **G** `BuildingAddress` |
| `WEBuildingFn` main renter | Building | **Building** |
| `WERenterFn` trade cost | Company / building | **G** `CompanyTradeCost` (band 1024) |
| `WERoadFn.*` | Prop / net | Node / edge / aggregate — see [04](04-group-catalog.md) |
| `WEUtitlitiesFn.GetEntityName` | Named entity | That entity |
| Globals (`WECalendarFn`, `WEEffectsFn`, …) | Often ignored | N/A — use global Refresh |

**Many-to-many:** one formula can list both a G and an E group. Callers fire the API that matches the change; over-thaw is acceptable, under-thaw is not.

## Calling the wrong overload

| Mistake | Result |
|---------|--------|
| Global Refresh for a true E group | Every layout listing that group thaws city-wide (usually too broad) |
| Entity Refresh with wrong subject | No thaw (miss) |
| Entity Refresh for a Global-only group id | Subject ignored for G ids (thaw job treats catalog-G like global) — prefer global API |

**Rule:** Global catalog groups → global APIs. Entity-bounded catalog groups → entity APIs with a subject that equals the layout’s **TargetEntity** (write-path / Harmony fan-out consist members when needed — not ECS observers for remaining E).

## UnfreezeAll / editor

- `UnfreezeAll` remains **global** (every enabled Frozen).
- Editor selection bypass remains preview-only; does not replace entity Refresh.
- `propagateFormulaeFrozen` unchanged: inheritance is walk-bit, not membership.

## Summary matrix (families)

| Feature | Scope | Primary Refresh |
|---------|-------|-----------------|
| `0x00` Effects (+ NeverUpdating) | G | Global exact (never family-mask feature 0) |
| `0x01` Calendar | G | Global |
| `0x02` LocaleCulture | G | Global |
| `0x03` City | G | Global (per-field city config / stats) |
| `0x04` Module | G | Global |
| `0x05` Simulation | G | Global (`SimulationFrame`) |
| `0x10` Route | **Mixed** | G for number / waypoints / color; E vehicle for `RouteDestination` |
| `0x11` Vehicle | **Mixed** | E for Target / Consist / AssignedLine; **G** `VehicleIdentity` |
| `0x12` Building | **Mixed** | G `BuildingAddress`; E `BuildingMainRenter` |
| `0x13` Company | **G** | Global `CompanyTradeCost` (**interval 1024**) |
| `0x14` RoadNet | **E** | Entity (node / edge / parent net) |
| `0x15` NamedMesh | **E** | Entity (named / meshed object) |
