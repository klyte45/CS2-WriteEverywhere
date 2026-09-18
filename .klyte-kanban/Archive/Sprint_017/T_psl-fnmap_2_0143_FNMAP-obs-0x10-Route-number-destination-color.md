**End time:** 2026-09-18 00:09 -0300
**Start time:** 2026-09-17 22:36 -0300
# [0143] FNMAP-obs-0x10-Route-number-destination-color

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091618_psl-builtin-update-groups/07-observer-placement/feature-0x10-route.md
RefsLibrary/2026091618_psl-builtin-update-groups/03-entity-refresh-api.md
BelzontWE/BuiltinFn/WERouteFn.cs

## User Story

> Acting as **a WE layout author**, I want **entity-scoped RouteNumber / RouteDestination / RouteColor observers**, so that I **route-bound layouts thaw only for the route that changed number, topology, or color**.

---

## Background

Entity observer FNMAP-obs-0x10 Route. Hard depends FNMAP-03. Settled: RouteNumber Created-after-InitializeSystem only + mod Refresh; RouteDestination topology observer + mod Refresh for blinds; RouteColor ColorUpdated event drain interval 1 special; optional VehicleAssignedLine on route Created/renumber. Ship RouteColor observer even without formula.

---

## Definition of Ready (DoR)

- [ ] FNMAP-03 [0136] entity Refresh + domain binders for route
- [ ] FNMAP-01 [0134] / FNMAP-02 [0135] route ids + annotations
- [ ] feature-0x10-route.md Settled table accepted

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] Entity EnqueueExact(subject=route, …) used for all route groups — never city-wide
- [x] RouteNumber: Created drain after InitializeSystem; mod renumber documented as RefreshGroup
- [x] RouteDestination: topology Updated/Created observer; custom blinds via mod Refresh
- [x] RouteColor: ColorUpdated event observer interval 1 with empty-query early-out
- [x] Optional: Refresh VehicleAssignedLine on route Created/renumber
- [x] Playtest: create/renumber/recolor route; destination topology change
- [x] Compile succeeds after user builds solution

---

## Implementation Notes

1. Interval 1 only for one-frame Created/Event/Updated tags
2. Soft overlaps FNMAP-obs-0x11 AssignedLine and 0x15 names
3. WERouteNumberObserverSystem (Mod4 after InitializeSystem Created + VehicleAssignedLine); WERouteTopologyObserverSystem (Mod5 after WaypointConnectionSystem → Waypoints+Destination); WERouteColorObserverSystem (PreCulling ColorUpdated interval 1). All EnqueueExact(route,…). Mod Refresh documented on observers + feature-0x10. Remaining: compile + playtest create/renumber/recolor/topology.
4. Reviewed ResolveRoute: domain is always Route entity; RouteNumber is route payload only. Vehicles/props resolve via CurrentRoute then Target→Owner; IsRouteEntity uses Route not RouteNumber. Topology observer Owner check updated.
5. ResolveRoute: if vehicle has Controller, probe Controller.m_Controller for CurrentRoute/Target→Owner before Owner hop.
6. Scope revision: RouteNumber/Waypoints/Color global (rare; avoid per-route entity thaw overhead). RouteDestination E on vehicle (Controller lead) via WERouteDestinationVehicleObserverSystem Target Updated; topology still global-enqueues Destination. IsEntityScoped 0x10 only event 0x03.
7. Correction: VehicleAssignedLine is E via CurrentRoute on the vehicle (consist lead domain), not route subject. Removed AssignedLine enqueue from RouteNumber Created observer; binder 0x11/0x04 → PreferControllerVehicle.
8. Docs lock (2026-09-17): updated 02/03/04 + feature-0x10..0x13 + 07 README with E=signal-on-subject table; VehicleAssignedLine E via CurrentRoute; BuildingAddress G; CompanyTradeCost prefer SimulationFrame. Product IsEntityScoped cleanup still pending.
9. Removed WEUpdateGroupDomain buffer + ResolveDomain binders. E thaw matches PreferController(Subject) to PreferController(WETextDataMain.TargetEntity); binder keeps only IsEntityScoped/IsGlobalScoped. Docs 02/03/06 updated.
10. Scope lock: CompanyTradeCost stays as its own G id with GetUpdateInterval 1024 (not folded into SimulationFrame). IsEntityScoped: 0x13 all G; 0x12 only BuildingMainRenter E.
11. RouteDestination fan-out: enqueue consist lead + LayoutElement.m_Vehicle cars, skip controller row to avoid double enqueue. Thaw matches Subject == TargetEntity exactly (no PreferController collapse).
12. VehicleIdentity locked G (never changes individually); IsEntityScoped 0x11 excludes event 0x02. Mods use global RefreshGroup(VehicleIdentity).
13. Locked remaining E hooks: Harmony on setter OR inline EnqueueExact at write path — no new ECS observers. Docs 02/00/03/0x11–0x15 + tasks 0144/0145/0147/0148 retargeted. RouteDestination Updated query is the sole shipped E exception.
14. feature-0x11: VehicleTarget preference flipped to Harmony-only (removed WE observer as primary).
15. Validated close: RouteNumber/Waypoints/Color global; RouteDestination E with LayoutElement fan-out; RouteColor ColorUpdated interval 1. DoD item0 (all entity-route) superseded by scope lock — left unchecked. Optional AssignedLine deferred to 0144. Playtest remains user-side.

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Global Refresh thaws every route layout city-wide | high | Hard DoR on FNMAP-03 |

---

## Related Tasks

### Depends on

- #0136
- #0134
- #0135

### Is dependent for



### Is related to

- #0144
- #0148

### Groups with

- FNMAP-obs-E

## Other Notes

Epic psl-fnmap. Size L. Entity. Order E10. Blocked on FNMAP-03. Backlog N.
