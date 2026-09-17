# [0149] FNMAP-04-Bridge-RegisterFormulaRequiredUpdateGroups

**Developed by:** 

## Reference

BelzontWE/Bridge/UpdateGroupBridge.cs
BelzontWE/Utils/WEUpdateGroupFormulaAnnotations.cs
BelzontWE/BuiltinFn/WEBuiltinAttributes.cs
BelzontWE/Utils/WEFormulaeHelper.cs (FindAvailableStaticFormulaMethod)
BelzontWE/IO/WEStaticMethodDesc.cs
RefsLibrary/2026091518_pseudo-static-layout/07-default-groups-and-formula-hooks.md

## User Story

> Acting as **a third-party mod author exposing WE formula methods**, I want **a UpdateGroupBridge API to register RequiredUpdateGroups for my formula methods via parameters**, so that I **mod formulae can drive correct thaw suggestions and Frozen re-eval without a hard BelzontWE attribute dependency**.

---

## Background

Autosuggest unions RequiredUpdateGroups from [WEFormula] via WEUpdateGroupFormulaAnnotations reflection. Mod formula methods are discovered by signature/namespace scan but cannot attach update-group metadata without referencing WEFormulaAttribute (hard DLL dependency). UpdateGroupBridge today only registers namespaces/groups and RefreshGroup — no formula-metadata registration. Add a bridge API so soft-dependent mods pass the same data the annotation path would have provided, as method parameters.

---

## Definition of Ready (DoR)

- [ ] FNMAP-02 [0135] annotation + CollectRequiredGroups path understood
- [ ] UpdateGroupBridge reverse-patch pattern known
- [ ] Mod formula discovery (FilterAvailableMethodsForFormulae / .Formulas namespace) known

---

## Acceptance Criteria / Definition of Done (DoD)

- [ ] UpdateGroupBridge exposes a registration API (params identify formula method + RequiredUpdateGroups uint[]) without requiring mods to reference WEFormulaAttribute
- [ ] Registered entries are consumed by WEUpdateGroupFormulaAnnotations / suggestUpdateGroupsFromFormulae the same way attribute metadata is (union into suggestions)
- [ ] Overwrite / replace semantics for re-register of the same method are defined and tested
- [ ] Does not require hard dependency on BelzontWE types beyond reverse-patch bridge call pattern
- [ ] Unit or bridge-style tests cover register → collect path
- [ ] Compile succeeds after user builds solution

---

## Implementation Notes

1. Extend UpdateGroupBridge with e.g. RegisterFormulaRequiredUpdateGroups(Assembly, className, methodName, uint[] groups) — or MethodInfo + groups if safe under reverse-patch; prefer string identity matching &Class;Method tokens
2. Store registrations in a side map consulted by WEUpdateGroupFormulaAnnotations when MethodInfo has no/empty WEFormulaAttribute.RequiredUpdateGroups (attribute wins on conflict — document)
3. Keep Obsolete reverse-patch guidance on bridge class
4. Optional: clear/unregister API if needed for hot reload
5. Do not invent new update-group ids here — mods register their own ns via existing RegisterUpdateGroup*

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Double source of truth (attribute vs bridge) conflicts | medium | Attribute takes precedence; document override rules; tests for both paths |
| Method identity mismatch (overload / nested type) skips registration | low | Match FindAvailableStaticFormulaMethod naming; reject ambiguous overloads or require full signature key |

---

## Related Tasks

### Depends on

- #0135

### Is dependent for



### Is related to

- #0132

### Groups with

- FNMAP-01
- FNMAP-02
- FNMAP-03

## Other Notes

Epic psl-fnmap. Size S–M. Soft-depends FNMAP-02 for collector path. Sprint_017 add.
