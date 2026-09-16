**End time:** 2026-09-16 01:05 -0300
**Start time:** 2026-09-16 00:54 -0300
# [0127] PSL-02-DrawTree-formulaeFrozen-propagate-gate

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091518_pseudo-static-layout/02-psl-concept-and-lifecycle.md
RefsLibrary/2026091518_pseudo-static-layout/05-skip-and-tree-shortcircuit-design.md
RefsLibrary/2026091518_pseudo-static-layout/01-current-formulae-update-pipeline.md
RefsLibrary/2026091518_pseudo-static-layout/10-research-gaps-and-next.md (PSL-02)
BelzontWE/Systems/WEPreCullingSystem.cs

## User Story

> Acting as **a WE layout author**, I want **DrawTree to skip formulae dirty when Frozen (with optional non-propagation to children) without skipping draw**, so that I **PSL branches stop recalculating formulae while still drawing, and authors can keep live children under a frozen parent when desired**.

---

## Background

Second task of epic psl-layout (catalog 10 PSL-02). Add DrawTree inheritedFormulaeFrozen param. Set formulaeFrozen from inheritance or local enabled WEFormulaeFrozen + non-empty buffer. Skip CheckForUpdates (and first-visit DirtyFormulae edges) when frozen unless editor selection bypass. Recurse with inheritedFormulaeFrozen = formulaeFrozen && transform.propagateFormulaeFrozen. Never early-return DrawTree for Frozen — draw and child walk continue. Close gaps #1, #5, #7 as far as code allows.

---

## Definition of Ready (DoR)

- [ ] PSL-01 [0126] buffer + WEFormulaeFrozen + propagateFormulaeFrozen landed
- [ ] WEPreCullingSystem.DrawTree / CheckForUpdates understood
- [ ] RefsLibrary 02 + 05 accepted

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] DrawTree takes inheritedFormulaeFrozen (default false) and computes visit formulaeFrozen per pack 02/05
- [x] CheckForUpdates skipped when formulaeFrozen and not editor bypass
- [x] First-visit DirtyFormulae path and GameProp inline dirty honour formulaeFrozen / bypass
- [x] Children receive inheritedFormulaeFrozen only when propagateFormulaeFrozen is true
- [x] No early-return / hide of Frozen entities in DrawTree
- [x] Editor bypass rule locked (selected sub-entity vs subtree — gap #5) and implemented
- [x] Placeholder / template / GameProp children behave correctly with propagate on and off (gap #7 smoke)
- [x] Compile succeeds after user builds solution

---

## Implementation Notes

1. Edit BelzontWE/Systems/WEPreCullingSystem.cs DrawTree signature and all recursive call sites
2. Gate every CheckForUpdates / first-visit dirty site with skipFormulaeDirty
3. Read BufferLookup for update groups + HasEnabledComponent WEFormulaeFrozen
4. Read Transform.propagateFormulaeFrozen when passing to children
5. Do not disable Frozen on ForceReload / MarkItemDirty / EnqueueModification
6. Catalog: 05-skip-and-tree-shortcircuit-design.md; 02 inheritance
7. DrawTree(+inheritedFormulaeFrozen): visit formulaeFrozen from inheritance OR (non-empty WEUpdateGroup + enabled WEFormulaeFrozen); skipFormulaeDirty = frozen && !(editor && selectedSubEntity); children get formulaeFrozen && transform.propagateFormulaeFrozen
8. Gap #5 locked: editor bypass = selected sub-entity only (mirrors GameProp forceEditorRefresh) — not full CurrentEntity subtree
9. Gated: first-visit DirtyFormulae, MustDraw-false CheckForUpdates, all type branches incl. Matrix/Placeholder/WhiteCube/WhiteTexture/default, GameProp inline dirty
10. Lookups: BufferLookup<WEUpdateGroup> + ComponentLookup<WEFormulaeFrozen> on job; RefsLibrary 05+10 gap #5 updated
11. Product committed 6fba433; in-game smoke deferred until XML/UI (PSL-04/06) — code review accepted for DoD gap #7

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Missed first-visit DirtyFormulae path keeps dirtying Frozen trees | medium | Audit all CheckForUpdates / first-visit sites in DoD; log if missed |
| Wrong editor bypass scope (entity-only vs subtree) | medium | Lock gap #5 in DoD; playtest both modes in PSL-08 |

---

## Related Tasks

### Depends on

- #0126

### Is dependent for

- #0128
- #0133

### Groups with

- PSL-01
- PSL-03
- PSL-08

## Other Notes

Epic psl-layout. Size L. Order 2. Depends PSL-01. Backlog N — ready for next sprint.
