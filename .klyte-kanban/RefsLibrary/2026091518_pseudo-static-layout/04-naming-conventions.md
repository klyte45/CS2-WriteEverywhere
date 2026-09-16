# Naming conventions

*Settled.*

## Product / docs

| Name | Use |
|------|-----|
| **Pseudo Static Layout** | Feature / layout kind name |
| **PSL** | Short form in docs and commit messages |

Avoid “static layout” alone — implies never updating; PSL is **pseudo**-static (thawable).

## Code identifiers

| Identifier | Kind | Notes |
|------------|------|-------|
| `updateGroupId` | Field (`uint`) | Arbitrary value; UI/XML as 8-digit hex (`0x……`); `0` = off |
| `WEFormulaeFrozen` | Empty **enableable** tag | Non-serializable; branch only; thaw = disable |
| `inheritedFormulaeFrozen` / `formulaeFrozen` | DrawTree locals/params | Walk state — not ECS fields |
| `RefreshGroup` | Bridge API (name illustrative) | Thaw by group id(s) |
| Register API | Bridge (name illustrative) | Register group for picker |

### Rejected / superseded names

| Old TBC | Why dropped |
|---------|-------------|
| `WETextGroupFrozen` | Misleading “text group”; freeze is formulae-scoped |
| Copying “group id” onto children | Inheritance is state-only |

## UI copy (product vs code)

| Surface | Suggested language |
|---------|-------------------|
| Tool options / settings | “Update group” / “Pseudo static” |
| Inherited indicator | “Inherited from parent branch” |
| Context menu (registered) | Locale key via `translate` — no fallback for new keys ([i18n rule](../../../.cursor/rules/i18n-entries.mdc)) |

UI may say “PSL” / “Update group” while code uses `updateGroupId` / `WEFormulaeFrozen`.

## Bridge class sketch name

Illustrative (final name at implementation): e.g. `UpdateGroupBridge` / `PseudoStaticLayoutBridge` under `BelzontWE.Bridge`, same reverse-patch / Obsolete pattern as `TemplatesManagementBridge`.
