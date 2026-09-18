# `updateGroup` storage — type tradeoffs

*Settled: multi-group `DynamicBuffer` of arbitrary `uint` on a dedicated component (not Transform).*

## Settled choice

| Layer | Type / behaviour |
|-------|------------------|
| Host | **Dedicated buffer component** (illustrative name `WEUpdateGroup` / `WETextDataUpdateGroup`) — **not** a field on `WETextDataTransform` |
| Element | **`uint`** (or `IBufferElementData` wrapping one `uint`) — arbitrary id |
| Off / always-update | Buffer **missing or `Length == 0`** — not PSL; never enable `WEFormulaeFrozen` |
| Id `0` (`0x00000000`) | **Valid** membership value — may be registered / unfrozen like any other id |
| Multi-group | One entity may hold **several** ids (e.g. TOD + vehicle destination); unfreeze if **any** pending exact id ∈ buffer **or** mask `(g & f) == b` |
| Query | Unfreeze/PSL systems filter on buffer (+ enabled Frozen) at **EntityQuery** level |
| Display / authorship | Each id as **8-digit hex**; optional `0x` on input; XML writes `0x` + 8 digits per entry |
| XML | **Omit** all `<updateGroup>` elements when empty; never use “omit means 0” for a single id |
| Binary / ECS | Raw `uint` elements |
| Presence policy | Prefer **add buffer when first id set**, **remove when emptied** — non-PSL majority stays lean |

**Not** a string hash. Opaque equality + hex formatting for humans/XML.

## Why not a single `uint` on Transform

| Need | Single field | Buffer component |
|------|----------------|------------------|
| Multiple refresh domains on one node | No (without bit tricks) | **Yes** |
| Query without Transform | Awkward | **Yes** |
| `0` as real group id | Conflicts with “0 = off” | **Empty = off** |
| Builtin formula autosuggest unions | Hard | Natural set union |

## Alternatives considered

| Option | Pros | Cons | Verdict |
|--------|------|------|---------|
| **`DynamicBuffer<uint>` (dedicated)** | Multi-group; query-level; empty = off; `0` valid | Slightly more memory/API than one field | **Chosen** |
| Single `uint` on Transform | Simplest | No multi-group; `0` as sentinel fights valid-0 | **Rejected** |
| `ulong` elements | More id space | Larger; unused | Rejected for v1 |
| `FixedString32` elements | Readable | Heavy; bad for Burst unfreeze | Rejected |
| Reverse index id→entities | O(members) unfreeze | Sync cost on edit/load/destroy | **Not required** for v1 — parallel Frozen scan is enough ([05](05-skip-and-tree-shortcircuit-design.md) / [06](06-refresh-group-command-and-bridge.md)) |

## Hex display / parse (settled)

| Context | Format |
|---------|--------|
| UI display (each id) | **8 hex digits** (recommend **uppercase**). May show with or without `0x` |
| UI input | Accept `0xA1B2C3D4`, `A1B2C3D4`, shorter hex padded to 8; invalid → reject |
| XML (write) | Each present id as one repeating **`<updateGroup>0x……</updateGroup>`**; **omit all when buffer empty** |
| XML (read) | No `updateGroup` elements → no buffer / empty; parse each including `0x00000000` |
| Logs | Prefer `0x` + 8-digit form per id |
| ECS / binary | Raw `uint` — not hex strings |

## Authorship / collision stance

- Users may add any `uint` via hex or picker (including ids under reserved namespaces if exposed / autosuggested).
- **Id layout:** high `ushort` = **namespace**, low `ushort` = local ([06](06-refresh-group-command-and-bridge.md)).
- **Mod bridge:** call **`RegisterUpdateGroupNamespace(Assembly, ushort)`** first (**≤ 4** namespaces per **`Assembly` object**); then `RegisterUpdateGroup` only for ids whose `(id >> 16)` is owned by that **same `Assembly` reference**. Short name is **not** the ownership key — only for reserved-ns validation ([06](06-refresh-group-command-and-bridge.md)).
- **Reserved namespaces:** `0x0000` (WE), `0xF450` (AddressesCS2), `0xF451` (ExtendedTransportManager); `0xF452`–`0xF45F` forbidden (`null` in ownership map). Owning mods still must claim the namespace with their `Assembly` before registering groups.
- Two mods registering the same allowed id → **first wins** for picker label; later duplicate → **warn** ([06](06-refresh-group-command-and-bridge.md)).
- Accidental same id across layouts still unfreeze together — authors coordinate via namespaces.

## UI shell

Multi-group membership is edited in a **dedicated floating window** (list / add / remove), not a single inline control — see [09](09-serialization-and-xml.md).

## UI display of non-registered values

- Show **8-digit hex** for unknown ids; registered ids prefer locale label (hex secondary).
- Formula annotations may **auto-add** suggested ids ([07](07-default-groups-and-formula-hooks.md)).
