# [0145] FNMAP-obs-0x12-Building-address-renter-events

**Developed by:** 

## Reference

RefsLibrary/2026091618_psl-builtin-update-groups/07-observer-placement/feature-0x12-building.md
BelzontWE/BuiltinFn/WEBuildingFn.cs

## User Story

> Acting as **a WE layout author**, I want **entity-scoped BuildingAddress / BuildingMainRenter observers on vanilla events plus local agg fan-out**, so that I **building address and main-renter layouts thaw when road connection or renters change**.

---

## Background

Entity observer FNMAP-obs-0x12 Building. Hard depends FNMAP-03. Settled: UpdateAfter RoadConnectionSystem; RoadConnectionUpdated + RentersUpdated drains interval 1; aggregate→BuildingAddress fan-out duplicated here (not shared with 0x14); no curve-only poll (mods Refresh); accept tourist/hotel renter gap.

---

## Definition of Ready (DoR)

- [ ] FNMAP-03 [0136] entity Refresh + building binders
- [ ] FNMAP-01/02 [0134]/[0135] BuildingAddress / BuildingMainRenter
- [ ] feature-0x12-building.md Settled table accepted

---

## Acceptance Criteria / Definition of Done (DoD)

- [ ] Observers UpdateAfter RoadConnectionSystem; drain RoadConnectionUpdated + RentersUpdated (interval 1, empty early-out)
- [ ] Aggregate → ConnectedBuilding fan-out Refresh BuildingAddress — implemented in this task (duplicate OK vs 0x14)
- [ ] No curve-only fingerprint poll in v1; document mod Refresh for non-vanilla writers
- [ ] TouristFindTargetSystem empty→renter[0] gap accepted (no Harmony)
- [ ] Compile succeeds after user builds solution

---

## Implementation Notes

1. Do not share helper with FNMAP-obs-0x14 (settled duplicate)
2. Soft related company renter binding 0x13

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
