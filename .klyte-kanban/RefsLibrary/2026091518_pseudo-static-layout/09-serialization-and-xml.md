# Serialization, XML, and UI

*Design for later implementation. Multi-group buffer revision.*

## What persists

| Data | Persist? | Where |
|------|----------|-------|
| Update-group **buffer** (`uint` ids) | **Yes** | Dedicated XML section + binary; all host representations below |
| **`propagateFormulaeFrozen`** (Transform) | **Yes** | On `WETextDataTransform` / TransformXml; default **`true`**; omit-on-write when true if desired |
| `WEFormulaeFrozen` | **No** | Runtime enableable tag only |

On load: unfrozen (Frozen absent/disabled). First eligible eval with **non-empty** buffer → enable Frozen. Missing propagate flag → **true**.

## Required: update groups on **all** host representations

Host is a **dedicated buffer component** (not Transform). Wire it everywhere that host is represented.

| Representation | What to do |
|----------------|------------|
| ECS | `IBufferElementData` + `DynamicBuffer` on WE text entities when PSL used |
| Default / spawn | No buffer or empty → not PSL |
| XML DTO | Repeated **`<updateGroup>`** elements (hex text); **omit all** when empty |
| XML binary | Versioned serialize of `uint[]` / buffer; older versions → empty |
| Round-trip map | `WEXmlExtensions` (or sibling) ToXml / ToComponents / ToEntity |
| Layout spawn | `WELayoutUtility` paths create buffer from XML when present |
| Controller | Bindings for multi-id get/set + **Transform propagate flag** + inherited indicator |
| Frontend | `WorldPickerService` mirror + **dedicated floating window** for groups; Transform UI for propagate toggle |
| Tool UI | Toolbar toggle → floating update-groups panel; Transform: “Propagate freeze to children”; inherited disable when applicable |
| Unit tests | Empty omit; round-trip including `0x00000000`; propagate default true; child-under-**propagating** ancestor warn |

`WEFormulaeFrozen` is never in XML / layout export.

## XML mapping (settled format)

Repeat the **`updateGroup`** element once per id (same pattern as repeating `variable` / `children` siblings — **not** a wrapper with `<g>` children):

```xml
<!-- omit all updateGroup elements when buffer empty -->
<updateGroup>0x00000000</updateGroup>
<updateGroup>0xA1B2C3D4</updateGroup>
```

Illustrative DTO (on the node Xml type, e.g. beside other `[XmlElement]` fields):

```csharp
[XmlElement("updateGroup")]
public string[] updateGroup; // or equivalent; each value = "0x" + 8 hex digits
```

| Rule | Behaviour |
|------|-----------|
| Write | Empty buffer → **omit** every `updateGroup` element. Each id → one `<updateGroup>0x……</updateGroup>` (8 hex digits, including zero). Dedupe. |
| Read | No `updateGroup` elements → no buffer / empty. Parse each element; `0x00000000` is a real member. |
| Binary | Raw `uint` sequence + version — not hex strings |

Shared hex helpers for UI + XML ([03](03-update-group-id-type-tradeoffs.md)).

Related files:

- New buffer component under `BelzontWE/Components/…`
- **`WETextDataTransform`** (+ TransformXml) for **`propagateFormulaeFrozen`**
- `BelzontWE/IO/WETextDataXml.cs` / `WETextDataXmlTree.cs`
- `BelzontWE/Utils/WEXmlExtensions.cs` / `WELayoutUtility.cs`
- Controllers + `_Frontends/UI/k45-we-vuio/…`

## Child groups under ancestor (settled)

On deserialize / materialize / runtime walk:

1. Track whether an **ancestor** is on a **propagating** frozen path (ancestor has non-empty groups **or** is itself under inherited freeze, **and** each hop has `propagateFormulaeFrozen == true`).
2. If a **child** has a non-empty buffer **while under a propagating ancestor**:
   - **Log a warning** (layout / path / ids).
   - Prefer **ignore child buffer** at runtime.
3. If an ancestor has groups but **`propagateFormulaeFrozen == false`**, child buffers are **valid** (independent PSL).
4. Never copy parent buffer onto children.

UI: disable the update-groups floating window’s local editor only when **inherited freeze** reaches this node; show inherited indicator. Propagate toggle lives on **Transform** (default on).


## UI surface: dedicated floating window (settled)

Because a branch may hold **several** update groups, authorship is **not** a single inline field on the main tool strip. Ship a **new floating window** whose only job is to **list / add / remove** groups for the current item — same pattern as existing tool floating panels (`WELayoutVariablesView`, `WEInstancingView`, `WETextAppearenceSettings`, etc.):

| Aspect | Design |
|--------|--------|
| Host | `_Frontends/UI/k45-we-vuio/src/toolOptions/` — new view (e.g. `WEUpdateGroupsView`) |
| Shell | `Portal` + draggable `Panel` + `k45_we_floatingSettingsPanel` (+ scroll/list layout like Variables when useful) |
| Open / close | Boolean display flag from `WriteEverywhereToolOptions` (same as `displayVariablesWindow` / `displayInstancingWindow`) |
| Contents | Current membership list (label and/or hex); **add** (registered picker and/or arbitrary hex); **remove** per row |
| Extras in this window | Formula autosuggest / auto-union affordances; inherited-disable + “Inherited from parent” when applicable |
| Out of scope for this window | Formulae editing, appearance — group membership only. **Propagate-freeze toggle** is on Transform UI (may deep-link / note here) |

Main tool options may show a compact summary or toggle only; **all** multi-group editing lives in the floating window.

## UI requirements

| Situation | UI behaviour |
|-----------|--------------|
| Branch, empty buffer | Floating window editable: multi-id hex + registered picker + formula autosuggest |
| Branch, non-empty | Floating window lists each id (label/hex); allow add/remove |
| Transform | Toggle **Propagate freeze to children** (default **on**) |
| Child under **propagating** frozen ancestor | Floating window **disabled** for local groups; “Inherited from parent” |
| Child under frozen ancestor with propagate **off** | Local groups editable; not inherited |
| Inherited + Frozen | Still draw (no UI change required for draw) |

## Non-serializable Frozen pattern

- `WEFormulaeFrozen : IComponentData, IEnableableComponent`
- Never in layout XML
- After load: absent/disabled until job enables
- Thaw = disable; freeze = enable (add once if missing)

## Editor vs save

Selection bypass does not persist. Saves store the **id list** only; freeze rebuilds after load.
