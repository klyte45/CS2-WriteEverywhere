**End time:** 2026-09-18 00:51 -0300
**Start time:** 2026-09-18 00:24 -0300
# [0145] FNMAP-obs-0x12-Building-address-renter-events

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091618_psl-builtin-update-groups/07-observer-placement/feature-0x12-building.md
BelzontWE/BuiltinFn/WEBuildingFn.cs

## User Story

> Acting as **a WE layout author**, I want **entity-scoped BuildingAddress / BuildingMainRenter observers on vanilla events plus local agg fan-out**, so that I **building address and main-renter layouts thaw when road connection or renters change**.

---

## Background

Building Refresh FNMAP-obs-0x12. BuildingAddress is G (global on road/agg). BuildingMainRenter is E — EntityQuery RentersUpdated (flex). Soft related 0x13.

---

## Definition of Ready (DoR)

- [ ] FNMAP-03 [0136] entity Refresh + building binders
- [ ] FNMAP-01/02 [0134]/[0135] BuildingAddress / BuildingMainRenter
- [ ] feature-0x12-building.md Settled table accepted

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] BuildingAddress: UpdateAfter RoadConnectionSystem (Modification4B); RoadConnectionUpdated → global EnqueueExact; interval 1 + RequireAnyForUpdate
- [x] Aggregate → ConnectedBuilding fan-out → global BuildingAddress (duplicate OK vs 0x14)
- [x] BuildingMainRenter: PreCulling EntityQuery Event+RentersUpdated → EnqueueExact(m_Property); RequireForUpdate
- [x] No curve-only fingerprint poll; mod Refresh for non-vanilla writers; tourist lodging gap accepted
- [x] Compile succeeds after user builds solution

---

## Implementation Notes

1. Do not share helper with FNMAP-obs-0x14 (settled duplicate)
2. Soft related company renter binding 0x13
3. E hook lock: BuildingMainRenter = Harmony/setter or Renter write-path only; no event-drain observer.
4. E flex: BuildingMainRenter = EntityQuery Event+RentersUpdated (PreCulling); BuildingAddress G = RoadConnectionUpdated + Aggregate→ConnectedBuilding fan-out after RoadConnectionSystem (Modification4B), one global EnqueueExact. No curve poll; tourist lodging gap accepted. Stop for compile/playtest validation.
5. Validated: BuildingAddress G + MainRenter E; Require*ForUpdate on query drains (incl. route/vehicle observers). Closing.

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Rare hotel renter miss | low | Accepted gap documented in DoD |

---

## Related Tasks

### Depends on

- #0136
- #0134
- #0135

### Is dependent for



### Is related to

- #0146
- #0147

### Groups with

- FNMAP-obs-E

## Other Notes

Epic psl-fnmap. Size L. Entity. Order E12. Blocked on FNMAP-03. Backlog N.
