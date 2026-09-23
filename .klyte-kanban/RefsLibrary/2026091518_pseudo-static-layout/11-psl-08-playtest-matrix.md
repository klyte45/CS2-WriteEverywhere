# PSL-08 playtest matrix

Epic `psl-layout` final smoke. Fill Result after in-game / unit evidence. Record pass/fail also on task **[0133] Other Notes**.

## Harness (DEBUG builds)

| Binder | UI / call |
|--------|-----------|
| Exact unfreeze | `DebugService.refreshUpdateGroups([0x00000601])` → `debug.refreshUpdateGroups` |
| Mask unfreeze | `DebugService.refreshUpdateGroupByMask(b, f)` |
| Unfreeze-all | Settings **FormulaeUnfreezeAll** or `DebugService.formulaeUnfreezeAll()` |
| Probe | `DebugService.isFormulaeFrozen(entity)` |

Fixture sketch: `BelzontWE.Tests/Fixtures/PSL08-Smoke-MultiGroup.xml` (adapt to real layout import).

Offline unit rows (no game): registry fifth-ns / non-WE `0x0000`; XML omit/round-trip in `WEUpdateGroupSerializationTests`.

## Matrix

| # | Row | How | Expected | Result |
|---|-----|-----|----------|--------|
| 1 | Multi-group unfreeze | Parent buffer `{0, 1}`; freeze; `refreshUpdateGroups([1])` | Frozen disables; formulae re-eval may re-freeze | |
| 2 | Mask unfreeze | Same; `refreshUpdateGroupByMask(0x00000000, 0xffff0000)` or exact `(id, 0xffffffff)` | Matches `(g & f) == b`; exact via full mask equivalent | |
| 3 | ModData unfreeze-all | Settings button / debug unfreeze | All enabled Frozen off; buffers remain; natural re-eval may re-freeze | |
| 4 | propagate on | Parent frozen + propagate true | Children skip formulae; groups UI inherited/disabled | |
| 4b | propagate off | Intermediate `propagateFormulaeFrozen=false` | Descendants stay live / may own groups | |
| 5a | Empty buffer | No `updateGroup` | Never freezes | |
| 5b | Id `0` | Buffer `{0}`; `refreshUpdateGroups([0])` | Unfreezes correctly | |
| 6 | Namespace | Unit: foreign asm ≠ `0x0000`; 5th ns claim false | Reject | |
| 7a | Editor bypass | Select frozen item in WE editor | Formulae refresh for selection; Frozen tag stays enabled | |
| 7b | ForceReload | Picker ForceReload | Does not clear Frozen | |
| 8a | XML omit empty | Serialize empty groups | No `<updateGroup>` tags | |
| 8b | XML round-trip | Load fixture / export | Ids + propagate preserved | |
| 8c | Child under propagating ancestor | Child with own ids while ancestor propagates freeze | UI inherited/disabled; buffers kept (no strip). Log warn optional / not required if UI warning present | |

## Notes

- DayNightEffect auto-unfreeze (`WEDayNightEffectObserverSystem`) is a live check for row 1 with id `0x00000601` when night light toggles.
- Do not treat RELEASE builds as having debug binders — use ModData + night light + UI for those rows.
