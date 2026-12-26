# School Rush — Act 1 HD Art Manifest

Bespoke 32px HD pixel-art atlases for Willow Creek Boarding High (Act 1).
Generated fresh at native resolution with shared warm cozy palette and 1px `#2A1810` outline.

## Atlases

| File | Dimensions | Grid / Layout |
| --- | --- | --- |
| `act1-tiles.png` | `512 x 256` | `16 x 8` grid of `32 x 32` tiles (Section 4.3 A) |
| `act1-props.png` | `512 x 384` | 19 props packed on 16px grid (Section 4.3 B) |
| `act1-prop-facings.png` | `512 x 384` | 56 straight front, back and side views; west views are the east views flipped |
| `act1-fixtures.png` | `512 x 256` | Wall tops and faces, doors, stairs, chalkboard, mirrors, leaves, soft shadows and the water tower; regions in `Act1Fixtures.cs` |
| `act1-garden.png` | `512 x 448` | School Garden gates, fences, beds, tools, greenhouse, pump, drip hoses, seed crate, and the coop, hutch and trough of each tier; regions in `PropCatalog.Garden.cs` |
| `act1-crops.png` | `192 x 336` | Six crops at four stages with their produce and seed packets, then eggs, clover, hay and the watering can; made by `tools/build_crop_art.py` |
| `act1-animals.png` | `416 x 192` | Three hens and three lop bunnies: standing, walking, nibbling and asleep; made by `tools/build_animal_art.py` |
| `act1-music.png` | `512 x 128` | Music Room instruments, stands, lamps, cases, ribbon shelf and ribbons, cedar panels, banner, curtains and spotlights; regions in `PropCatalog.Music.cs` |
| `act1-cozy-props.png` | `512 x 192` | Dorm desk and punching bag at three tiers, earned decor, hallway planters, Honor Roll plaque with its letters; regions in `PropCatalog.Cozy.cs` |
| `act1-characters.png` | `896 x 1920` | `28 x 30` grid of `32 x 64` cells (10 walk rows, 10 seated rows, 10 expression+combat rows) |
| `act1-romance-cast.png` | `896 x 256` | `28 x 4` grid of `32 x 64` cells: the walk cycles of Clara Osei (row `0`) and Julian Brooks (row `1`), laid out like rows `0..9` below, then the same two sitting down (rows `2` and `3`) |
| `act1-keepsakes.png` | `256 x 192` | Tea crate, stools, picnic and cushions for the campus dates, and the four dorm keepsakes; regions in `PropCatalog.Keepsakes.cs`, made by `tools/build_keepsake_art.py` |
| `act1-vfx.png` | `256 x 128` | `8 x 4` grid of `32 x 32` combat, stealth & fairground VFX |
| `act1-ui.png` | `256 x 128` | Case Board pushpins, polaroid, clue card, 5 skill icons, suspicion eye, dorm grid icons |
| `title-act1.png` | `800 x 480` | Willow Creek Boarding High golden-hour exterior |

## Cast Rows (`act1-characters.png`)

- Rows `0..9`: Walk cycles (`N=0, E=1, S=2, W=3` x 7 frames: `idle, breath, walk0, walk1, walk2, walk3, blink`).
- Rows `10..19`: Seated loops (`N` cols `0..9`, `S` cols `10..19`, `E` cols `20..23`, `W` cols `24..27`).
- Rows `20..29`: Expressions (`cols 0..15`, `dir*4 + expr`) + Combat/Slapstick/Gadget poses (`cols 16..27`).

| Row | Slug | Character | Standing Height | Feet Y |
| ---: | --- | --- | ---: | ---: |
| `0` | `sam` | Sam Reyes | `56px` | `62` |
| `1` | `jules` | Jules Park | `55px` | `62` |
| `2` | `lou` | Sgt. Lou Morales | `59px` | `62` |
| `3` | `mercer` | Ms. Evelyn Mercer | `58px` | `62` |
| `4` | `danny` | Danny Okafor | `54px` | `62` |
| `5` | `rocco` | Rocco Kowalski | `60px` | `62` |
| `6` | `pembrook` | Mr. Arthur Pembrook | `59px` | `62` |
| `7` | `tessa` | Tessa Nguyen | `54px` | `62` |
| `8` | `nadia` | Nadia Al-Mansoor | `55px` | `62` |
| `9` | `viper` | Victor Viper Crane | `58px` | `62` |

## UI Regions (`act1-ui.png`)

| Region | x | y | w | h |
| --- | ---: | ---: | ---: | ---: |
| `skill_academics` | 0 | 0 | 16 | 16 |
| `skill_combat` | 16 | 0 | 16 | 16 |
| `skill_stealth` | 32 | 0 | 16 | 16 |
| `skill_investigation` | 48 | 0 | 16 | 16 |
| `skill_charm` | 64 | 0 | 16 | 16 |
| `suspicion_eye_calm` | 80 | 0 | 16 | 16 |
| `suspicion_eye_alert` | 96 | 0 | 16 | 16 |
| `mayors_star_badge` | 112 | 0 | 16 | 16 |
| `pin_red` | 128 | 0 | 16 | 16 |
| `pin_gold` | 144 | 0 | 16 | 16 |
| `red_string_knot` | 160 | 0 | 16 | 16 |
| `dorm_grid_valid` | 176 | 0 | 16 | 16 |
| `dorm_rotate` | 192 | 0 | 16 | 16 |
| `dorm_locked` | 208 | 0 | 16 | 16 |
| `dorm_remove` | 224 | 0 | 16 | 16 |
| `red_chalk_emblem` | 240 | 0 | 16 | 16 |
| `mayors_star_badge_lg` | 0 | 16 | 32 | 32 |
| `magnifying_glass_lg` | 32 | 16 | 32 | 32 |
| `pin_red_lg` | 64 | 16 | 32 | 32 |
| `pin_gold_lg` | 96 | 16 | 32 | 32 |
| `suspicion_eye_calm_lg` | 128 | 16 | 32 | 32 |
| `suspicion_eye_alert_lg` | 160 | 16 | 32 | 32 |
| `red_chalk_emblem_lg` | 192 | 16 | 32 | 32 |
| `red_string_knot_lg` | 224 | 16 | 32 | 32 |
| `polaroid_frame` | 0 | 48 | 48 | 64 |
| `clue_card` | 48 | 48 | 48 | 64 |
| `corkboard_swatch` | 96 | 48 | 48 | 48 |
| `suspicion_meter_bar` | 144 | 48 | 112 | 24 |
| `friendship_meter_bar` | 144 | 72 | 112 | 24 |
| `zone_ribbon_banner` | 144 | 96 | 112 | 32 |

## Prop Facings (`act1-prop-facings.png`)

Used by `PropCatalog` in `SchoolRush.Core`. `_s` is the front, `_n` the back, `_e` the side facing east.

| View | x | y | w | h |
| --- | ---: | ---: | ---: | ---: |
| `air_vent_e` | 352 | 198 | 30 | 56 |
| `air_vent_s` | 0 | 318 | 46 | 44 |
| `banner_e` | 42 | 262 | 10 | 52 |
| `bed_e` | 384 | 198 | 64 | 56 |
| `bed_n` | 257 | 0 | 58 | 82 |
| `bed_s` | 381 | 0 | 58 | 78 |
| `bleachers_e` | 0 | 0 | 36 | 122 |
| `bleachers_n` | 136 | 198 | 82 | 60 |
| `confetti_cannon_e` | 48 | 318 | 62 | 44 |
| `confetti_cannon_n` | 356 | 124 | 38 | 62 |
| `confetti_cannon_s` | 450 | 198 | 46 | 56 |
| `corkboard_disguised_s` | 360 | 262 | 58 | 48 |
| `corkboard_e` | 204 | 124 | 14 | 66 |
| `corkboard_s` | 420 | 262 | 58 | 48 |
| `door_e` | 241 | 0 | 14 | 86 |
| `door_s` | 396 | 124 | 36 | 62 |
| `dunk_tank_s` | 290 | 124 | 64 | 63 |
| `fair_arch_e` | 53 | 0 | 38 | 112 |
| `fair_arch_s` | 93 | 0 | 126 | 112 |
| `fence_e` | 38 | 0 | 13 | 118 |
| `fence_s` | 399 | 318 | 96 | 33 |
| `funhouse_mirror_e` | 0 | 124 | 26 | 72 |
| `funhouse_mirror_s` | 76 | 124 | 46 | 70 |
| `lamp` | 480 | 262 | 24 | 46 |
| `lockbox_e` | 220 | 198 | 28 | 60 |
| `lockbox_s` | 0 | 262 | 40 | 54 |
| `locker_e` | 264 | 124 | 24 | 64 |
| `locker_s` | 220 | 124 | 30 | 66 |
| `notice_board_e` | 252 | 124 | 10 | 66 |
| `poster_e` | 112 | 318 | 7 | 44 |
| `poster_s` | 121 | 318 | 30 | 42 |
| `punching_bag_e` | 250 | 198 | 34 | 58 |
| `rug_e` | 434 | 124 | 62 | 62 |
| `rug_s` | 0 | 198 | 62 | 62 |
| `school_desk_e` | 153 | 318 | 24 | 40 |
| `school_desk_n` | 243 | 318 | 30 | 36 |
| `school_desk_s` | 275 | 318 | 30 | 36 |
| `shed_gate_e` | 221 | 0 | 18 | 96 |
| `shed_gate_s` | 286 | 198 | 64 | 57 |
| `sparring_mat_e` | 64 | 198 | 38 | 62 |
| `sparring_mat_s` | 179 | 318 | 62 | 38 |
| `study_desk_e` | 317 | 0 | 30 | 80 |
| `study_desk_n` | 54 | 262 | 60 | 52 |
| `study_desk_s` | 116 | 262 | 60 | 52 |
| `teacher_desk_e` | 349 | 0 | 30 | 80 |
| `teacher_desk_n` | 234 | 262 | 60 | 50 |
| `teacher_desk_s` | 296 | 262 | 62 | 49 |
| `trophy_case_e` | 104 | 198 | 30 | 62 |
| `trophy_case_s` | 178 | 262 | 54 | 52 |
| `trunk_e` | 176 | 124 | 26 | 68 |
| `trunk_n` | 307 | 318 | 44 | 34 |
| `trunk_s` | 353 | 318 | 44 | 34 |
| `vending_e` | 473 | 0 | 28 | 74 |
| `vending_s` | 28 | 124 | 46 | 72 |
| `wardrobe_e` | 441 | 0 | 30 | 76 |
| `wardrobe_s` | 124 | 124 | 50 | 70 |
