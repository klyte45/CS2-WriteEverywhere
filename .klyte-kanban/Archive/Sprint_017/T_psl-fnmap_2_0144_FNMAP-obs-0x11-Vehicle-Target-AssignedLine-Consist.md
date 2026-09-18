**End time:** 2026-09-18 00:24 -0300
**Start time:** 2026-09-18 00:10 -0300
# [0144] FNMAP-obs-0x11-Vehicle-Target-AssignedLine-Consist

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091618_psl-builtin-update-groups/07-observer-placement/feature-0x11-vehicle.md
BelzontWE/BuiltinFn/WEVehicleFn.cs

## User Story

> Acting as **a WE layout author**, I want **entity-scoped VehicleTarget / AssignedLine / Consist Refresh with Identity left to mod Refresh**, so that I **vehicle destination/line layouts thaw when Target or consist changes without polling every vehicle every frame**.

---

## Background

E Refresh FNMAP-obs-0x11 Vehicle. EntityQuery-bounded observers allowed (flex). VehicleTarget = Target+Updated; VehicleAssignedLine = CurrentRoute Created/Updated; VehicleConsist = LayoutElement Created + Controller Deleted; all fan-out via WEVehicleConsistSubjects. VehicleIdentity G. Soft: 0x05, 0x10.

---

## Definition of Ready (DoR)

- [ ] FNMAP-03 [0136] entity Refresh + vehicle/route binders
- [ ] FNMAP-01/02 [0134]/[0135] vehicle ids + annotations
- [ ] feature-0x11-vehicle.md Settled table accepted

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] VehicleTarget + RouteDestination: EntityQuery Target+Updated + WEPreviousTarget; EnqueueExact with LayoutElement fan-out (skip lead)
- [x] VehicleIdentity: no first-party observer; catalog G — mod RefreshGroup global only
- [x] VehicleAssignedLine: EntityQuery CurrentRoute Created/Updated + abandon via WEPreviousCurrentRoute; consist fan-out
- [x] VehicleConsist: LayoutElement Created/Updated + WEPreviousLayoutHash; Controller+Deleted; interval 1
- [x] No city-wide ChangeFilter / fingerprint poll
- [x] Compile succeeds after user builds solution

---

## Implementation Notes

1. Prefer entity subject = vehicle owning Target
2. Soft related FNMAP-obs-0x05 and 0x10
3. Defer poll until playtest proves Harmony misses
4. VehicleIdentity is catalog G — global RefreshGroup only; not entity-scoped.
5. Docs: VehicleIdentity G sketches use global RefreshGroup (no entity subject).
6. E hook lock: Harmony/setter or owned write-path EnqueueExact only — no Updated/Created observer systems for 0x11 E ids.
7. E policy flex: EntityQuery observers OK. Shipped WEVehicleTargetObserverSystem, WEVehicleAssignedLineObserverSystem, WEVehicleConsistObserverSystem + WEVehicleConsistSubjects fan-out; registered GameSimulation. Stop for compile/playtest validation.
8. Adjusted RouteDestination verification test for WEVehicleConsistSubjects helper.
9. WEPreviousTarget / WEPreviousCurrentRoute / WEPreviousLayoutHash for precise Updated filtering. VehicleTarget observer also enqueues RouteDestination (removed separate destination observer). No auto-commit.
10. Validated: EntityQuery + WEPrevious* filters; VehicleTarget also RouteDestination; Identity G. Closing.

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
