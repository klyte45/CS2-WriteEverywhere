**End time:** 2026-09-17 20:30 -0300
**Start time:** 2026-09-17 20:05 -0300
# [0149] FNMAP-04-Bridge-RegisterFormulaRequiredUpdateGroups

**Developed by:** Auto <auto@kwyt.com.br>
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

WE module authors are discouraged from taking BelzontWE as a hard dependency, so they cannot apply WEFormulaAttribute / WEBuiltinFunctionAttribute defined in that assembly. Autosuggest still unions RequiredUpdateGroups from [WEFormula] on WE builtins via WEUpdateGroupFormulaAnnotations reflection; mod formula methods are discovered by signature/namespace scan but have no way to attach update-group / Formulae-category metadata without those attribute types. UpdateGroupBridge today only registers namespaces/groups and RefreshGroup. Add bridge APIs so soft-dependent mods register the same metadata: (1) register the utility/host class (mirrors [WEBuiltinFunction] on BuiltinFn types — category for picker), then (2) register each formula MethodInfo + RequiredUpdateGroups. Method registration must fail unless the MethodInfo declaring type was class-registered first. MethodInfo avoids overload/name-string mismatches; signature must match the formula scanner rules.

---

## Definition of Ready (DoR)

- [ ] FNMAP-02 [0135] annotation + CollectRequiredGroups path understood
- [ ] UpdateGroupBridge reverse-patch pattern known
- [ ] Mod formula discovery (FilterAvailableMethodsForFormulae / .Formulas namespace) known

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] UpdateGroupBridge exposes a registration API (params identify formula method + RequiredUpdateGroups uint[]) without requiring mods to reference WEFormulaAttribute
- [x] Registered entries are consumed by WEUpdateGroupFormulaAnnotations / suggestUpdateGroupsFromFormulae the same way attribute metadata is (union into suggestions)
- [x] Overwrite / replace semantics for re-register of the same method are defined and tested
- [x] Does not require hard dependency on BelzontWE types beyond reverse-patch bridge call pattern
- [x] Unit or bridge-style tests cover register → collect path
- [x] Compile succeeds after user builds solution
- [x] Primary registration overload takes MethodInfo (not class/method name strings) plus RequiredUpdateGroups uint[]
- [x] Registration validates MethodInfo against the same formula-method rules as WEFormulaeHelper.IsValidFormulaMethod / FilterAvailableMethodsForFormulae: must be static; 1 parameter, or 2 with second Dictionary<string,string>; non-void return; reject invalid MethodInfo (do not register)
- [x] Bridge exposes a second API to register the utility/host class (Type or similar) mirroring WEBuiltinFunctionAttribute — at least category (and any other fields needed for Formulae picker parity)
- [x] RegisterFormulaRequiredUpdateGroups rejects MethodInfo whose DeclaringType is not already class-registered
- [x] Class registration is a prerequisite documented for mod authors; order: class then methods

---

## Implementation Notes

1. API shape: RegisterFormulaRequiredUpdateGroups(MethodInfo method, uint[] groups) [+ optional Assembly if needed for ownership]; MethodInfo is the required identity key so overloads are unambiguous
2. Do not use className/methodName string keys for registration — those recreate FindAvailableStaticFormulaMethod overload ambiguity
3. Store registrations keyed by MethodInfo (or stable MethodHandle/token) in a side map; WEUpdateGroupFormulaAnnotations consults the map when the method has no/empty WEFormulaAttribute.RequiredUpdateGroups (attribute path remains for first-party WE builtins; bridge is the supported path for soft-dep module authors)
4. Keep Obsolete reverse-patch guidance on UpdateGroupBridge
5. Optional: clear/unregister API if needed for hot reload
6. Do not invent new update-group ids here — mods register their own ns via existing RegisterUpdateGroup*
7. Validate MethodInfo before storing: reuse or mirror WEFormulaeHelper.IsValidFormulaMethod (param count/shape, non-void return, not generic, first param not by-ref-like) plus require m.IsStatic (scanner already only enumerates BindingFlags.Static|Public)
8. Prefer extracting a shared public/internal helper used by both the scanner and the bridge so rules cannot drift
9. Tests: reject instance methods, void returns, wrong second-param type, and accept valid 1-arg / 2-arg Dictionary signatures
10. Add RegisterFormulaUtilityClass(Type utilityClass, string category, …) — mirror WEBuiltinFunctionAttribute.Category used by WEStaticMethodDesc.From for Formulae source/weCategory
11. Formula method register looks up DeclaringType in the class registry; if missing, return false and do not store groups
12. Class + method registries are the soft-dep equivalent of [WEBuiltinFunction] + [WEFormula]; first-party builtins keep attributes
13. Optional: unregister class clears or orphans method entries — define and test
14. Also corrected FNMAP-03 thaw: missing domain subject/rows for E-scoped membership → global-like unfreeze (not safe miss); updated RefsLibrary 03-entity-refresh-api.md
15. API: RegisterFormulaUtilityClass(Type, category) then RegisterFormulaRequiredUpdateGroups(MethodInfo, uint[]); UnregisterFormulaUtilityClass clears class + methods
16. Shared WEFormulaeHelper.IsRegisterableFormulaMethod; WEUpdateGroupFormulaBridgeRegistry side maps; annotations prefer attribute then bridge; WEStaticMethodDesc.From uses bridge category
17. Category on WEBuiltinFunction / RegisterFormulaUtilityClass is a full i18n key (WEFormulaCategoryI18n.*); UI translate_formulaCategory accepts full keys; added missing BelzontWE.Colors locale

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| WE module authors must not hard-depend on BelzontWE, so they cannot apply annotation types defined there — attribute-based RequiredUpdateGroups is unavailable to them | high | Bridge registration with MethodInfo + uint[] groups via reverse-patch; never require mods to reference WEFormulaAttribute |
| String class/method identity can miss or hit the wrong overload | low | Require MethodInfo as the registration parameter (not class/method name strings) so the exact overload is bound |
| Mods pass a MethodInfo that is not a WE formula candidate (instance, void, bad arity) | medium | Validate against IsValidFormulaMethod (+ static) at register time; return false / no-op; unit-test reject paths |
| Method registered without host class → picker/category metadata missing or inconsistent with BuiltinFn annotation model | medium | Require prior RegisterFormulaUtilityClass(DeclaringType); reject method register otherwise; document call order |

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
