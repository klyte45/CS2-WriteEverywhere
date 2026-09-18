# Id layout: feature + event (WE ns `0x0000`)

*Locked for this pack. Implementation later (FNMAP-01).*

## Settled outer layout (unchanged)

From PSL pack [03](../2026091518_pseudo-static-layout/03-update-group-id-type-tradeoffs.md) / [06](../2026091518_pseudo-static-layout/06-refresh-group-command-and-bridge.md):

| Bits | Field |
|------|--------|
| 31..16 | Namespace `ushort` (`0x0000` = WE) |
| 15..0 | Local id within namespace |

Mod namespaces keep a **flat** local ushort unless they adopt the same convention voluntarily.

## WE local split (locked)

Under ns `0x0000`, local 16 bits:

| Bits | Field | Width | Range |
|------|--------|-------|--------|
| 15..8 | **Feature family** | 8 | `0x00`–`0xFF` |
| 7..0 | **Event** within family | 8 | `0x00`–`0xFF` |

Full id:

```text
id = (ns << 16) | (feature << 8) | event
```

For WE: `id = (feature << 8) | event` (ns = 0).

### Family unfreeze (24-bit flag)

All events in one feature share the top **24** bits (`ns | feature`):

```text
RefreshGroupByMask(base: feature << 8, flags: 0xFFFFFF00)
```

Match rule stays `(g & f) == b`:

- Exact event: `RefreshGroup(id)` → condition `(id, 0xffffffff)`
- Whole feature: `RefreshGroupByMask(feature << 8, 0xFFFFFF00)`
- Example: unfreeze all Effects events → `ByMask(0x00000000, 0xFFFFFF00)` — **careful**: also matches `NeverUpdating` (`0`); prefer listing exact ids or use `base = 0x00000000` only when intentional. Prefer **`ByMask(0x00000100, 0xFFFFFF00)`** style for non-zero features; for feature `0x00` use exact ids or a reserved sub-range (see below).

### Locale key convention

Unchanged: `0xXXXXXXXX` via `WEUpdateGroupIdFormatting.ToXmlHex` (already used by builtins).

## Migration of shipped ids

| Id | Enum today | Under 8+8 |
|----|------------|-----------|
| `0x00000000` | `NeverUpdating` | feature=`0x00`, event=`0x00` |
| `0x00000001` | `DayNightEffect` | feature=`0x00`, event=`0x01` |

**Compatible** — no renumber required for existing layouts using `0` / `1`.

### Feature `0x00` = Effects / lighting

| Event | Id | Name | Notes |
|-------|-----|------|--------|
| `0x00` | `0x00000000` | **NeverUpdating** | Not a refreshable lighting event. Membership means “never unfreeze via domain observers.” Do **not** enqueue Refresh for this id from effects hooks. |
| `0x01` | `0x00000001` | **DayNightEffect** | Planetary night-light band (existing `WEDayNightEffectObserverSystem`) |
| `0x02`+ | … | reserved for other effects | |

Family mask `ByMask(0, 0xFFFFFF00)` would match **every** id with feature 0 including NeverUpdating. Observers must **never** use that mask for effects; use exact `DayNightEffect` (or future exact events).

## Reserved feature bands (WE)

| Feature | Hex | Band | Name |
|---------|-----|------|------|
| Effects | `0x00` | **Systemwide** | Lighting / planetary effects (+ NeverUpdating at event 0) |
| Calendar | `0x01` | **Systemwide** | Time-of-day / calendar day |
| LocaleCulture | `0x02` | **Systemwide** | Game locale + WE FormatCulture |
| City | `0x03` | **Systemwide** | City config + live city stats (one event per field; no misc bucket) |
| Module | `0x04` | **Systemwide** | Loaded-mod enable expressions |
| Simulation | `0x05` | **Systemwide** | Simulation-frame tick (`SimulationSystem.frameIndex`) |
| *(gap `0x06`–`0x0F`)* | | **Systemwide** (reserved) | Future systemwide families |
| Route | `0x10` | **Overridable** | Transport line / route topology |
| Vehicle | `0x11` | **Overridable** | Vehicle target, plate, consist |
| Building | `0x12` | **Overridable** | Building address / main renter |
| Company | `0x13` | **Overridable** | Company trade costs |
| RoadNet | `0x14` | **Overridable** | Road node / attach / aggregation |
| NamedMesh | `0x15` | **Overridable** | Entity display name / mesh color channels |
| *(gap `0x16`–`0xEF`)* | | | Free for future WE families |
| *( `0xF0`–`0xFE` )* | | | Reserved (experiments / internal) |
| AuthorScratch | `0xFF` | — | Prefer authors use empty buffer or NeverUpdating; do not register ad-hoc here without review |

Concrete event ids: [04-group-catalog.md](04-group-catalog.md). Per-id city-wide vs subject Refresh: [02-systemwide-vs-overridable.md](02-systemwide-vs-overridable.md).

## Free-form author hex

Authors may still type any `uint` in the groups UI. WE builtins **register** only catalog ids. Collision risk:

- Author picks `0x00001001` thinking “custom” → same as WE Route event `0x01` → overridable unfreeze couples them.
- Mitigation (product later): picker defaults to registered builtins; warn when typing ids in WE ns that match registered feature bands; mods use their own ns.

## Helpers (implementation sketch — not coded)

```csharp
static uint WeId(byte feature, byte evt) => ((uint)feature << 8) | evt;
const uint FamilyMask = 0xFFFFFF00u;
static uint FamilyBase(byte feature) => (uint)feature << 8;
```

Enum members remain the source of truth for registration; bit helpers are derived.
