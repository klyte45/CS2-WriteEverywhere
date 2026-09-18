# Feature `0x10` — Route (entity-bounded) observer placement

*Part of pack `2026091618_psl-builtin-update-groups` → [07-observer-placement](00-README.md). Board: **`FNMAP-obs-0x10`** ([0143]).*

**Implemented (2026-09-17):** `WERouteNumberObserverSystem` (Modification4 after `Routes.InitializeSystem`, Created + optional `VehicleAssignedLine`); `WERouteTopologyObserverSystem` (Modification5 after `WaypointConnectionSystem` → `RouteWaypoints`+`RouteDestination`); `WERouteColorObserverSystem` (PreCulling, `Event`+`ColorUpdated`, interval 1). All use entity `EnqueueExact(route, …)`. Mod renumber/blinds/color-without-event → `UpdateGroupBridge.RefreshGroup(route, …)`.

| Field | Value |
|-------|--------|
| Feature | `0x10` Route |
| Scope | **E** (entity-bounded) — [02](../02-global-vs-entity-bounded.md), [04](../04-group-catalog.md) |
| Domain subject | **Route** entity (always) — binder may walk vehicle/waypoint → route |
| Formulae | `WERouteFn` (+ `WEVehicleFn.GetTransportLineNumber` shares `RouteNumber`) — [05](../05-formula-to-groups.md) |
| Future board task | `FNMAP-obs-0x10` (**depends** `FNMAP-03`) |
| Vanilla research | kcs2m `Game.dll` (buildGuid `d124bec16c0748da9ebf48366d9c1d68`) |

**Blocked without FNMAP-03:** observers must call `RefreshGroup(Entity subject, …)` / `EnqueueExact(subject, …)`. Global Refresh would thaw every layout listing these groups city-wide.

**Update interval:** Route ECS observers that drain **`Created` / `Updated` / `Event`** use **`GetUpdateInterval` = 1** (**special case** — one-frame tags; empty-query early-out). Do **not** poll route topology on a multi-frame band or tags are missed. Prefer Harmony/mod Refresh where applicable. See [interval policy](00-README.md).

---

## Catalog reminder

| Enum | Id | Scope | Domain subject at thaw | Builtins ([05](../05-formula-to-groups.md)) |
|------|-----|-------|------------------------|-----------------------------------------------|
| `RouteNumber` | `0x00001001` | E | **Route** | `WERouteFn.GetTransportLineNumber`; `WEVehicleFn.GetTransportLineNumber` |
| `RouteWaypoints` | `0x00001002` | E | **Route** | `GetNthWaypoint` (reads `ConnectedRoute` on stop entity) |
| `RouteDestination` | `0x00001003` | E | **Route** (topology); destination name often also `EntityDisplayName` / `GameLocale` | `GetWaypointStaticDestination*` |
| `RouteColor` | `0x00001004` | E | **Route** | *(no builtin formula yet — reserved)* |

Domain binder ([03](../03-entity-refresh-api.md)): domain is always a **`Route`** entity.
`RouteNumber` is route data only (never on vehicles). From layout geometry: self if `Route`; else if `Controller` → probe lead; then `CurrentRoute.m_Route` / `Target→Owner`; else one `Owner` hop and repeat (with Controller preference).

---

## Vanilla components (kcs2m)

| Type | File | Role for WE |
|------|------|-------------|
| `Game.Routes.RouteNumber` | `Game/Routes/RouteNumber.cs` | `m_Number` (`int`) — line number string via `ToString()` |
| `Game.Routes.Color` | `Game/Routes/Color.cs` | `m_Color` (`Color32`) — line color on **route** (and copied onto vehicles) |
| `Game.Routes.ColorUpdated` | `Game/Routes/ColorUpdated.cs` | Event payload: `m_Route`; archetype = `Event` + `ColorUpdated` |
| `Game.Routes.RouteWaypoint` | `Game/Routes/RouteWaypoint.cs` | Buffer **on route**: ordered `m_Waypoint` |
| `Game.Routes.ConnectedRoute` | `Game/Routes/ConnectedRoute.cs` | Buffer **on stop / connected object** (`Connected.m_Connected`): entries are waypoints of routes that serve that stop |
| `Game.Routes.Connected` | `Game/Routes/Connected.cs` | On waypoint: `m_Connected` → stop entity holding `ConnectedRoute` |
| `Game.Routes.Waypoint` | `Game/Routes/Waypoint.cs` | `m_Index` into owning route’s `RouteWaypoint` buffer |
| `Game.Routes.Route` / `TransportLine` / `WorkRoute` | `Game/Routes/*.cs` | Route archetype markers (UI color gate requires Route + RouteWaypoint + Color + TransportLine\|WorkRoute) |
| `Game.Routes.CurrentRoute` | `Game/Routes/CurrentRoute.cs` | On vehicle: `m_Route` while assigned — **not** read by `WERouteFn`; useful for vehicle-side AssignedLine ([0x11](feature-0x11-vehicle.md)) |

### Builtin resolution (in-repo)

```14:59:BelzontWE/BuiltinFn/WERouteFn.cs
        public static Func<Entity, string> GetTransportLineNumber_binding = (entity) =>
        {
            // RouteNumber.m_Number.ToString() or "<?>"
        };
        public static Func<Entity, Entity> GetWaypointStaticDestinationEntity_binding = (entity) =>
        {
            // Waypoint + Connected → RouteWaypoint buffer on connected stop's route owner path:
            // next index (wrap) → Connected → walk Owner to root destination entity
        };
        // GetNthWaypoint: ConnectedRoute buffer on arg entity → [n].m_Waypoint (!wp# var)
```

Vehicle line number: `Target` → `Owner(target)` → `GetTransportLineNumber(route)` (`WEVehicleFn`).

---

## How route data changes in vanilla

### `RouteNumber` — assign once; **no UI setter**

| Writer | Path | Notes |
|--------|------|-------|
| **Only vanilla write** | `Game.Routes.InitializeSystem.AssignRouteNumbersJob` | On `Created` routes (`Route` + `RouteNumber`, exclude `Temp`): `m_Number = FindFreeRouteNumber(prefab)` — free slot per prefab among existing lines |
| Phase | `SystemUpdatePhase.Modification4` (`SystemOrder`) | After route create / generate |
| UI | **None** in `Game.dll` | No `setLineNumber` / `SetComponent(…, RouteNumber)` from Transportation overview or SIP. Players rename lines via **custom name** (`NameSystem.SetCustomName`), which does **not** change `RouteNumber.m_Number` |
| Display | `NameSystem.GetRouteName` | Reads `RouteNumber` for the `NUMBER` format arg |

**Implication:** catalog hint “Harmony after route number UI apply” is **wrong for stock CS2** — there is no number UI. Automatic observer = **new line Created** (after InitializeSystem). Mid-life renumber = **mods only** → they must entity-Refresh.

### `RouteColor` — UI + `ColorUpdated` event

| Writer | Method | What it does |
|--------|--------|--------------|
| `Game.UI.InGame.ColorSection` | `OnSetColor` (trigger `"setColor"`) | `SetComponent(route, new Color(uiColor))`; copy color onto `RouteVehicle` vehicles; create `Event`+`ColorUpdated(route)` |
| `Game.UI.InGame.TransportationOverviewUISystem` | `SetLineColor` | Same pattern for overview line color |
| Consumers | `MeshColorSystem`, `PreCullingSystem`, `DefaultToolSystem` | React to `ColorUpdated` entities |

Also: tool/init paths set `Game.Routes.Color` without necessarily firing `ColorUpdated` (e.g. `TrafficRoutesSystem`, building init, prefab create). Prefer event query for player recolors; Created/Updated on route color for first paint / tool paths if needed.

### `RouteWaypoints` / topology

| System | Phase | Mutation |
|--------|-------|----------|
| `GenerateRoutesSystem` | `Modification2` | Builds / fills `RouteWaypoint` buffer on route (`new RouteWaypoint(entity)`) |
| `ReferencesSystem` | `Modification2B` | Sets waypoint `Owner.m_Owner = route` from `RouteWaypoint` list |
| `ApplyRoutesSystem` | `ApplyTool` | Patches `ConnectedRoute` when temp waypoint’s `Connected` stop changes |
| `WaypointConnectionSystem` | `Modification5` | Maintains `ConnectedRoute` buffers (add/remove `ConnectedRoute(waypoint)` on stop entities) when waypoints Created/Deleted/Updated |

`GetNthWaypoint` reads **`ConnectedRoute` on the stop/entity arg**, not `RouteWaypoint` on the route — but both sides of the stop↔route graph change together when the line is edited. Subject for thaw remains the **route** (binder walks waypoint → Owner).

### `RouteDestination` — topology + name / blinds

`GetWaypointStaticDestination*` next-stop resolution depends on:

1. `Waypoint.m_Index` + `RouteWaypoint` ring on the **route** (via Connected → stop → … actually: Connected on **current waypoint** points at stop; WE then loads `RouteWaypoint` from `connected.m_Connected` — wait, re-read WERouteFn).

From WERouteFn:

```csharp
Connected(waypoint) → connected.m_Connected  // stop entity?
TryGetBuffer(connected.m_Connected, RouteWaypoint)  // RouteWaypoint on stop??
```

Looking again: `em.TryGetBuffer(connected.m_Connected, true, out DynamicBuffer<RouteWaypoint> waypoints)` — so it expects `RouteWaypoint` buffer on `Connected.m_Connected`. In vanilla, `RouteWaypoint` lives **on the route**. So either `Connected.m_Connected` is sometimes the route, or the binding assumes a layout that stores route on Connected. kcs2m: `Connected.m_Connected` is the connected **object** (stop). And `ConnectedRoute` (not RouteWaypoint) is on the stop.

**Research note:** WE’s static destination binding walks `Connected` → buffer typed as `RouteWaypoint` on `m_Connected`. Vanilla stop entities carry **`ConnectedRoute`**, while **routes** carry `RouteWaypoint`. If playtested bindings work, `m_Connected` may resolve to an entity that also has `RouteWaypoint` in some setups, or the binding is historically coupled to a specific target entity shape. Observers should still Refresh **route** domain when:

- Route stop list / waypoint indices change (same as `RouteWaypoints`)
- Destination entity **display name** changes → also `EntityDisplayName` ([0x15](feature-0x15-named-mesh.md))
- **Mods rewrite destination / blinds text** without ECS topology change → **must** call entity Refresh `RouteDestination` (and often name groups)

Do not rely on SimulationFrame here for static destination helpers; dynamic live blinds that tick with sim belong with Vehicle + `SimulationFrame` ([0x05](feature-0x05-simulation.md) / [0x11](feature-0x11-vehicle.md)).

---

## Recommended hooks (per event)

### `RouteNumber` (`0x1001`) — Created + mod Refresh

| Option | Placement | Pros | Cons |
|--------|-----------|------|------|
| **A (prefer)** | WE system **after** `Game.Routes.InitializeSystem` (`Modification4`): query `Route`+`RouteNumber`+`Created` (exclude Temp) → `EnqueueExact(route, RouteNumber)` | Matches only vanilla write path; has subject | Misses mid-life mod renumbers (by design → mod API) |
| **B** | Harmony postfix on `InitializeSystem.OnUpdate` | Easy to find | Burst job already ran; still need entity list from same Created query — duplicate A |
| **C** | Harmony inside `AssignRouteNumbersJob` | — | **Avoid** (Burst `IJob`) |

**Locked preference:** **A** (WE observer). No Harmony required for vanilla. Mods that `SetComponent` `RouteNumber` **must** `RefreshGroup(route, RouteNumber)` (and layouts using `VehicleAssignedLine` thaw via same route subject — [0x11](feature-0x11-vehicle.md)).

Optional: also enqueue `VehicleAssignedLine` (`0x1104`) with the same route subject when renumbering (vehicle formulae that show line number).

### `RouteColor` (`0x1004`) — event query (prefer WE system)

| Option | Placement | Pros | Cons |
|--------|-----------|------|------|
| **A (prefer)** | WE system: `EntityQuery` `Event` + `ColorUpdated` → subject = `ColorUpdated.m_Route` → Refresh `RouteColor` | Vanilla already emits discrete events from both UI writers; same signal MeshColor uses | Misses Color writes that skip the event (tool/init) |
| **B** | Harmony postfix `ColorSection.OnSetColor` + `TransportationOverviewUISystem.SetLineColor` | Guarantees UI path | Duplicates A; misses other writers; two patches |
| **C** | Poll `Game.Routes.Color` hash on routes present in domain buffer | Gap-fill | Cost; only if A misses playtest cases |

**Locked preference:** **A**. Harmony **not** needed while `ColorUpdated` exists. Supplement C only if reserved formula / masks need first-paint without event.

No builtin formula today ([06](../06-research-gaps.md) gap 4) — still implement observer when FNMAP-obs ships so future masks and mod formulae work.

### `RouteWaypoints` (`0x1002`) — structural WE systems

| Option | Placement | Pros | Cons |
|--------|-----------|------|------|
| **A (prefer)** | After `GenerateRoutesSystem` / `ReferencesSystem` / `ApplyRoutesSystem` / `WaypointConnectionSystem`: detect routes whose `RouteWaypoint` buffer changed (Created/Updated routes, or waypoints with Owner→route) | Covers tool edit + generate | Multi-phase; need careful subject resolution |
| **B** | Harmony postfix on managed `ApplyRoutesSystem.OnUpdate` / `WaypointConnectionSystem.OnUpdate` | Single choke after jobs | Still must collect route entities; Burst jobs do the real work |
| **C** | Fingerprint poll (`RouteWaypoint` length + entity hashes) for domain-known routes | Safety net | Prefer low rate |

**Locked preference:** **A** — WE observer(s) registered `UpdateAfter` the late modification / apply-tool systems (after `WaypointConnectionSystem` in `Modification5` is a good single late hook for ConnectedRoute maintenance; also listen to `Updated`/`Created` on `Route`+`RouteWaypoint`). Avoid Burst-job Harmony.

When topology changes, **also** enqueue `RouteDestination` for the same route subject (next-stop entity may change).

### `RouteDestination` (`0x1003`) — topology + name + mod

| Driver | Hook | Subject |
|--------|------|---------|
| Stop list / waypoint reconnect | Same as `RouteWaypoints` observer | **Route** |
| Destination entity renamed | Share / listen with `EntityDisplayName` observer ([0x15](feature-0x15-named-mesh.md)); if name change is on a stop that is a destination for route R, Refresh `RouteDestination` for R (fan-out via `ConnectedRoute` → waypoint → Owner route) | **Route** |
| Locale | Global `GameLocale` — not this feature | — |
| **Mod blinds / override bindings** | **No reliable ECS signal** | Mods **must** `RefreshGroup(route, RouteDestination)` after rewriting destination strings |

Primary automatic coverage = waypoint topology. Name fan-out is secondary. Mod Refresh is **mandatory** for dynamic blinds (catalog policy).

---

## Harmony vs WE systems (summary)

| Event | Prefer | Avoid |
|-------|--------|-------|
| `RouteNumber` | WE after `InitializeSystem` (Created routes) | Burst job Harmony; inventing a “number UI” patch |
| `RouteColor` | WE query `ColorUpdated` | Duplicate Harmony on both UI classes unless event misses |
| `RouteWaypoints` | WE after generate/references/apply/connection | Patching Burst `IJobChunk` bodies |
| `RouteDestination` | Couple to waypoints + name fan-out; **mod Refresh** for blinds | Polling every frame |

Mirror existing pattern: `WEDayNightEffectObserverSystem` + `UpdateAfter` in `WriteEverywhereCS2Mod` — Route observers belong in **Modification / ApplyTool / UI-adjacent** phases (not PreCulling). Thaw drain stays EndFrame (`WEUpdateGroupSystem`).

---

## Code sketches (design only — not shipped)

### Entity Refresh calls (after FNMAP-03)

```csharp
// Internal
WEUpdateGroupSystem.Instance.EnqueueExact(route, (uint)WEBuiltinUpdateGroups.RouteNumber);

// Bridge (mods / observers)
UpdateGroupBridge.RefreshGroup(route, (uint)WEBuiltinUpdateGroups.RouteNumber);
UpdateGroupBridge.RefreshGroup(route, (uint)WEBuiltinUpdateGroups.RouteWaypoints);
UpdateGroupBridge.RefreshGroup(route, (uint)WEBuiltinUpdateGroups.RouteDestination);
UpdateGroupBridge.RefreshGroup(route, (uint)WEBuiltinUpdateGroups.RouteColor);

// Optional when renumbering: vehicle layouts that bind AssignedLine to this route
UpdateGroupBridge.RefreshGroup(route, (uint)WEBuiltinUpdateGroups.VehicleAssignedLine);
```

Family thaw (all route events for one line):

```csharp
UpdateGroupBridge.RefreshGroupByMask(route, 0x00001000, 0xFFFFFF00);
```

### Sketch: ColorUpdated observer

```csharp
/// <summary>
/// Drains Game.Routes.ColorUpdated events → entity Refresh RouteColor.
/// UpdateAfter UI / EndFrameBarrier consumers that create the event entities;
/// or same phase window as MeshColorSystem’s ColorUpdated query.
/// Requires FNMAP-03 EnqueueExact(Entity, …).
/// </summary>
public partial class WERouteColorObserverSystem : GameSystemBase
{
    private EntityQuery m_colorUpdated; // Event + ColorUpdated

    protected override void OnUpdate()
    {
        // early-out if empty; foreach ColorUpdated c → RefreshGroup(c.m_Route, RouteColor)
    }

    // SPECIAL CASE: Event entities live one frame — must not use band ≥ 2.
    public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;
}
```

### Sketch: RouteNumber Created observer

```csharp
/// <summary>
/// After Game.Routes.InitializeSystem (Modification4): Created routes have assigned m_Number.
/// </summary>
public partial class WERouteNumberObserverSystem : GameSystemBase
{
    private EntityQuery m_createdRoutes; // Route + RouteNumber + Created, Exclude Temp

    protected override void OnUpdate()
    {
        // early-out if empty; foreach → RefreshGroup(entity, RouteNumber)
    }

    // SPECIAL CASE: Created tag is one-frame.
    public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;
}
// Register: UpdateAfter<WERouteNumberObserverSystem, Game.Routes.InitializeSystem>(Modification4)
```

### Sketch: Waypoints / destination topology observer

```csharp
/// <summary>
/// After WaypointConnectionSystem (Modification5) and/or ApplyRoutesSystem (ApplyTool):
/// resolve Owner route from updated waypoints / Updated routes with RouteWaypoint,
/// Refresh RouteWaypoints + RouteDestination.
/// </summary>
public partial class WERouteTopologyObserverSystem : GameSystemBase
{
    protected override void OnUpdate()
    {
        // Collect unique route entities from:
        //   - Route + RouteWaypoint + (Created|Updated)
        //   - Waypoint + Updated → Owner.m_Owner if Has<RouteNumber>
        // early-out if empty; foreach route → RefreshGroup(route, RouteWaypoints, RouteDestination)
    }

    // SPECIAL CASE: Updated/Created one-frame tags.
    public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;
}
```

### Mod Refresh (blinds / renumber / recolor)

```csharp
// After rewriting destination / blinds text for a line (binding override or custom component):
UpdateGroupBridge.RefreshGroup(routeEntity, (uint)WEBuiltinUpdateGroups.RouteDestination);
// Often also:
UpdateGroupBridge.RefreshGroup(destinationEntity, (uint)WEBuiltinUpdateGroups.EntityDisplayName);

// After SetComponent(route, new RouteNumber { m_Number = n }):
UpdateGroupBridge.RefreshGroup(routeEntity, (uint)WEBuiltinUpdateGroups.RouteNumber);

// After SetComponent(route, new Game.Routes.Color(c)) without creating ColorUpdated:
UpdateGroupBridge.RefreshGroup(routeEntity, (uint)WEBuiltinUpdateGroups.RouteColor);
// Prefer also creating Event+ColorUpdated like vanilla UI for mesh consumers.
```

---

## Phase / ordering notes

| Piece | Suggested phase |
|-------|-----------------|
| RouteNumber observer | `UpdateAfter` `Game.Routes.InitializeSystem` — `Modification4` |
| Topology observer | After `WaypointConnectionSystem` (`Modification5`); also consider `ApplyTool` after `ApplyRoutesSystem` |
| ColorUpdated observer | After UI EndFrameBarrier applies color (same frame as event create); before or alongside mesh color consumers |
| `WEUpdateGroupSystem` thaw | Existing EndFrame — observers only **enqueue** |

---

## Cross-feature overlaps

| Other group | Overlap |
|-------------|---------|
| `VehicleAssignedLine` (`0x1104`) | Same **route** subject on renumber / line assign |
| `EntityDisplayName` (`0x1501`) | Destination name string; fan-out may Refresh `RouteDestination` |
| `GameLocale` (`0x0201`) | Formatted route/destination names — global |
| `SimulationFrame` (`0x0501`) | Dynamic vehicle destination — **not** static `WERouteFn` destination |

---

## Out of scope / defer

- Implementing FNMAP-03 APIs (blocker).
- Shipping a `WERouteFn` color getter (keep `RouteColor` reserved until formula exists — [06](../06-research-gaps.md)).
- Fixing / revalidating whether `GetWaypointStaticDestination*` buffer type matches vanilla `Connected` targets (playtest / separate bug if broken).
- Harmony inside Burst route jobs.
- Global Refresh for Feature `0x10` (wrong scope).

---

## Dependencies

| Item | Role |
|------|------|
| **FNMAP-03** | Entity `EnqueueExact` / domain buffer — **hard dependency** |
| FNMAP-01 | Enum members `RouteNumber` … `RouteColor` |
| FNMAP-02 | Annotations on `WERouteFn` |
| FNMAP-obs-0x11 | Shares route subject for `VehicleAssignedLine` |
| FNMAP-obs-0x15 | Name changes feeding destination strings |

---

## Open questions

**Settled (review):**

| Topic | Decision |
|-------|----------|
| RouteNumber observer | **Created-after-InitializeSystem only**; mod renumber → `RefreshGroup` |
| RouteDestination / blinds | **Topology observer + mod Refresh** for custom blinds text |
| RouteColor | **ColorUpdated event** observer (interval **1** special case) |
| VehicleAssignedLine on route change | **Optional** — also Refresh on route Created/renumber |

---

## Sources

- Catalog: [04-group-catalog.md](../04-group-catalog.md) Feature `0x10`
- API: [03-entity-refresh-api.md](../03-entity-refresh-api.md)
- Formulae: `BelzontWE/BuiltinFn/WERouteFn.cs`, `WEVehicleFn.cs`
- Existing observer pattern: `WEDayNightEffectObserverSystem`, `WriteEverywhereCS2Mod` `UpdateAfter`
- kcs2m (`Game.dll`): `Game/Routes/RouteNumber.cs`, `Color.cs`, `ColorUpdated.cs`, `RouteWaypoint.cs`, `ConnectedRoute.cs`, `Connected.cs`, `Waypoint.cs`, `InitializeSystem.cs`, `WaypointConnectionSystem.cs`, `ReferencesSystem.cs`, `Game/Tools/ApplyRoutesSystem.cs`, `GenerateRoutesSystem.cs`, `Game/UI/InGame/ColorSection.cs`, `TransportationOverviewUISystem.cs`, `Game/UI/NameSystem.cs` (`GetRouteName`), `Game/Common/SystemOrder.cs` phases
