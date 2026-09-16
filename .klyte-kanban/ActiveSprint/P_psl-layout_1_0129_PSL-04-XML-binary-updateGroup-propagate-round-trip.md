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

- [ ] Repeating XmlElement updateGroup on node DTO; write/read hex 0x######## including 0x00000000
- [ ] Empty buffer omits all updateGroup elements
- [ ] propagateFormulaeFrozen on TransformXml; default true; missing on read → true
- [ ] WEXmlExtensions / WELayoutUtility round-trip buffer + propagate
- [ ] Child non-empty buffer under propagating ancestor logs warning and is ignored at runtime
- [ ] WEFormulaeFrozen never exported
- [ ] Unit tests: empty omit; round-trip including 0x00000000; propagate default; propagating-ancestor warn path
- [ ] Compile succeeds after user builds solution

---

## Implementation Notes

1. Mirror XmlElement variable / children repeating pattern
2. Shared hex parse/format helpers for UI later
3. Do not put groups on TransformXml except propagate flag
4. Catalog: 09-serialization-and-xml.md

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
