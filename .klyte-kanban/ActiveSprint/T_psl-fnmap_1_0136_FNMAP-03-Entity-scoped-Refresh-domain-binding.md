**End time:** 2026-09-17 20:05 -0300
**Start time:** 2026-09-17 19:59 -0300
# [0136] FNMAP-03-Entity-scoped-Refresh-domain-binding

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091618_psl-builtin-update-groups/02-global-vs-entity-bounded.md
RefsLibrary/2026091618_psl-builtin-update-groups/03-entity-refresh-api.md
RefsLibrary/2026091618_psl-builtin-update-groups/06-research-gaps.md
RefsLibrary/2026091618_psl-builtin-update-groups/08-task-inventory.md
BelzontWE/Systems/WEUpdateGroupSystem.cs
BelzontWE/Bridge/UpdateGroupBridge.cs

## User Story

> Acting as **a WE / mod developer**, I want **entity-scoped RefreshGroup / EnqueueExact plus freeze-time domain binding so thaw filters by subject entity**, so that I **entity-bounded builtin groups thaw only the layouts that read that domain entity, not the whole city**.

---

## Background

Third foundation task of epic psl-fnmap (inventory 08 FNMAP-03). Hard gate for all entity observers (0x10–0x15). Design locked in 03-entity-refresh-api.md: EnqueueExact/EnqueueMask with Entity subject (Null = global); bridge RefreshGroup(Entity,…) overloads; freeze-time WEUpdateGroupDomain B-lite binders; thaw matches Domain == Subject. Allow multiple domain rows / same GroupId different Domain (06 §6). Optional spike: buffer cost vs reverse index (06 §1).

---

## Definition of Ready (DoR)

- [ ] FNMAP-01 [0134] catalog ids exist (recommended)
- [ ] 03-entity-refresh-api.md + 02-global-vs-entity-bounded.md accepted
- [ ] PSL-05 [0130] global EnqueueExact / thaw job understood

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] WEUpdateGroupSystem.EnqueueExact(Entity subject, params uint[]) and EnqueueMask(Entity, uint b, uint f) exist; Subject=Null preserves global behaviour
- [x] UpdateGroupBridge exposes RefreshGroup(Entity,…) / RefreshGroupByMask(Entity,…) alongside existing global APIs (Obsolete + reverse-patch pattern unchanged)
- [x] On successful Frozen eval, E-scoped memberships write WEUpdateGroupDomain (or equivalent) rows via per-feature binders
- [x] Thaw job: entity conditions match only when some domain row has matching GroupId and Domain == Subject; missing domain = safe miss
- [x] Multiple domain rows allowed (same GroupId, different Domain)
- [x] DEBUG or bridge path can exercise entity Refresh without city-wide thaw
- [x] Compile succeeds after user builds solution

---

## Implementation Notes

1. Extend pending condition struct with Entity Subject
2. Binders for route/vehicle/building/company/road/named-mesh from 04/05/07 docs
3. Do not city-wide Refresh E groups
4. Spike buffer cost on busy save if unsure (06 §1) — fold into this task or note waiver
5. Entity Subject on WEUpdateGroupMaskCondition; EnqueueExact/EnqueueMask Entity overloads; UpdateGroupBridge Entity Refresh overloads; WEUpdateGroupDomain + binders at freeze; thaw filters Domain==Subject for E groups (G ignores subject); DEBUG entity refresh binders. Validated.

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Domain buffer memory cost on large layouts | medium | Profile busy save; fallback reverse-index only if needed |
| Wrong subject over-thaws or silent miss | high | DoD requires subject match; playtest entity vs global |

---

## Related Tasks

### Depends on

- #0134
- #0130

### Is dependent for

- #0143
- #0144
- #0145
- #0146
- #0147
- #0148

### Groups with

- FNMAP-01
- FNMAP-02
- FNMAP-obs-E

## Other Notes

Epic psl-fnmap. Size L. Order 3. Blocks all FNMAP-obs-0x10…0x15. Backlog N.
