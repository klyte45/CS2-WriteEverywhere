# [0144] FNMAP-obs-0x11-Vehicle-Target-AssignedLine-Consist

**Developed by:** 

## Reference

RefsLibrary/2026091618_psl-builtin-update-groups/07-observer-placement/feature-0x11-vehicle.md
BelzontWE/BuiltinFn/WEVehicleFn.cs

## User Story

> Acting as **a WE layout author**, I want **entity-scoped VehicleTarget / AssignedLine / Consist Refresh with Identity left to mod Refresh**, so that I **vehicle destination/line layouts thaw when Target or consist changes without polling every vehicle every frame**.

---

## Background

E Refresh FNMAP-obs-0x11 Vehicle. Hard depends FNMAP-03. LOCKED: no ECS observers. VehicleTarget / VehicleConsist / VehicleAssignedLine = Harmony on setter or inline at write path that mutates Target / LayoutElement·Controller / CurrentRoute. VehicleIdentity is G (global Refresh only). Soft: 0x05 SimulationFrame, 0x10 route.

---

## Definition of Ready (DoR)

- [ ] FNMAP-03 [0136] entity Refresh + vehicle/route binders
- [ ] FNMAP-01/02 [0134]/[0135] vehicle ids + annotations
- [ ] feature-0x11-vehicle.md Settled table accepted

---

## Acceptance Criteria / Definition of Done (DoD)

- [ ] VehicleTarget: Harmony on transport AI / SetTarget path → EnqueueExact(vehicle, VehicleTarget); no side-cache poll in v1 unless playtest miss
- [ ] VehicleIdentity: no first-party observer; document mod RefreshGroup
- [ ] VehicleAssignedLine: when Target resolves to route, Refresh route domain (and/or assigned-line group per catalog)
- [ ] Consist Created/teardown uses interval 1 special only if tag-based drain shipped
- [ ] No duplicate Harmony supplement beyond primary SetTarget hook
- [ ] Compile succeeds after user builds solution

---

## Implementation Notes

1. Prefer entity subject = vehicle owning Target
2. Soft related FNMAP-obs-0x05 and 0x10
3. Defer poll until playtest proves Harmony misses
4. VehicleIdentity is catalog G — global RefreshGroup only; not entity-scoped.
5. Docs: VehicleIdentity G sketches use global RefreshGroup (no entity subject).
6. E hook lock: Harmony/setter or owned write-path EnqueueExact only — no Updated/Created observer systems for 0x11 E ids.

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Harmony misses some AI retarget paths | medium | Playtest; optional side-cache poll deferred follow-up |

---

## Related Tasks

### Depends on

- #0136
- #0134
- #0135

### Is dependent for



### Is related to

- #0142
- #0143

### Groups with

- FNMAP-obs-E

## Other Notes

Epic psl-fnmap. Size L. Entity. Order E11. Blocked on FNMAP-03. Backlog N.
