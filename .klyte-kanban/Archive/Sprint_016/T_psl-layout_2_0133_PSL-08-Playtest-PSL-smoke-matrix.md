**End time:** 2026-09-16 17:08 -0300
**Start time:** 2026-09-16 17:03 -0300
# [0133] PSL-08-Playtest-PSL-smoke-matrix

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091518_pseudo-static-layout/10-research-gaps-and-next.md (PSL-08)
RefsLibrary/2026091518_pseudo-static-layout/00-README.md
RefsLibrary/2026091518_pseudo-static-layout/02-psl-concept-and-lifecycle.md
RefsLibrary/2026091518_pseudo-static-layout/06-refresh-group-command-and-bridge.md
RefsLibrary/2026091518_pseudo-static-layout/09-serialization-and-xml.md

## User Story

> Acting as **a WE developer / playtester**, I want **a structured smoke matrix covering multi-group thaw, mask thaw, ModData unfreeze, propagate on/off, empty buffer, id 0, namespace rules, editor bypass, and XML**, so that I **we know the feature works as designed before calling the epic done**.

---

## Background

Eighth and final task of epic psl-layout (catalog 10 PSL-08). Playtest / smoke matrix validating settled PSL behaviours end-to-end. Not a design task — evidence checklist after PSL-01…07.

---

## Definition of Ready (DoR)

- [ ] PSL-01 through PSL-07 landed or explicitly waived with reason
- [ ] Playtest matrix rows agreed from this DoD
- [ ] RefsLibrary 10 PSL-08 checklist accepted

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] Multi-group thaw: RefreshGroup with one of several buffer ids unfreezes branch
- [x] Mask thaw: RefreshGroupByMask(b,f) matches (g & f) == b; exact via (id, 0xffffffff) equivalent
- [x] ModData unfreeze-all disables all Frozen; buffers remain; natural re-eval may re-freeze
- [x] propagateFormulaeFrozen on: children skip formulae; off: children stay live / may own own groups
- [x] Empty buffer never freezes; id 0 membership thaws correctly
- [x] Namespace: non-WE cannot claim 0x0000 / forbidden band; fifth ns claim rejected
- [x] Editor selection bypass does not clear Frozen tag; ForceReload does not clear Frozen
- [x] XML: omit updateGroup when empty; load round-trip; propagating-ancestor child buffer warn
- [x] Notes filed (playtest log or task Other Notes) with pass/fail per row
- [x] Compile + in-game smoke completed with user

---

## Implementation Notes

1. Use a small authored layout fixture covering multi-id + propagate on/off
2. Call RefreshGroup / RefreshGroupByMask from a temp debug path or dependent mod stub if needed
3. Record results in task Other Notes
4. Catalog: 10-research-gaps-and-next.md PSL-08
5. DEBUG DebugController + DebugService: refreshUpdateGroups, refreshUpdateGroupByMask, formulaeUnfreezeAll, isFormulaeFrozen
6. Fixture BelzontWE.Tests/Fixtures/PSL08-Smoke-MultiGroup.xml
7. Playtest matrix RefsLibrary/.../11-psl-08-playtest-matrix.md
8. Unit: non-WE cannot claim ns 0x0000; fifth ns claim rejected

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Partial feature landings leave false confidence | medium | DoD checklist rows; retest after each fix |

---

## Related Tasks

### Depends on

- #0126
- #0127
- #0128
- #0129
- #0130
- #0131
- #0132

### Is dependent for



### Groups with

- PSL-01
- PSL-02
- PSL-03
- PSL-04
- PSL-05
- PSL-06
- PSL-07

## Other Notes

Epic psl-layout. Size M. Order 8. Depends PSL-01…07. Backlog N — ready for next sprint after prerequisites. Do not start sprint now.
