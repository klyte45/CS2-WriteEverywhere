**End time:** 2026-09-16 17:03 -0300
**Start time:** 2026-09-16 02:56 -0300
# [0132] PSL-07-WE-builtin-groups-formula-annotations

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091518_pseudo-static-layout/07-default-groups-and-formula-hooks.md
RefsLibrary/2026091518_pseudo-static-layout/06-refresh-group-command-and-bridge.md
RefsLibrary/2026091518_pseudo-static-layout/10-research-gaps-and-next.md (PSL-07)

## User Story

> Acting as **a WE layout author**, I want **WE built-in update groups and formula annotations that suggest those groups in the UI**, so that I **common event-driven layouts pick the right thaw groups without hand-typing opaque hex**.

---

## Background

Seventh task of epic psl-layout (catalog 10 PSL-07). WE claims namespace 0x0000 via RegisterUpdateGroupNamespace. Assign concrete builtin group ids inside 0x0000XXXX and register them with locale keys. Annotate builtin formulae with RequiredUpdateGroups (or equivalent) for UI autosuggest. Mods still own most RefreshGroup calls outside reserved ns. Close gap #3.

---

## Definition of Ready (DoR)

- [ ] PSL-05 [0130] bridge register APIs exist
- [ ] PSL-06 [0131] autosuggest hook available or agreed stub
- [ ] RefsLibrary 07 accepted

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] WE registers namespace 0x0000 with WE Assembly at init
- [x] Concrete builtin uint ids assigned and documented (public: mods start outside reserved ns / claim their own)
- [x] Builtin groups registered with locale entry keys for picker
- [x] At least one builtin formula carries RequiredUpdateGroups metadata consumed by PSL-06 autosuggest path
- [x] WE may RefreshGroup for domains it already observes when applicable
- [x] No registration of mod ids inside 0x0000–0x0000FFFF from non-WE
- [x] Compile succeeds after user builds solution

---

## Implementation Notes

1. Claim ns before any RegisterUpdateGroup
2. Keep illustrative TOD/destination ids from 07 as starting point; lock finals in DoD
3. i18n for builtin group labels via *_entries.txt
4. Catalog: 07-default-groups-and-formula-hooks.md
5. WEBuiltinUpdateGroups DayNightTod=0x1 VehicleLineDestination=0x2; RegisterBuiltins after ns claim; WEFormulaAttribute.RequiredUpdateGroups on calendar time + vehicle destination/line; suggestUpdateGroupsFromFormulae unions annotations; i18n updateGroups_builtin_entries.txt; RefsLibrary 07 locked (not in product commit)

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Builtin id churn after layouts ship | medium | Document locked table in 07 or code constants file; avoid silent renumber later |

---

## Related Tasks

### Depends on

- #0130
- #0131

### Is dependent for

- #0133

### Groups with

- PSL-05
- PSL-06
- PSL-08

## Other Notes

Epic psl-layout. Size M. Order 7. Depends PSL-05 + PSL-06. Backlog N.
