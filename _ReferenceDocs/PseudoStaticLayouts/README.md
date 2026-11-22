# Pseudo-Static Layouts (PSL) — module maker reference

Write Everywhere can **freeze** evaluated text after the first successful formula pass, then **unfreeze** only when a registered **update group** says the underlying data changed. That is Pseudo-Static Layouts (PSL).

These docs are for **WE Module** authors who ship layouts and/or custom formulae and need to integrate through the soft-dependency **bridge** (same pattern as fonts, templates, and images — **never** hard-reference `BelzontWE.dll`).

## When you need this

| You… | Read |
|------|------|
| Only ship static XML layouts using WE builtins | Mostly [07](07-when-to-refresh-builtins.md) — Refresh only **overridable** (`0x1X`+) builtins if you bypass WE observers; **systemwide** (`0x0X`) is bridge-blocked |
| Add custom formula methods that should freeze | [03](03-bridge-setup.md) → [06](06-registering-formulae.md) → [05](05-refreshing-groups.md) |
| Own domain data (custom components / settings) | [04](04-registering-groups.md) + [05](05-refreshing-groups.md) |
| Need the copy-paste stub | [examples/](examples/) |

## Document index

| Doc | Contents |
|-----|----------|
| [01-concepts.md](01-concepts.md) | Freeze, membership, unfreeze drain, what PSL is not |
| [02-update-group-ids.md](02-update-group-ids.md) | Id layout, namespaces, systemwide vs overridable WE bands |
| [03-bridge-setup.md](03-bridge-setup.md) | Soft-dep reverse patch wiring (like other WE bridges) |
| [04-registering-groups.md](04-registering-groups.md) | Claim namespace, register groups + locale keys |
| [05-refreshing-groups.md](05-refreshing-groups.md) | `RefreshGroup` / `ByMask`, city-wide vs subject overload |
| [06-registering-formulae.md](06-registering-formulae.md) | Soft-dep formula class + `RequiredUpdateGroups` |
| [07-when-to-refresh-builtins.md](07-when-to-refresh-builtins.md) | Systemwide vs overridable WE builtins; when modules may Refresh |
| [08-builtin-formulae-update-groups.md](08-builtin-formulae-update-groups.md) | Appendix: each builtin method → suggested `RequiredUpdateGroups` |
| [examples/WEUpdateGroupBridge.cs](examples/WEUpdateGroupBridge.cs) | Stub class to copy into `WEBridge/` |
| [examples/ModDoPatchesSnippet.cs](examples/ModDoPatchesSnippet.cs) | Reverse-patch loop snippet |

## Hard rules

1. **Do not** reference `BelzontWE.Bridge.UpdateGroupBridge` as a compile-time dependency. Use a stub in your assembly and **Harmony ReversePatch** at runtime (see [03](03-bridge-setup.md)).
2. **Do not** claim namespace `0x0000` (Write Everywhere). Claim your own ushort namespace. Restricted / forbidden bands: `0xF450`–`0xF45F` and `0xF460`–`0xF46F` (see [02](02-update-group-ids.md)).
3. Prefer **narrow Refresh**: subject overload when the signal is on one entity; city-wide only when any layout listing that group must unfreeze. Do **not** Refresh WE **systemwide** ids (`0x0X` / `0x00000XXX`) — the bridge drops them. **Overridable** (`0x1X`+) builtins are the ones modules may call.
4. Call Refresh **after** your data write is visible to formulae (same frame is fine; unfreeze drains at EndFrame).

## Source of truth in WE

| Piece | Location in Write Everywhere |
|-------|------------------------------|
| Bridge API | `BelzontWE/Bridge/UpdateGroupBridge.cs` |
| Builtin ids | `BelzontWE/Systems/WEBuiltinUpdateGroups.cs` |
| Namespace registry | `BelzontWE/Systems/WEUpdateGroupRegistry.cs` |
| Formula soft-dep registry | `BelzontWE/Systems/WEUpdateGroupFormulaBridgeRegistry.cs` |

WE version note: PSL bridge APIs shipped with the Pseudo-Static Layouts workstream. If reverse patch fails to find `UpdateGroupBridge`, the installed WE build is too old — degrade gracefully (log + skip PSL registration).
