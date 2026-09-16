# `updateGroupId` type tradeoffs

*Settled for implementation docs. Tradeoff table retained for rationale.*

## Settled choice

| Layer | Type / behaviour |
|-------|------------------|
| Component field | **`uint`** — **arbitrary** value chosen by the user or by a registering mod |
| Off sentinel | **`0`** (`0x00000000`) — not PSL; never attach `WEFormulaeFrozen`; ignore stray Frozen |
| Display / authorship format | Always **8-digit hexadecimal** (`00000000`–`FFFFFFFF`). Optional **`0x`** prefix (accepted on parse; written in XML when non-zero) |
| UI authorship | Enter hex (with or without `0x`) **or** pick a mod-registered group |
| XML text | Write `0x` + 8 hex digits when **non-zero**; **omit** attribute when `0` (see [09](09-serialization-and-xml.md)) |
| Binary / ECS | Store raw `uint` (not a string) |
| Mod registration | Mods pass their chosen **`uint`** + locale entry (+ assembly) |

**Not** derived from a string hash. The value is opaque to WE except for equality / zero checks and hex formatting for humans/XML.

## Alternatives considered

| Option | Pros | Cons | Verdict |
|--------|------|------|---------|
| **`uint` (arbitrary)** | 4 bytes; Burst/ECS-friendly; cheap equality; fits RefreshGroup batch; hex UI/XML | Opaque unless registered with a locale label | **Chosen** |
| `ulong` | More id space | Larger component | Rejected for v1 |
| `FixedString32` | Human-readable in saves/components | Heavier compare/copy; empty vs `0` mapping | Rejected for component storage |
| UI string → hash into `uint` | Friendlier free-form typing | Extra hash contract, collisions, reverse display issues | **Rejected** — value stays arbitrary |
| Raw `string` on component | Max clarity | Unmanaged ECS cost; Burst pain | Rejected |

## Hex display / parse (settled)

| Context | Format |
|---------|--------|
| UI display | Always **8 hex digits**, uppercase or lowercase — pick one at implementation and keep stable (recommend **uppercase**). May show with or without `0x` |
| UI input | Accept `0xA1B2C3D4`, `A1B2C3D4`, and optionally shorter hex padded to 8 digits; invalid → reject / keep previous |
| XML attribute (write) | If `0` → **omit** attribute. If non-zero → `0x` + 8 digits, e.g. `updateGroupId="0xA1B2C3D4"` |
| XML attribute (read) | Missing / empty → `0`. Else parse `0x…` or bare hex into `uint`. Explicit `0x00000000` also → `0` |
| Logs / warnings | Prefer `0x` + 8-digit form |
| ECS / binary Serialize | Raw `uint` — **not** a hex string |

Off in UI displays as `0x00000000` (or `00000000` if UI omits the prefix). Off in **XML** is **attribute omitted**, not written as `0x00000000`.

## Authorship / collision stance

- Users may type any non-zero id in hex, or select a registered group.
- Mods pick their own `uint` constants (document them as `0x……` in their own docs); WE does not assign or hash them.
- Two mods registering the **same** `uint` → **first wins** for picker label; later duplicate → **warn** ([06](06-refresh-group-command-and-bridge.md)).
- Accidental same id across unrelated layouts/mods means they thaw together — authors coordinate ids.

## Host component

**Working assumption:** field lives on **`WETextDataTransform`** (user intent + transform already owns draw/instance formulae).

Revisit during implementation if:

- Transform is wrong home for serialization/XML mapping, or
- A tiny dedicated serializable component / `WETextDataMain` field is cleaner for queries.

Either way, the **type remains arbitrary `uint`**.

## UI display of non-registered values

When the stored id is not in the registration table:

- Show **8-digit hex** (with or without `0x` per UI convention above) and allow editing in that form.
- If it matches a registered entry, prefer the locale label in the picker / display (still may show hex as secondary).
