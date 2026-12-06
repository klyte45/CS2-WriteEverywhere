# v2.1.0r7 (06-DEC-26)

- Decals: **Render backface** off now uses a front-only (180°) projection volume so thin receivers no longer get a mirrored bleed on the far side. Turn **Render backface** on for the previous both-sides (360°) volume.
- Restored move on editing not regenerating the text.
- Restored prop decal projection support.
- Fixed bug related to not cleaning WE entities when closing the city back to main menu.

## FROM v2.1.0r6 (05-DEC-26)

- Fixed changes when editing not affecting preview.

#  v2.1.0r5 (03-DEC-26)

- Minor performance improvements

# v2.1.0r4 (02-DEC-26)

- Added the Pseudo-Static Layouts support. Use Update Groups to reduce refresh rate of formulas inside layouts. The builtin formulas may suggest an adequate update group for your expression. Mods can use API to create more update groups by reserving a namespace group prefix, and interact/require update via bridges.
 **NOTICE:** Full instructions about how to "claim" an update namespace: [Pseudo-Static Layouts reference](https://github.com/klyte45/CS2-WriteEverywhere/_ReferenceDocs/PseudoStaticLayouts/README.md).
- Now it allows importing multiple layouts and fonts into the city at once (hold shift on the file picker window).
- Fixed issues when importing prefab templates settings previously exported.
- Fixed issue when changing game texture quality with WE VT setting enabled.
- Fixed crashes related to removal/flush of layouts some time after removing props with WE stuff.
- Fixed the error related to "Rendering->WETemplateUpdateSystem".
- WERoadFn.GetRoadNamingAggregate: edge naming host (vanilla Aggregated); soft-overridable by Addresses