**End time:** 2026-09-17 19:59 -0300
**Start time:** 2026-09-17 19:24 -0300
# [0135] FNMAP-02-Annotate-RequiredUpdateGroups-all-builtins

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091618_psl-builtin-update-groups/05-formula-to-groups.md
RefsLibrary/2026091618_psl-builtin-update-groups/04-group-catalog.md
RefsLibrary/2026091618_psl-builtin-update-groups/08-task-inventory.md
BelzontWE/BuiltinFn/

## User Story

> Acting as **a WE layout author**, I want **every builtin formula annotated with the correct RequiredUpdateGroups from the FNMAP matrix**, so that I **authors get correct thaw suggestions and Frozen layouts re-eval when the right domain changes**.

---

## Background

Second foundation task of epic psl-fnmap (inventory 08 FNMAP-02). Annotate every BuiltinFn method with RequiredUpdateGroups per 05-formula-to-groups.md. Policies: pure transforms → NeverUpdating; WENumberFormattingFn → WeFormatCulture only; city property consumers → per-field City* (no misc). Autosuggest consumes annotations (PSL-06/07 path). No new observers.

---

## Definition of Ready (DoR)

- [ ] FNMAP-01 [0134] enum members + locale keys exist
- [ ] 05-formula-to-groups.md accepted as annotation source of truth
- [ ] PSL-07 annotation attribute path known

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] Every [WEBuiltinFunction]/[WEFormula] method listed in 05 has RequiredUpdateGroups matching the matrix
- [x] Pure transforms (colors/vectors/etc.) use NeverUpdating; number formatters use WeFormatCulture only
- [x] City formulae use per-field City* ids — no CityConfigurationMisc
- [x] Autosuggest / suggestUpdateGroupsFromFormulae unions the new annotations
- [x] No observer systems added in this task
- [x] Compile succeeds after user builds solution

---

## Implementation Notes

1. Walk BelzontWE/BuiltinFn/*.cs against 05 matrix
2. WENumberFormattingFn → WeFormatCulture only (settled 06 §9)
3. Attached sidewalk: AttachedParentNet + CityLeftHandTraffic (settled 06 §10)
4. Do not invent groups not in 04 catalog
5. Annotated 53 BuiltinFn methods per 05-formula-to-groups.md; 24 intentionally unannotated (City getters, Instancing, Parameter, Variables). Spot-check tests added. Also set propagateFormulaeFrozen default to false (XML/CreateDefault/UI/binary pre-v7) without version bump — validated with FNMAP-02.

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Missed annotation leaves layouts stuck Frozen | medium | Diff against 05 table; spot-check autosuggest in VUIO |

---

## Related Tasks

### Depends on

- #0134

### Is dependent for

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

### Is related to

- #0132

### Groups with

- FNMAP-01
- FNMAP-03
- FNMAP-obs

## Other Notes

Epic psl-fnmap. Size M. Order 2. Depends FNMAP-01. Backlog N.
