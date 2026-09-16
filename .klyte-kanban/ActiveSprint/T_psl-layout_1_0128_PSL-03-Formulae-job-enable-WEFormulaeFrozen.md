**End time:** 2026-09-16 01:09 -0300
**Start time:** 2026-09-16 01:05 -0300
# [0128] PSL-03-Formulae-job-enable-WEFormulaeFrozen

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091518_pseudo-static-layout/02-psl-concept-and-lifecycle.md
RefsLibrary/2026091518_pseudo-static-layout/05-skip-and-tree-shortcircuit-design.md
RefsLibrary/2026091518_pseudo-static-layout/10-research-gaps-and-next.md (PSL-03)
BelzontWE/Templates/WETemplateUpdateSystem.cs

## User Story

> Acting as **a WE layout author**, I want **successful formulae evaluation to enable the freeze tag when update groups are configured**, so that I **a layout becomes pseudo-static after one successful eval until an external thaw**.

---

## Background

Third task of epic psl-layout (catalog 10 PSL-03). After successful formulae evaluation on a branch with non-empty update-group buffer, add WEFormulaeFrozen if missing and enable it. Do not enable when buffer empty/missing. Thaw/disable is out of scope (PSL-05).

---

## Definition of Ready (DoR)

- [ ] PSL-01 [0126] WEFormulaeFrozen + buffer exist
- [ ] WETemplateUpdateSystem / WEUpdateFormulaesJob path understood
- [ ] PSL-02 may land in parallel but freeze enable should respect non-empty buffer only

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] WEUpdateFormulaesJob (or equivalent) enables WEFormulaeFrozen after successful eval when update-group buffer Length > 0
- [x] Never enables Frozen when buffer missing or empty
- [x] Adds component once if absent then enables; later success only enables
- [x] Does not clear or write update-group buffer
- [x] Compile succeeds after user builds solution

---

## Implementation Notes

1. BelzontWE/Templates/WETemplateUpdateSystem.cs formulae job
2. Use EnabledRefRW / AddComponent pattern consistent with DirtyFormulae
3. Only on the entity that owns the buffer (branch), not descendants
4. Catalog: 02 lifecycle; 05 job side
5. WEUpdateFormulaesJob: after successful eval + DirtyFormulae clear, if TryGetBuffer WEUpdateGroup Length>0 then AddComponent WEFormulaeFrozen if missing and SetComponentEnabled true via ECB
6. Does not touch buffer contents; empty/missing buffer never enables Frozen; thaw remains PSL-05
7. Validated; product committed with WEUpdateFormulaesJob freeze enable

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Enabling Frozen on empty buffer | low | Guard Length > 0 before enable; ignore stray enabled tag when empty in DrawTree (PSL-02) |

---

## Related Tasks

### Depends on

- #0126

### Is dependent for

- #0130
- #0133

### Groups with

- PSL-01
- PSL-02
- PSL-05

## Other Notes

Epic psl-layout. Size S. Order 3. Depends PSL-01. Can parallel PSL-02 after 01. Backlog N.
