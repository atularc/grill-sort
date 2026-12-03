# Art direction v2: market-level reskin (2026-12-04)

**Why:** iKame approved the core and the 50 levels (2026-12-04), but said the art and GUI are below market level.
**References:** Skewer Jam (iKame's own game: the bar for art, UI and sizes), Foodie Pop and Foodie Fever, and Satay
Grill (game juice). Aaron also asked for Korean BBQ. On gloss he said: "a bit of gloss, but it's subtle and not applied
to every asset".
**Core unchanged:** vertical trays, food hanging from the top, drag a piece plus everything below it, the order queue.
**Research frames:** `Research/ArtRef/` (git-ignored).

## Look rules
- **Background:** flat, calm colour fields; no painted scene behind the board. The first world is a Korean street stall
  (pojangmacha): orange tarp, paper lanterns, Hangul menu boards (떡볶이 순대 어묵 / 김밥 오뎅 튀김), terracotta wood wall,
  honey-wood counter, and a plain warm beige floor under the trays. The food carries the colour.
- **Food:** chunky, simplified, soft 3D clay volume; a darker same-hue outline (never black); 2-3 tone cel shading;
  one small soft highlight; light grill marks.
- **Gloss rule:** only food, coins/stars and a few hero icons get a highlight. Panels, pills, discs and buttons are
  matte: a flat lighter top band, a darker bottom lip, a small soft dot at most, and never a mirror streak.
- **Customers (v2b, after user feedback 2026-12-04):** 2D painted cartoon like Foodie Fever, Cooking Madness and
  Cooking Fever.
  - **Framing:** head to hips, both arms and hands, a three-quarter turn and natural proportions (not chibi). Each
    person has their own pose and prop: finger-heart, helmet under the arm, notebook, cane, thumbs up, and so on.
  - **Look:** a distinct silhouette and one main colour per person.
  - **Display:** drawn at 37% scale behind the counter, with the order card above.
  - **Set:** `ArtSource/V2/cut/people2/`, 14 people. The first soft-3D bust set (`people/`) was rejected as "not
    good". One character was removed at the user's request; `cut_v2.py` skips it.
- **Banner ad on every screen** (Skewer Jam): a 200 px dark strip at the bottom (1720-1920), an adaptive banner, and a
  red remove-ads x. The level layout ends above it: boosters at y 1610, the pause button bottom-right.
- **Win screen = Skewer Jam:**
  - the level dimmed underneath, and a big two-line yellow→orange "Level Completed!";
  - an "Up next" booster track (framed squares, a green check on the earned one);
  - a coin pile with the amount, the X2 X3 X5 X3 X2 bar with a pink pointer;
  - a green "Completed + coins" button, an orange "Claim + coins" button with a video tag, and the banner.
- **Popups:** red round close button at the top-right of the header. "Booster Unlocked" card: name in yellow
  gradient text, the icon on a glow, a one-line description and Claim.

## Palette
| Use | Hex |
|---|---|
| Panel cream / inner rim | #FFF6E2 / #EECEA6 |
| Panel outline | #E2802E |
| Header yellow / top band / lip | #FFD148 / #FFE478 / #ECA026 |
| Title brown | #A84E24 |
| Peach well | #F6DEC4 |
| Green button top / body / lip / outline | #96E450 / #62C42E / #3E921E / #2C7016 |
| Red button | #FF7C6C / #F04C42 / #BE2E2A / #96201E |
| Blue button | #78C8FF / #3EA4F0 / #2274C4 / #1A58A0 |
| Gold button | #FFE26E / #FFC434 / #DE8E16 / #B06812 |
| HUD pill | #3A1A0E at 59% alpha |
| Praise sticker | #9654E2 on a white outline |

## Sizes (1080x1920 layout)
| Element | Size |
|---|---|
| Popup panel | 960 wide, radius 52, outline 11 |
| Header tab | 830 x 190 (bump 34% wide), title Fredoka Bold 66 |
| Big button / small button | 420 x 160 / 270 x 160, label 56-64 |
| Toggle tile | 150 x 150 |
| Booster disc / settings disc | 156 / 110, icon 96 / 70 |
| Count badge / plus badge | 54 |
| HUD pill | 260 x 64, numbers 40; level 50 + combo bar 250 x 26 |
| Order card | 186 x 132, order skewer 138 long |
| Plate | 176 x 74 |
| Tray | 182 wide (vertical stretch keeps the frame ends) |
| Food | 144 wide |

## The cook show (Satay Grill juice on our vertical tray)
| Time | Beat |
|---|---|
| 0.0-0.35 s | The last piece drops in with a small bounce; a gold glint sweeps down the skewer (0.38-0.62 s). |
| 0.55-2.0 s | A golden glow appears behind the tray; flames rise at every slot and flicker; a bamboo fan waves at the side; embers rise. |
| 1.25-2.15 s | A gochujang bottle sweeps top to bottom; each piece it passes turns glossy red ("Glazed!"). |
| 2.05 s | "Sizzling!" pops. |
| 2.55-3.6 s | The skewer lifts, turns flat and shrinks, then flies in an arc with a sparkle trail onto the customer's plate. |
| 3.55-3.8 s | Squash landing; "+10"; a heart over the customer; NICE! sticker and 3 stars pop on the order card. |

Preview: `Docs/Mockups/V2-CookShow.mp4`.

## Files
- **Figma sheets:** `ArtSource/V2/sheets/`, cut into sprites by `Tools/ArtPipeline/cut_v2.py` → `ArtSource/V2/cut/`.
- **UI kit:** drawn in code by `Tools/ArtPipeline/make_ui_v2.py` → `ArtSource/V2/ui/` (zero credits, crisp, 9-slice
  borders in `borders.json`).
- **Mockups:** `Tools/ArtPipeline/compose_v2_mockups.py` and `make_v2_cookshow.py` → `Docs/Mockups/V2-*`.
- **Build size:**
  - In-game food at 256 px and customers at about 384 px.
  - All UI as small 9-slice sprites.
  - Everything in ASTC atlases.
  - Old art sets leave the atlases once v2 is in.

## Credits used
16 Figma images on 2026-12-04:
- 8 food / people / tray / props / icons / background
- 2 more people sheets in the first style
- 5 people sheets in the v2b style (1 redone for framing)
- 1 replacement sheet (jogger, gamer, chef)
