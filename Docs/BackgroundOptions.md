# Level background options (2026-12-04)

Sheet for the client: `Docs/Mockups/V2-Background-Options.png` (in game, one row, Level 13).
Reference sheet: `Research/ArtRef/Top-Food-Sort-Games.png` (store screenshots, git-ignored; Grill Sort 10M+, Goods Sort 50M+,
Skewer Jam / Food Sort Frenzy 5M+, Grill Match / SkewerTime / Food Sort Puzzle 1M+, Foodie Fever).

| # | Option name | Look | Modelled on |
|---|---|---|---|
| 1 | `garden` | calm sage green garden cafe | calm palette (user) |
| 2 | `seaside` | calm pale-blue harbour | calm palette (user) |
| 3 | `lavender` | calm lilac lavender patio | calm palette (user) |
| 4 | `sakura` | pink cherry-blossom street | Skewer Jam pink world |
| 5 | `park` | city park (current) | Foodie Fever |
| 6 | `sunset` | sunset river promenade | Foodie Fever |
| 7 | `beach` | beach shack, bamboo counter | Grill Match / Food Sort |
| 8 | `restaurant` | family restaurant, orange wood | Grill Sort (10M+) |
| 9 | `grillhouse` | dark red-brown BBQ house | Skewer Jam brown |
| 10 | `diner` | retro diner, steel table | Food Sort Puzzle |
| 11 | `nightmarket` | Korean night market | our Korean theme |

## Applying the client's pick
1. In `Assets/GrillSort/Data/BackgroundOptions.json` set `"active"` to the option name (e.g. `"garden"`).
2. Run **Grill Sort > Run Full Setup**. The first world (levels 1-50) uses that background, front layer and counter
   line (`GrillSortSetup.PickedLevelTheme`). The theme keeps the name "Park", so saves don't change.
- A mix (another option's floor or tray) works too: trays are in `Art/V2/Board/` and `Board/Variants/`, and the dark
  wood floors in `Backgrounds/Park/Variants/` (`Docs/Mockups/V2-Board-Variants*.png`).

Files: sources `ArtSource/V2/sheets/bg_opt_<name>.png` (Figma, 10 images), game files
`Assets/GrillSort/Art/V2/Backgrounds/Options/<name>/`, built by `Tools/ArtPipeline/make_bg_options.py` (counter lines
in `COUNTERS`). Prompts: end of `Docs/ArtPrompts.md`.

## In use (user pick 2026-12-05): `grillhouse_window`
Grill House (counter, floor, trays) with the `restaurant` window scene above the counter (cover-scaled into the
394 px band). Files: `Art/V2/Backgrounds/Options/grillhouse_window/`. Pause button = booster-style cream disc
(`Art/V2/UI/btn_pause_disc.png`, `Tools/ArtPipeline/make_pause_v2.py`).
