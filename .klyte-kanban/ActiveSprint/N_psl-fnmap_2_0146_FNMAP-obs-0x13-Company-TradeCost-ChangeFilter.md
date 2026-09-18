# [0146] FNMAP-obs-0x13-Company-TradeCost-ChangeFilter

**Developed by:** 

## Reference

RefsLibrary/2026091618_psl-builtin-update-groups/07-observer-placement/feature-0x13-company.md
BelzontWE/BuiltinFn/WERenterFn.cs

## User Story

> Acting as **a WE layout author**, I want **a CompanyTradeCost global group that thaws on a locked interval-1024 band**, so that I **trade-cost layouts refresh slowly without every SimulationFrame tick or a city-wide E ChangeFilter**.

---

## Background

Global observer FNMAP-obs-0x13 CompanyTradeCost. Keep dedicated id (do not fold into SimulationFrame). Primary: GetUpdateInterval 1024 on GameSimulation → EnqueueExact(CompanyTradeCost); pause early-out like SimulationFrame. Avoid city-wide E ChangeFilter as primary. Soft related BuildingMainRenter 0x12.

---

## Definition of Ready (DoR)

- [ ] FNMAP-03 [0136] entity Refresh + company domain binder
- [ ] FNMAP-01/02 [0134]/[0135] CompanyTradeCost
- [ ] feature-0x13-company.md Settled table accepted

---

## Acceptance Criteria / Definition of Done (DoD)

- [ ] ChangeFilter observer on TradeCost at interval 16; phase late EndFrame after economy writers
- [ ] Query includes all TradeCost holders (OC + city included)
- [ ] Thaw uses domain-intersect when WEUpdateGroupDomain available; if gate too complex, document/ship optional 128 GLOBAL safety pass
- [ ] Verify buffer Clear bumps ChangeVersion (kcs2m/playtest); no poll unless gap proven
- [ ] No resource-keyed TradeCost builtins in this task — Refresh-on-Add documented
- [ ] Compile succeeds after user builds solution
- [ ] Global CompanyTradeCost observer: GetUpdateInterval 1024, GameSimulation, EnqueueExact(CompanyTradeCost)
- [ ] Early-out when selectedSpeed == 0 (same pattern as SimulationFrame)
- [ ] Do not fold into SimulationFrame; keep RequiredUpdateGroups = CompanyTradeCost on GetTradeCost*
- [ ] Compile succeeds after user builds solution

---

## Implementation Notes

1. Avoid Harmony on EconomyUtils.SetTradeCost (Burst)
2. Soft related BuildingMainRenter 0x12
3. Primary path locked: global CompanyTradeCost observer GetUpdateInterval 1024 (EnqueueExact), not SimulationFrame and not city-wide E ChangeFilter.

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Over-enqueue from OC/city TradeCost noise | medium | Domain-intersect preferred; GLOBAL 128 fallback only if needed |

---

## Related Tasks

### Depends on

- #0136
- #0134
- #0135

### Is dependent for



### Is related to

- #0145

### Groups with

- FNMAP-obs-E

## Other Notes

Epic psl-fnmap. Size L. Entity. Order E13. Blocked on FNMAP-03. Backlog N.
