# UI kit atlas

`ui-kit.png` is 256x256. `UiSkin` slices these regions. Coordinates are x, y, w, h.
The HUD draws frames 1:1 in screen pixels and snaps icons to whole multiples of 16 px.

9-slice the window and tooltip with a 12 px corner. Draw labels in code.

| Region | x | y | w | h |
| --- | ---: | ---: | ---: | ---: |
| `window-frame` | 0 | 0 | 64 | 64 |
| `tooltip-frame` | 64 | 0 | 48 | 48 |
| `dialogue-box` | 112 | 0 | 80 | 48 |
| `bar-energy` | 192 | 0 | 64 | 12 |
| `bar-stress` | 192 | 12 | 64 | 12 |
| `bar-gold` | 192 | 24 | 64 | 12 |
| `bar-prestige` | 192 | 36 | 64 | 12 |
| `icon-energy` | 0 | 64 | 16 | 16 |
| `icon-stress` | 16 | 64 | 16 | 16 |
| `icon-gold` | 32 | 64 | 16 | 16 |
| `icon-prestige` | 48 | 64 | 16 | 16 |
| `tab-map` | 64 | 64 | 16 | 16 |
| `tab-bag` | 80 | 64 | 16 | 16 |
| `tab-people` | 96 | 64 | 16 | 16 |
| `tab-gear` | 112 | 64 | 16 | 16 |
| `tab-idle` | 0 | 80 | 32 | 16 |
| `tab-selected` | 32 | 80 | 32 | 16 |
| `slot-idle` | 64 | 80 | 24 | 24 |
| `slot-hot` | 88 | 80 | 24 | 24 |
| `button-green` | 112 | 80 | 48 | 16 |
| `button-red` | 160 | 80 | 48 | 16 |
| `button-gold` | 208 | 80 | 48 | 16 |
| `corner-tl` | 0 | 112 | 16 | 16 |
| `corner-tr` | 16 | 112 | 16 | 16 |
| `corner-bl` | 32 | 112 | 16 | 16 |
| `corner-br` | 48 | 112 | 16 | 16 |

Suggested 9-slice insets: window-frame 12, tooltip-frame 10, dialogue-box 10.
Menu-tab icons (tab-map, tab-bag, tab-people, tab-gear) are no longer drawn: menus take their icons from `menu-icons.png`.
Stat icons: icon-energy, icon-stress, icon-gold, icon-prestige.
