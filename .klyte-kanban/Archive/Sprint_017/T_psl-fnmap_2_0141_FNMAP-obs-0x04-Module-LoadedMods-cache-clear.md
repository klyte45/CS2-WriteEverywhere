**End time:** 2026-09-17 22:30 -0300
**Start time:** 2026-09-17 22:25 -0300
# [0141] FNMAP-obs-0x04-Module-LoadedMods-cache-clear

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091618_psl-builtin-update-groups/07-observer-placement/feature-0x04-module.md
BelzontWE/BuiltinFn/WEModuleFn.cs
WriteEverywhereCS2Mod (Paradox hook)

## User Story

> Acting as **a WE layout author**, I want **LoadedMods Refresh plus ClearModuleStates on Paradox playset/mod status changes**, so that I **IsModuleEnabled layouts thaw when the playset/mod status changes and the static module cache stays coherent**.

---

## Background

Global observer FNMAP-obs-0x04 Module/LoadedMods. Extend Paradox playset hook: ClearModuleStates + EnqueueExact(LoadedMods). Bootstrap reloadAssetsWeStuff clears + enqueue. Fix OnDispose unsubscribe. Paradox event only — document mod Refresh elsewhere. No FNMAP-03.

---

## Definition of Ready (DoR)

- [ ] FNMAP-01 [0134] LoadedMods id
- [ ] FNMAP-02 [0135] WEModuleFn annotated (preferred)
- [ ] feature-0x04-module.md Settled table accepted
- [ ] Existing WriteEverywhereCS2Mod Paradox hook known

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] API ClearModuleStates() clears WEModuleFn static cache
- [x] reloadAssetsWeStuff / playset bootstrap: clear + EnqueueExact(LoadedMods) with ?. safety
- [x] ParadoxModsDataSource.onAfterActivePlaysetOrModStatusChanged wired; OnDispose unsubscribes
- [x] No second non-Paradox hook required in v1
- [x] Compile succeeds after user builds solution

---

## Implementation Notes

1. Hook adjacent to existing reloadAssetsWeStuff in WriteEverywhereCS2Mod
2. Close 06 research gap §8 cache invalidation
3. WEModuleFn.ClearModuleStates clears static moduleStates
4. ReloadAssetsWeStuff: ClearModuleStates + EnqueueExact(LoadedMods) then existing asset reload; Paradox subscribe/unsubscribe with OnDispose
5. Remaining: compile + playtest !module toggle/playset
6. Validated: ClearModuleStates + ReloadAssetsWeStuff EnqueueExact(LoadedMods) + Paradox subscribe/OnDispose unsubscribe; compile OK.

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Leak subscription if dispose missed | medium | Fix OnDispose in this task DoD |

---

## Related Tasks

### Depends on

- #0134
- #0135

### Is dependent for



### Groups with

- FNMAP-obs-G

## Other Notes

Epic psl-fnmap. Size S. Global. Order G4. Backlog N.
