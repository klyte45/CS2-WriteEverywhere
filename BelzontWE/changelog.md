# v2.1.0r0 (??-SEP-26)

- Added the Pseudo-Static Layouts support. Use Update Groups to reduce refresh rate of formulas inside layouts. The builtin formulas may suggest an adequate update group for your expression. Mods can use API to create more update groups by reserving a namespace group prefix, and interact/require update via bridges.
- Builtin Effects group `DayNightEffect` is `0x00000601` (feature `0x06`); feature `0x00` is reserved for `NeverUpdating` (`0x00000000`) only. Re-pick the group on layouts that still store the early stub id `0x00000001`.

## FROM v2.0.0r15 (07-SEP-26)

- Now the default assets layout process awaits the mods finish being loaded before running itself
- Fixed issues related to the fonts/atlases not being properly shown at the WE window