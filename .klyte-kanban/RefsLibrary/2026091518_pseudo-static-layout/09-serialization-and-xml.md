# Serialization, XML, and UI

*Design for later implementation. Not product code.*

## What persists

| Data | Persist? | Where |
|------|----------|-------|
| `updateGroupId` (arbitrary `uint`) | **Yes** | All Transform representations below |
| `WEFormulaeFrozen` | **No** | Runtime-only **enableable** tag; must not save |

On load: nodes start **unfrozen** (tag absent or disabled). First eligible formulae pass after load evaluates, then job enables Frozen when id ≠ 0.

## Required: `updateGroupId` on **all** Transform representations

**Settled requirement for implementation:** if the host remains `WETextDataTransform`, the field must be added and wired everywhere Transform is represented — not only the ECS struct. Omit = `0`.

| Representation | File / location | What to do |
|----------------|-----------------|------------|
| ECS component | `WETextDataTransform.cs` | Add `public uint updateGroupId;` |
| Default factory | `WETextDataTransform.CreateDefault` | Leave `0` (default) |
| XML DTO | `WETextDataXml.TransformXml` | String attribute `0x` + 8 hex digits when ≠ 0; **omit when 0**. Map to/from `uint` in ToXml/ToComponent |
| XML binary | `TransformXml.Serialize` / `Deserialize` | Bump `CURRENT_VERSION` (today **6**); write/read raw `uint`; older versions → `0` |
| Round-trip map | `WEXmlExtensions.ToXml` / `ToComponent` | Format out / parse in per hex rules |
| Layout spawn | `WELayoutUtility` / entity create paths using `CreateDefault` or `ToComponent` | Inherit via factory / XML map (no special case if those are complete) |
| Picker controller | `WETextDataTransformController` | Binding(s); UI side shows/edits 8-digit hex |
| Frontend mirror | `WorldPickerService.tsx` `WETextDataTransformController` | Same binding key(s); hex format in controls |
| Tool UI | Transform / PSL controls in VUIO | Hex entry (`0x` optional on input) + registered picker; inherited disable |
| Unit tests | `WETextDataTransformTests`, `WEXmlExtensionsTests` (where applicable) | Default `0`; XML **omits** attr when 0; writes `0x……` when non-zero; parse with/without `0x`; missing attr → 0; versioned binary deserialize |

`WEFormulaeFrozen` is **not** part of any of these representations.

If implementation later moves the field off Transform onto Main / a dedicated component, the same “all representations of **that** host” rule applies — update this checklist.

## XML mapping (settled format)

- `[XmlAttribute]` on `TransformXml` as a **string**:
  - **Write:** if `updateGroupId == 0` → **omit** the attribute. If non-zero → always `0x` + 8 hex digits, e.g. `updateGroupId="0xA1B2C3D4"`.
  - **Read:** missing / empty attribute → `0`. Otherwise accept `0x…` or bare 8-digit hex → `uint`. Explicit `0x00000000` (if ever present) also → `0`.
- Binary writer still stores raw `uint` (not the hex string).
- Shared format helpers should live near WEXmlExtensions / a small util so UI and XML stay consistent ([03](03-update-group-id-type-tradeoffs.md)).

Related files today:

- `BelzontWE/Components/WETextData/WETextDataTransform.cs`
- `BelzontWE/IO/WETextDataXml.cs` (`TransformXml`)
- `BelzontWE/IO/WETextDataXmlTree.cs`
- `BelzontWE/Utils/WEXmlExtensions.cs`
- `BelzontWE/Utils/WELayoutUtility.cs`
- `BelzontWE/Controllers/Data/WETextDataTransformController.cs`
- `_Frontends/UI/k45-we-vuio/src/services/WorldPickerService.tsx`

## Child id under ancestor (settled)

On deserialize / layout materialize, when walking the XML tree:

1. Track whether an **ancestor** already has non-zero `updateGroupId`.
2. If a **child** also has non-zero id:
   - **Log a warning** (include layout name / node path / both ids if available).
   - Prefer **ignore child id** (treat as `0` at runtime) — do not copy parent id onto child.
3. Never “fix down” parent id into child components.

Same rule for UI edits that would set a child id while parent already has one: disable control + show inherited indicator.

## UI requirements

| Situation | UI behaviour |
|-----------|--------------|
| Branch, id = 0 | Editable: 8-digit hex (`0x00000000`) and/or registered picker |
| Branch, id ≠ 0 | Show registered locale label if id known; else show `0x` + 8 hex digits |
| Child under ancestor with id ≠ 0 | **Disable** local group control; show “Inherited from parent” (or equivalent i18n key via `*_entries.txt` later) |
| Inherited + Frozen | Still draw; no need to show Frozen in UI unless useful for debug |

i18n: agents write `*_entries.txt` / lang md only when implementing UI — never edit `i18n.csv` in this research pack.

## Non-serializable Frozen pattern

Match other WE enableable runtime tags (`WEWaitingRendering`, `WETextDataDirtyFormulae`):

- `WEFormulaeFrozen : IComponentData, IEnableableComponent`
- Never appear in layout XML / TransformXml
- After load / template spawn: absent or disabled until job enables it
- Thaw = disable; freeze = enable (add once if missing)

## Editor vs save

Selection bypass does not persist. Saved layouts only store `updateGroupId` values; freeze state always rebuilds after load.
