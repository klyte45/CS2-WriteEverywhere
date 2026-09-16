**End time:** 2026-09-16 01:46 -0300
**Start time:** 2026-09-16 01:37 -0300
# [0130] PSL-05-Bridge-namespace-RefreshGroup-ByMask-thaw-ModData-unfreeze

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091518_pseudo-static-layout/06-refresh-group-command-and-bridge.md
RefsLibrary/2026091518_pseudo-static-layout/05-skip-and-tree-shortcircuit-design.md
RefsLibrary/2026091518_pseudo-static-layout/02-psl-concept-and-lifecycle.md
RefsLibrary/2026091518_pseudo-static-layout/10-research-gaps-and-next.md (PSL-05)
BelzontWE/Bridge/TemplatesManagementBridge.cs
BelzontWE/WEModData.cs

## User Story

> Acting as **a mod developer integrating with WE**, I want **namespace registration, group registration, RefreshGroup / RefreshGroupByMask thaw, and a ModData unfreeze-all button**, so that I **mods can own id namespaces safely and thaw layouts by exact id or mask without fighting the formulae phase, and players can force a global unfreeze from settings**.

---

## Background

Fifth task of epic psl-layout (catalog 10 PSL-05). Bridge namespace ownership map ushort→Assembly|null; RegisterUpdateGroupNamespace then RegisterUpdateGroup; reserved ns checks; max 4 ns per Assembly. RefreshGroup enqueues (id, 0xffffffff); RefreshGroupByMask(b,f) enqueues (b,f) into same NativeHashSet; single-pass ScheduleParallel thaw disables WEFormulaeFrozen. WEModData SettingsUIButton in kLayoutDefaultSection (beside PrefabLayoutsRefresh) force-disables all Frozen. Unregister API out of scope (gap #6). No immediate DirtyFormulae on thaw.

---

## Definition of Ready (DoR)

- [ ] PSL-01 [0126] WEFormulaeFrozen + buffer exist
- [ ] PSL-03 [0128] enable path exists (thaw pairs with freeze)
- [ ] Existing Bridge reverse-patch pattern understood (TemplatesManagementBridge)
- [ ] RefsLibrary 06 accepted

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] RegisterUpdateGroupNamespace(Assembly, ushort) with ownership by Assembly reference; ≤4 distinct ns per Assembly; idempotent same-Assembly re-register
- [x] Reserved: 0x0000 WE-only; 0xF450 AddressesCS2; 0xF451 ExtendedTransportManager; 0xF452–0xF45F null/forbidden; short name only for restricted checks
- [x] RegisterUpdateGroup rejects if ns not owned by caller Assembly
- [x] RefreshGroup(params uint[]) and RefreshGroupByMask(uint b, uint f) are distinct APIs
- [x] Pending conditions in NativeHashSet of (b,f); exact ids stored as (id, 0xffffffff); single-pass job disables Frozen on (g & f) == b
- [x] Thaw not phase-locked; system-owned JobHandle not folded into state.Dependency; no force DirtyFormulae / nextUpdateFrame=0
- [x] WEModData FormulaeUnfreezeAll (or final name) button in kSourcesTab/kLayoutDefaultSection disables all enabled WEFormulaeFrozen; buffers unchanged; settings i18n via *_entries.txt
- [x] Compile succeeds after user builds solution

---

## Implementation Notes

1. BelzontWE/Bridge new UpdateGroupBridge / PseudoStaticLayoutBridge
2. Thaw system: Complete private handle; ScheduleParallel over enabled Frozen + buffer query
3. Seed forbidden ns null entries at init
4. ModData button next to PrefabLayoutsRefresh / ModulesSublayoutsRefresh
5. i18n: BelzontWE/i18n/psl_entries.txt (or similar) for settings labels — never edit i18n.csv
6. Catalog: 06-refresh-group-command-and-bridge.md; 02 ModData button
7. UpdateGroupBridge: RegisterUpdateGroupNamespace/RegisterUpdateGroup/RefreshGroup/RefreshGroupByMask (+ GetRegisteredUpdateGroups)
8. WEUpdateGroupRegistry: ushort→Assembly|null map, forbidden 0xF452–0xF45F, WE auto-claims 0x0000, ≤4 ns/Assembly, first-wins group labels
9. WEUpdateGroupSystem EndFrame: NativeHashSet pending (b,f); ScheduleParallel thaw; private JobHandle; UnfreezeAll for ModData
10. WEModData FormulaeUnfreezeAll in kLayoutDefaultSection; i18n/psl_entries.txt ::L/::D
11. Validated; i18n merged by human into csv/xlsm

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Callers confuse mask API with two exact ids | medium | Distinct RefreshGroupByMask name; document two-arg exact as RefreshGroup(new[]{a,b}) |
| HashSet iteration cost under large pending sets | low | HashSet dedupe; Frozen scan dominates cost |

---

## Related Tasks

### Depends on

- #0126
- #0128

### Is dependent for

- #0132
- #0133

### Is related to

- #0127

### Groups with

- PSL-03
- PSL-07
- PSL-08

## Other Notes

Epic psl-layout. Size L. Order 5. Depends PSL-01 + PSL-03. Backlog N. Gap #6 unregister deferred.
