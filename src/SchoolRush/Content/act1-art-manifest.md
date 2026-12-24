# School Rush — Act 1 HD Art Manifest

Bespoke 32px HD pixel-art atlases for Willow Creek Boarding High (Act 1).
Generated fresh at native resolution with shared warm cozy palette and 1px `#2A1810` outline.

## Atlases

| File | Dimensions | Grid / Layout |
| --- | --- | --- |
| `act1-tiles.png` | `512 x 256` | `16 x 8` grid of `32 x 32` tiles (Section 4.3 A) |
| `act1-props.png` | `512 x 384` | 19 props packed on 16px grid (Section 4.3 B) |
| `act1-characters.png` | `896 x 1920` | `28 x 30` grid of `32 x 64` cells (10 walk rows, 10 seated rows, 10 expression+combat rows) |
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
