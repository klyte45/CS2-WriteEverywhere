**End time:** 2026-09-16 01:37 -0300
**Start time:** 2026-09-16 01:09 -0300
# [0129] PSL-04-XML-binary-updateGroup-propagate-round-trip

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091518_pseudo-static-layout/09-serialization-and-xml.md
RefsLibrary/2026091518_pseudo-static-layout/03-update-group-id-type-tradeoffs.md
RefsLibrary/2026091518_pseudo-static-layout/10-research-gaps-and-next.md (PSL-04)
BelzontWE/IO/WETextDataXml.cs
BelzontWE/IO/WETextDataXmlTree.cs
BelzontWE/Utils/WEXmlExtensions.cs
BelzontWE/Utils/WELayoutUtility.cs

## User Story

> Acting as **a WE layout author**, I want **update groups and freeze-propagation flag round-tripped in layout XML/binary**, so that I **PSL membership and propagate choice survive save/load and layout export without inventing a new wrapper schema**.

---

## Background

Fourth task of epic psl-layout (catalog 10 PSL-04). Persist update-group buffer and propagateFormulaeFrozen. XML uses repeating sibling updateGroup elements with 0x + 8 hex digits (no wrapper, no g children). Omit all updateGroup when empty. Binary versioned uint sequence. On load warn + ignore child buffer under propagating ancestor path. WEFormulaeFrozen never in XML.

---

## Definition of Ready (DoR)

- [ ] PSL-01 [0126] ECS fields exist
- [ ] WETextDataXml / WETextDataXmlTree / WEXmlExtensions patterns understood
- [ ] RefsLibrary 09 XML mapping accepted

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] Repeating XmlElement updateGroup on node DTO; write/read hex 0x######## including 0x00000000
- [x] Empty buffer omits all updateGroup elements
- [x] propagateFormulaeFrozen on TransformXml; default true; missing on read → true
- [x] WEXmlExtensions / WELayoutUtility round-trip buffer + propagate
- [x] WEFormulaeFrozen never exported
- [x] Compile succeeds after user builds solution
- [x] Child updateGroup always applied on materialize (never stripped under propagating ancestor)
- [x] Unit tests: empty omit; round-trip including 0x00000000; propagate default true

---

## Implementation Notes

1. Mirror XmlElement variable / children repeating pattern
2. Shared hex parse/format helpers for UI later
3. Do not put groups on TransformXml except propagate flag
4. Catalog: 09-serialization-and-xml.md
5. WETextDataXmlTree: repeating updateGroup string[] + ShouldSerialize omit; binary v2 raw uint sequence; FromEntity via WEUpdateGroup.GetIds
6. TransformXml: propagateFormulaeFrozen default true (XML DefaultValue + binary v7); WEXmlExtensions map both ways (null → true)
7. WELayoutUtility: parse/SetIds on EM+ECB paths; warn+ignore child groups under propagating ancestor; nextPropagating = propagate && (under || applied.Length>0)
8. WEUpdateGroupIdFormatting + WEUpdateGroup.SetIds(ECB); tests in WEUpdateGroupSerializationTests
9. Layout spawn always SetIds from XML updateGroup (no drop under propagating ancestor); propagateFormulaeFrozen copied only via Transform ToComponent; RefsLibrary 09 updated
10. Validated; closing with includeWholeRepo auto-commit (RefsLibrary excluded)

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Accidental wrapper updateGroups/g shape breaks layout author expectation | medium | DoD + unit test for omit/round-trip; reject wrapper shape in review |
| False-positive child-buffer warns when propagate is off | medium | Warn only when propagate chain reaches child; allow when propagate false |

---

## Related Tasks

### Depends on

- #0126

### Is dependent for

- #0133

### Is related to

- #0127

### Groups with

- PSL-01
- PSL-06
- PSL-08

## Other Notes

Epic psl-layout. Size M. Order 4. Depends PSL-01. Backlog N.
