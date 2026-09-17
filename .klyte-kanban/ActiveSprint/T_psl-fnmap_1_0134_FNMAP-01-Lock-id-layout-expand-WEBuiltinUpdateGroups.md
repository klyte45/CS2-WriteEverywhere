**End time:** 2026-09-17 19:24 -0300
**Start time:** 2026-09-16 22:58 -0300
# [0134] FNMAP-01-Lock-id-layout-expand-WEBuiltinUpdateGroups

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091618_psl-builtin-update-groups/00-README.md
RefsLibrary/2026091618_psl-builtin-update-groups/01-id-layout-feature-event.md
RefsLibrary/2026091618_psl-builtin-update-groups/04-group-catalog.md
RefsLibrary/2026091618_psl-builtin-update-groups/06-research-gaps.md
RefsLibrary/2026091618_psl-builtin-update-groups/08-task-inventory.md
BelzontWE/Systems/WEBuiltinUpdateGroups.cs

## User Story

> Acting as **a WE layout author / mod developer**, I want **a locked feature/event id layout and the full WEBuiltinUpdateGroups catalog with locale keys**, so that I **every builtin Refresh group has a stable hex id and picker label before annotations and observers land**.

---

## Background

First foundation task of epic psl-fnmap (inventory 08 FNMAP-01). Expand WEBuiltinUpdateGroups from NeverUpdating/DayNightEffect stub to the full catalog in RefsLibrary 04 using the 8+8 feature/event layout (01). Keep ids 0 and 1. RegisterBuiltins must enumerate all members. Pending i18n via updateGroups_builtin_entries.txt (never edit CSV). Document family mask 0xFFFFFF00 and NeverUpdating/feature-0 collision hazard (06 §7). No formula annotations (FNMAP-02) and no observers in this task.

---

## Definition of Ready (DoR)

- [ ] RefsLibrary 2026091618_psl-builtin-update-groups pack reviewed for catalog ids
- [ ] PSL-07 [0132] WEBuiltinUpdateGroups stub + RegisterBuiltins path exists
- [ ] i18n pending-entries workflow known (7-col *_entries.txt)

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] WEBuiltinUpdateGroups keeps NeverUpdating=0 and DayNightEffect=1; all other catalog members added with exact hex from 04-group-catalog.md
- [x] 8+8 layout (feature bits 15..8, event 7..0) and family mask 0xFFFFFF00 documented in code or catalog comment
- [x] RegisterBuiltins enumerates every enum member into WE ns 0x0000
- [x] One pending i18n row per id in updateGroups_builtin_entries.txt (7 columns)
- [x] No RequiredUpdateGroups annotation sweep and no new observers in this task
- [x] Compile succeeds after user builds solution

---

## Implementation Notes

1. Edit BelzontWE/Systems/WEBuiltinUpdateGroups.cs — exact values from 04
2. Avoid family-mask thaw of feature 0x00 matching NeverUpdating (06 §7)
3. Append BelzontWE/i18n/updateGroups_builtin_entries.txt — never edit i18n.csv
4. Cross-check 08-task-inventory.md FNMAP-01 deliverables
5. Validated: full WEBuiltinUpdateGroups catalog + FamilyMask; i18n via kcs2m_i18n_master_append (builtin labels already in master; added updateGroups.unsetGroup + locale fills); VUIO PopupSearchField add UX with alpha-sorted suggestions, table labels without redundant hex, unset placeholder for unregistered ids.

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Builtin id churn after layouts ship | medium | Lock hex table in 04; never silent renumber |
| Family ByMask(0, 0xFFFFFF00) thaws NeverUpdating members | medium | Document avoidance; never document family thaw for feature 0 |

---

## Related Tasks

### Depends on

- #0132

### Is dependent for

- #0135
- #0136
- #0137
- #0138
- #0139
- #0140
- #0141
- #0142
- #0143
- #0144
- #0145
- #0146
- #0147
- #0148

### Groups with

- FNMAP-02
- FNMAP-03
- FNMAP-obs

## Other Notes

Epic psl-fnmap. Size M. Order 1. Backlog N — ready for next sprint pull. Do not start sprint in this registration.
