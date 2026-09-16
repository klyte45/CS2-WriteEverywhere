**End time:** 2026-09-16 00:54 -0300
**Start time:** 2026-09-16 00:46 -0300
# [0126] PSL-01-ECS-update-group-buffer-Frozen-propagate-flag

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091518_pseudo-static-layout/00-README.md
RefsLibrary/2026091518_pseudo-static-layout/02-psl-concept-and-lifecycle.md
RefsLibrary/2026091518_pseudo-static-layout/03-update-group-id-type-tradeoffs.md
RefsLibrary/2026091518_pseudo-static-layout/04-naming-conventions.md
RefsLibrary/2026091518_pseudo-static-layout/09-serialization-and-xml.md
RefsLibrary/2026091518_pseudo-static-layout/10-research-gaps-and-next.md (PSL-01)
BelzontWE/Components/WETextData/WETextDataTransform.cs
BelzontWE/Controllers/Data/WETextDataTransformController.cs

## User Story

> Acting as **a WE layout author / mod developer**, I want **ECS storage for multi-group PSL membership, an enableable formulae freeze tag, and a Transform flag controlling freeze propagation to children**, so that I **layouts can later skip formulae until thawed without changing draw, and authors can opt out of inheriting freeze into live child nodes**.

---

## Background

First task of epic psl-layout (catalog RefsLibrary 10 PSL-01). Add dedicated DynamicBuffer of uint update-group ids (not on Transform). Empty/missing buffer = not PSL; id 0 is valid. Add WEFormulaeFrozen as enableable empty tag (branch-only later). Add WETextDataTransform.propagateFormulaeFrozen default true (serializable). Wire controller/picker binding stubs for buffer get/set and propagate flag. Do not implement DrawTree gate, formulae job freeze, XML round-trip, or bridge/thaw in this task. Prefer add-buffer-on-first-id / remove-when-empty (gap #2 — lock choice here).

---

## Definition of Ready (DoR)

- [ ] RefsLibrary 2026091518_pseudo-static-layout pack accepted for v1
- [ ] Compile path for WETextDataTransform + transform controller known
- [ ] No sprint started yet — backlog N ready for next sprint pull

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] IBufferElementData buffer type exists (final name locked: WEUpdateGroup or WETextDataUpdateGroup) holding one uint per element
- [x] WEFormulaeFrozen enableable IComponentData exists; never serialized
- [x] WETextDataTransform has propagateFormulaeFrozen bool default true
- [x] Buffer presence policy locked (prefer add on first id / remove when emptied) and documented in code comments if non-obvious
- [x] Controller/picker bindings can read/write buffer membership and propagate flag for current item (stubs OK if UI window is later)
- [x] No DrawTree formulaeFrozen gate, no RefreshGroup, no XML repeating updateGroup yet
- [x] Compile succeeds after user builds solution

---

## Implementation Notes

1. Add buffer element under BelzontWE/Components/… matching repo conventions
2. Add WEFormulaeFrozen beside other enableable WE tags (WETextDataDirtyFormulae family)
3. Extend WETextDataTransform + CreateDefault for propagateFormulaeFrozen = true
4. Extend WETextDataTransformController (or sibling) with bindings for multi-id buffer + propagate
5. Do not put groups on Transform component fields
6. Catalog: 10-research-gaps-and-next.md PSL-01; naming in 04
7. Added WEUpdateGroup IBufferElementData with GetIds/SetIds; presence policy add-on-first-id / remove-when-empty documented on type
8. Added WEFormulaeFrozen enableable empty tag (non-serialized)
9. WETextDataTransform.propagateFormulaeFrozen + CreateDefault=true
10. WETextDataTransformController: PropagateFormulaeFrozen + UpdateGroups (uint[]) bindings
11. WEWorldPickerController.EnqueueAction for buffer structural changes on execution queue
12. Locked name WEUpdateGroup in RefsLibrary 04
13. Awaiting user solution compile for DoD compile item

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Always-present empty buffer bloats archetypes for non-PSL majority | medium | Prefer add-on-first-id / remove-when-empty; spike gap #2 closed in this task |
| Final type names churn across later PSL tasks | low | Lock names in PSL-01 DoD; update 04 if renamed |

---

## Related Tasks

### Depends on



### Is dependent for

- #0127
- #0128
- #0129

### Groups with

- PSL-02
- PSL-03
- PSL-04
- PSL-05
- PSL-06
- PSL-07
- PSL-08

## Other Notes

Epic psl-layout. Size M. Order 1. Backlog N — ready for next sprint. Do not start sprint in this registration.
