**Start time:** 2026-09-18 00:57 -0300
# [0148] FNMAP-obs-0x15-Named-entity-MeshColor

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091618_psl-builtin-update-groups/07-observer-placement/feature-0x15-named-mesh.md
BelzontWE/BuiltinFn/WEUtitlitiesFn.cs

## User Story

> Acting as **a WE layout author**, I want **entity-scoped EntityDisplayName and MeshColorChannels Refresh plus reliance on GameLocale for translations**, so that I **display-name and mesh-color layouts thaw for the named/mesh entity without city-wide locale fan-out**.

---

## Background

E Refresh FNMAP-obs-0x15 Named/MeshColor. LOCKED: no ECS Updated/Event observers. EntityDisplayName = Harmony on NameSystem.SetCustomName. MeshColorChannels = Harmony or postfix next to mesh-color writer. Locale stays 0x02 G.

---

## Definition of Ready (DoR)

- [ ] FNMAP-03 [0136] entity Refresh + NamedMesh binders
- [ ] FNMAP-01/02 [0134]/[0135] EntityDisplayName / MeshColorChannels
- [ ] FNMAP-obs-0x02 [0139] GameLocale present or explicitly waived for playtest
- [ ] feature-0x15-named-mesh.md Settled table accepted

---

## Acceptance Criteria / Definition of Done (DoD)

- [ ] Harmony postfix NameSystem.SetCustomName → EnqueueExact(namedEntity, EntityDisplayName) with Controller remap as binder requires
- [ ] MeshColorChannels observer UpdateAfter MeshColorSystem (phase confirmed via kcs2m); Refresh entity when any MeshColor index changes
- [ ] Locale name thaw relies on FNMAP-obs-0x02 GameLocale — not per-entity fan-out on locale switch
- [ ] No extra binder tests beyond FNMAP-03 domain rows for off-geometry GetEntityName in v1
- [ ] Compile succeeds after user builds solution

---

## Implementation Notes

1. Confirm MeshColorSystem SystemUpdatePhase at implement via kcs2m
2. GetEntityName annotations list both EntityDisplayName and GameLocale
3. E hook lock: Harmony/setter or writer-adjacent EnqueueExact only for 0x15.

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Wrong MeshColorSystem phase misses updates | low | Confirm phase via kcs2m before UpdateAfter registration |

---

## Related Tasks

### Depends on

- #0136
- #0134
- #0135
- #0139

### Is dependent for



### Is related to

- #0143

### Groups with

- FNMAP-obs-E

## Other Notes

Epic psl-fnmap. Size M. Entity. Order E15. Blocked on FNMAP-03; soft 0x02. Backlog N.
