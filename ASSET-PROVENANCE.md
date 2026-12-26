# Asset provenance

All shipped sprites, tiles, furniture, props, UI frames, and the title exterior are original HD pixel art made for School Rush. They were generated with an image model at native resolution, then keyed, snapped to one shared palette, outlined, and packed onto the 32 px grid by `tools/process_ai_art.py`. Nothing was upscaled from the earlier 16 px art. No Stardew Valley, Sun Haven, Fields of Mistria, Eastward, LimeZu, shubibubi, Cup Nooble, or Kenney pixels are included in the game.

| Asset | Path | Source | License |
|---|---|---|---|
| Characters | `src/SchoolRush/Content/characters.png` | AI-generated source sheets, `tools/process_ai_art.py`, 2026-12-24 | Original work for this project |
| Tiles | `src/SchoolRush/Content/tiles.png` | AI-generated source sheets, `tools/process_ai_art.py`, 2026-12-24 | Original work for this project |
| Furniture and chairs | `src/SchoolRush/Content/furniture.png` | AI-generated source sheets, `tools/process_ai_art.py`, 2026-12-24 | Original work for this project |
| Props | `src/SchoolRush/Content/props.png` | AI-generated source sheets, `tools/process_ai_art.py`, 2026-12-24 | Original work for this project |
| Act 1 prop facings | `src/SchoolRush/Content/act1-prop-facings.png` | AI-generated source sheets, `tools/process_act1_art.py`, 2026-12-24. The fence mesh, folded bleachers and school desk sides are drawn by the script | Original work for this project |
| Player customizer layers | `src/SchoolRush/Content/act1-player-body.png`, `src/SchoolRush/Content/act1-player-heads.png` | Part maps cut from this project's own cast sheets, with faces, uniforms, bags and accessories drawn by `tools/build_player_layers.py`, 2026-12-24 | Original work for this project |
| Story cast and set pieces | `src/SchoolRush/Content/act1-story.png` | Recoloured from this project's own Act 1 and school cast sheets, with the mascot suit, uniforms, badge stand, trunk, badge case and paper lanterns drawn by `tools/build_story_cast.py`, 2026-12-24 | Original work for this project |
| Act 1 building parts | `src/SchoolRush/Content/act1-fixtures.png` | Partly cut from this project's own Act 1 sheets, and partly drawn in the same palette, by `tools/build_world_fixtures.py`, 2026-12-24 | Original work for this project |
| School Garden and Music Room props | `src/SchoolRush/Content/act1-garden.png`, `src/SchoolRush/Content/act1-music.png` | Drawn in the Act 1 palette by `tools/build_garden_art.py` and `tools/build_music_art.py`, 2026-12-26 | Original work for this project |
| Dorm upgrades, earned decor, hallway planters and Honor Roll plaque | `src/SchoolRush/Content/act1-cozy-props.png` | Drawn in the Act 1 palette by `tools/build_cozy_art.py`, 2026-12-26 | Original work for this project |
| School Garden crops and animals | `src/SchoolRush/Content/act1-crops.png`, `src/SchoolRush/Content/act1-animals.png` | Drawn in the Act 1 palette by `tools/build_crop_art.py` and `tools/build_animal_art.py`, 2026-12-26 | Original work for this project |
| Date props and dorm keepsakes | `src/SchoolRush/Content/act1-keepsakes.png` | Drawn in the Act 1 palette by `tools/build_keepsake_art.py`, 2026-12-26 | Original work for this project |
| Clara Osei and Julian Brooks | `src/SchoolRush/Content/act1-romance-cast.png` | Redrawn over the walk frames of this project's own Act 1 cast sheet, with their hair, clothes and tools drawn by `tools/build_romance_cast_art.py`, 2026-12-26 | Original work for this project |
| Act 1 title exterior | `src/SchoolRush/Content/title-act1.png` | AI-generated source sheet, `tools/process_act1_art.py`, 2026-12-24. A stray arrow on the path was painted over with the cobbles next to it, because the gate scene shows that part | Original work for this project |
| UI kit | `src/SchoolRush/Content/ui-kit.png` | AI-generated source sheets, `tools/process_ai_art.py`, 2026-12-24 | Original work for this project |
| Menu icons | `src/SchoolRush/Content/menu-icons.png` | Drawn in the cozy palette by `tools/build_menu_icons.py`, 2026-12-26; no outside services | Original work for this project |
| UI frames | `src/SchoolRush/Content/ui.png` | Original, `tools/style_art.py`, 2026-12-23 | Original work for this project |
| Title exterior | `src/SchoolRush/Content/title.png` | AI-generated source sheet, `tools/process_ai_art.py`, 2026-12-24 | Original work for this project |
| Heading font | `src/SchoolRush/Content/font.png` | Existing project bitmap font | Original work for this project |
| HUD body font | `src/SchoolRush/Content/body-font.png` | JetBrains Mono Bold rasterized per pixel size by `tools/build_body_font.py` | SIL Open Font License 1.1 (JetBrains) |
| Act 1 music, effects and voices | `src/SchoolRush/Content/audio/elevenlabs/**` | AI-generated with ElevenLabs; clip list and spoken lines in `audio-manifest.json` | Under the terms of the ElevenLabs account that generated them |
| Character talk sounds | `src/SchoolRush/Content/audio/talk/*.wav` | Synthesized by `tools/build_talk_voices.py`; no recordings or outside services | Original work for this project |
| Instruments and applause | `src/SchoolRush/Content/audio/instruments/*.wav` | Synthesized by `tools/build_music_notes.py`, 2026-12-26; no recordings or outside services. The songs in `SongCharts` were written for this project | Original work for this project |
| School Garden sounds | `src/SchoolRush/Content/audio/garden/*.wav` | Synthesized by `tools/build_garden_sounds.py`; no recordings or outside services | Original work for this project |
| Romance chimes | `src/SchoolRush/Content/audio/romance_heart_chime.wav`, `src/SchoolRush/Content/audio/romance_confession.wav` | Synthesized by `tools/build_romance_sfx.py`; no recordings or outside services | Original work for this project |
| Fallback audio | `src/SchoolRush/Content/audio/*.wav` | Existing project synthesis, played only when an ElevenLabs clip is missing | Original work for this project |

Reference screenshots and sprite crops used only for the style study are kept outside this repository. They are not shipped.

No third-party art pack was purchased or used. The only third-party asset is the JetBrains Mono typeface, which the SIL Open Font License 1.1 allows to be embedded and redistributed with the game.
