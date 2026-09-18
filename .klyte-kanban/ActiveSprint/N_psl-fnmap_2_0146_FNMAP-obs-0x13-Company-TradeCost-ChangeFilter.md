# [0146] FNMAP-obs-0x13-Company-TradeCost-ChangeFilter

**Developed by:** 

## Reference

RefsLibrary/2026091618_psl-builtin-update-groups/07-observer-placement/feature-0x13-company.md
BelzontWE/BuiltinFn/WERenterFn.cs

## User Story

> Acting as **a WE layout author**, I want **entity-scoped CompanyTradeCost Refresh via ChangeFilter after economy systems**, so that I **trade-cost layouts thaw when the subject company’s TradeCost buffer changes without Burst Harmony**.

---

## Background

Entity observer FNMAP-obs-0x13 CompanyTradeCost. Hard depends FNMAP-03. Settled: ChangeFilter TradeCost interval 16; late EndFrame after economy Burst; include all TradeCost holders (OC+city); prefer domain-intersect at thaw; fallback 128-frame GLOBAL if gate too complex; verify ChangeVersion on Clear; defer resource-keyed builtins.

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
