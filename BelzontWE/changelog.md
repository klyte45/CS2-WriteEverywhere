# v2.2.1227r0 (27-DEC-26)

- Text draw distance is based on the full reserved text area instead of the current glyphs, so visibility stays consistent whether the slot is empty or full. (beta)
- Decals with **Render backface** off: corrected front-only projection depth/position. Layouts that used this mode may look shifted and **will require manual z position fixes**.
- Fixed: Layout editor preview for assets updates every frame while you edit, instead of waiting on general update refresh intervals.
- Fixed reloading the built-in default prefab templates from inside the game.
- Minor performance improvements in rendering and formula-heavy cities.

## FROM v2.2.1225r0 (25-DEC-26 - Xmas Edition)

- Fixed PSL issue related to not unfreezing data when it referenced inside prefab default layouts or placeholders (like Vehicles layouts)
- Fixed target change detection for vehicles (check every 256 frames now)

## FROM v2.2.1r1225 (23-DEC-26)

- **NEW CONTENT TYPE: 9-Slice** - Similar to Image type but allows to keep borders unscaled when resizing it. Useful to create dynamic size signs or alike stuff
- Now formulas are allowed to determine the size of the contents. See context help for each content type usage and axis meanings.
- New option tab for performance tunning with many parameters to help with best fit for any machine
- Overall rendering pipeline reviewed
- Fixed many errors related to sublayouts not updating/getting stuck on old state
- **PSL:** `SubscribeUpdateGroupRefresh` / `UnsubscribeUpdateGroupRefresh` on `UpdateGroupBridge` so modules can react when update groups unfreezes (de-duplicated per frame). Reserved namespace `0xF463` for **WE_TFM** (future transport formula module).

## FROM v2.1.1r0 (13-DEC-26)

- Font list UI no longer updated from the deserialize worker thread during city load (cohtml / `OnFontsLoadedChanged`).
- Fixed cut and paste process
- World **GameProp** placement now follows the same parent-chain transforms as the layout editor preview (nested props under WhiteCube and other parents). Existing layouts may show a one-time position shift until opened and saved again.
- Cut/copy/reparent and transform edits on parents now refresh spawned GameProps; stale prop sub-objects are pruned before respawn to reduce object-override log noise.

## v2.1.0r14 (12-DEC-26)

- Applied fix that prevents racing condition that leads to crash on post rendering system.


## v2.1.0r13 (11-DEC-26)

- Restoring proper template loading process
- Reorganized many code systems to avoid CTD while playing, optimizing performance
- Possible fix for the issues related to loading city with many WE layouts (by baipin)

## v2.1.0r11 (10-DEC-26)

- Fixing many sources of crash related to unsynced actions and deleted templates/formula origin props/buildings/etc

## v2.1.0r10 (09-DEC-26)

- Improving layout position on high coordinates (MapExt compatibility enhancement)
- Improving rendering behavior
- Fixing wrong scaling when using decal shader without backface
- Allowing use any layer for WE decals (0~30 - caster and receivers)

## v2.1.0r7 (07-DEC-26)

- **NEW DEPENDENCY**: It requires [Legacy Decal Patch](https://mods.paradoxplaza.com/mods/171123/Windows) due recent changes on decal resolution made by game devs
- Decals: **Render backface** off uses a front-only (180°) projection volume (no mirrored bleed on thin receivers); on keeps both-sides (360°). Layout XML uses inverted attribute `projectFrontOnly` on `<decalStyle>` (default false/absent = both sides). Older city saves migrate decals to both-sides to keep behavior.
- Restored move on editing not regenerating the text.
- Restored prop decal projection support.
- Fixed bug related to not cleaning WE entities when closing the city back to main menu.

## v2.1.0r6 (05-DEC-26)

- Fixed changes when editing not affecting preview.

##  v2.1.0r5 (03-DEC-26)

- Minor performance improvements

## v2.1.0r4 (02-DEC-26)

- Added the Pseudo-Static Layouts support. Use Update Groups to reduce refresh rate of formulas inside layouts. The builtin formulas may suggest an adequate update group for your expression. Mods can use API to create more update groups by reserving a namespace group prefix, and interact/require update via bridges.
 **NOTICE:** Full instructions about how to "claim" an update namespace: [Pseudo-Static Layouts reference](https://github.com/klyte45/CS2-WriteEverywhere/_ReferenceDocs/PseudoStaticLayouts/README.md).
- Now it allows importing multiple layouts and fonts into the city at once (hold shift on the file picker window).
- Fixed issues when importing prefab templates settings previously exported.
- Fixed issue when changing game texture quality with WE VT setting enabled.
- Fixed crashes related to removal/flush of layouts some time after removing props with WE stuff.
- Fixed the error related to "Rendering->WETemplateUpdateSystem".
- WERoadFn.GetRoadNamingAggregate: edge naming host (vanilla Aggregated); soft-overridable by Addresses