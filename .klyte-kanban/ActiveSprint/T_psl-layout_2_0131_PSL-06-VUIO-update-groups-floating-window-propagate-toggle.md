**End time:** 2026-09-16 02:56 -0300
**Start time:** 2026-09-16 01:46 -0300
# [0131] PSL-06-VUIO-update-groups-floating-window-propagate-toggle

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091518_pseudo-static-layout/09-serialization-and-xml.md
RefsLibrary/2026091518_pseudo-static-layout/07-default-groups-and-formula-hooks.md
RefsLibrary/2026091518_pseudo-static-layout/04-naming-conventions.md
RefsLibrary/2026091518_pseudo-static-layout/10-research-gaps-and-next.md (PSL-06)
_Frontends/UI/k45-we-vuio/src/toolOptions/WELayoutVariablesView.tsx
_Frontends/UI/k45-we-vuio/src/toolOptions/WriteEverywhereToolOptions.tsx

## User Story

> Acting as **a WE layout author**, I want **a dedicated floating window to show/add/remove update groups plus a Transform control for freeze propagation**, so that I **I can manage several update groups and choose whether freeze reaches children without leaving the world picker tool**.

---

## Background

Sixth task of epic psl-layout (catalog 10 PSL-06). Dedicated floating window (Portal + Panel + k45_we_floatingSettingsPanel) for list/add/remove update groups — peer to Variables/Instancing/Appearance. Toggle from WriteEverywhereToolOptions. Transform UI toggle for propagateFormulaeFrozen. Inherited disable when freeze propagates to current item. Registered picker + hex + formula annotation autosuggest/union. Decide gap #4 (auto-remove suggested groups when formula removed) in this task. i18n via *_entries.txt only.

---

## Definition of Ready (DoR)

- [ ] PSL-01 [0126] controller bindings for buffer + propagate exist
- [ ] PSL-04 [0129] recommended for save/load during UI testing but not hard-blocked for window shell
- [ ] VUIO floating panel patterns (WELayoutVariablesView) understood
- [ ] RefsLibrary 09 UI surface accepted

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] Floating update-groups window opens/closes from tool options like Variables/Instancing
- [x] Window lists membership (label and/or hex); add via registered picker and/or arbitrary hex; remove per row
- [x] Transform propagate freeze toggle visible and bound (default on)
- [x] When inherited freeze reaches current item: local group editor disabled + inherited indicator
- [x] Annotation autosuggest/auto-union wired or stubbed behind clear API ready for PSL-07 builtins
- [x] Gap #4 decision recorded and implemented (or explicitly deferred with no silent remove)
- [x] New strings in *_entries.txt for en-US and pt-BR; no translate fallbacks for new keys; never edit i18n.csv
- [x] Frontend build succeeds (npm)

---

## Implementation Notes

1. _Frontends/UI/k45-we-vuio/src/toolOptions/ new WEUpdateGroupsView (illustrative)
2. Wire display flag in WriteEverywhereToolOptions
3. Propagate toggle on transform settings panel
4. Prefer registered labels; hex secondary
5. Catalog: 09 UI; 07 annotations; 04 copy
6. WEUpdateGroupsView floating panel + tool toggle; PropagateFormulaeFrozen on Instancing panel; InheritedFormulaeFrozen disables editor
7. listRegisteredUpdateGroups + suggestUpdateGroupsFromFormulae stub (empty until PSL-07); Gap #4 locked: no silent auto-remove
8. i18n updateGroups_entries.txt; npm build OK
9. Validated; SCSS extracted to updateGroupsWindow.scss; closing with includeWholeRepo auto-commit (RefsLibrary excluded)

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Inline multi-id UX regresses into overcrowded tool strip | medium | Match Variables panel patterns; keep membership-only in floating window |
| Autosuggest silently removes user-kept groups | low | Close gap #4 explicitly in DoD |

---

## Related Tasks

### Depends on

- #0126

### Is dependent for

- #0132
- #0133

### Is related to

- #0129
- #0127

### Groups with

- PSL-04
- PSL-07
- PSL-08

## Other Notes

Epic psl-layout. Size L. Order 6. Depends PSL-01. Soft-depends PSL-04. Backlog N.
