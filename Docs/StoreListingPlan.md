# Store listing graphics: reference study + plan (2026-12-08)

References: 16 competitor Play listings in `Research/ArtRef/Store/<package>/ss00..ssNN.png` (+ `sheet.png`).

## 1. What the references do

| Game | Shot 1 | Gameplay shots | Character | Caption |
|---|---|---|---|---|
| **Food Sort** (`com.grill.sort...`) | Painted key art: chef holding a skewer platter over sizzling grills, logo on top, NO caption | Gameplay full-bleed (no phone frame); one move blown up: 3 giant glowing hot dogs + thick yellow arrows | Chef on shot 1 (+ repeated as last) | 2 lines, white bold, red stroke, on a wavy orange band at the bottom + a big food prop (skewer) on the band's right |
| **Food Pop** (`com.abi.foodpop`) | Gameplay | Full-bleed, hand pointer + glow on the tapped item | **A different cute customer on EVERY shot, bottom-left, big (~40% width), overlapping the caption band, waving / posing** | 2 lines on a curved coloured band; band colour changes per shot |
| **Foodie Fever** | Gameplay with pop-out arrow + hand | Full-bleed | Customers big at the top of every shot (cropped busts at the counter); 2 painted landscape key arts at the end (cheering crowd + server) | none |
| **Foodie Frenzy** | Gameplay | Full-bleed + giant glowing pieces | none; a **food prop on every ribbon** | Ribbon banner bottom, colour per shot |
| **Hot Pot Go** (iKame) | Gameplay | Full-bleed, hand | Landscape key art at the end: chef + customers around the food | 1 line on an orange band at the bottom |
| **Skewer Jam** (iKame) | Gameplay | Full-bleed, hand + giant spatula prop | none; food prop on each band | Wavy rainbow band bottom, 2 short words |
| **Triple Food Sort** | Gameplay | Zoomed glowing burger + arrows; one shot = food collage; last = Well Done | Granny customer in one shot | Big yellow 2-word caption on a blue band |
| **Satay Grill** | Gameplay | Plain | none | 2 lines on top, last = Level Complete |
| Skewer Time | Gameplay | Plain | Crowd shot "Order Rush", dress-up shot | Ribbon on top |

**Common rules (what we copy):**
1. Shot 1 = painted key art with the characters, the food on the grill and the logo (Food Sort, Foodie Fever, Hot Pot).
2. A character appears on every shot, big, bottom corner, overlapping the caption band (Food Pop). Ours: **our customers** (user pick 2026-12-08), a different one per shot.
3. Gameplay fills the whole shot, no phone frame (every reference). The old `Store/GooglePlay` shots used a phone frame: wrong.
4. One action is blown up per shot: oversized glowing piece / skewer + thick yellow arrow + hand pointer (Food Sort, Triple Food, Food Pop).
5. Caption = 2-3 punchy words, 2 lines, bold white with a thick coloured stroke, on a wavy band at the bottom; band colour per shot; a food prop on the band (Food Sort, Food Pop, Foodie Frenzy, Skewer Jam).
6. A win / rewards shot near the end (Triple Food, Satay Grill).
7. Feature graphic = landscape key art: crowd + food + logo on the left (Foodie Fever, Hot Pot).

## 2. Our set (8 phone shots 1080x1920 + feature graphic 1024x500)

| # | Caption | Content (real game capture unless noted) | Corner customer | Reference |
|---|---|---|---|---|
| 01 | (logo only) | Painted key art: our customers cheering behind the stall counter, a grill of sizzling sorted skewers in front, logo on top | crowd | Food Sort ss01 |
| 02 | SORT THE / SKEWERS! | Level 14, a giant glowing piece lifted out with a yellow arrow to its tray + hand | ginger boy | Food Sort ss02, Food Pop ss00 |
| 03 | SIZZLE & / SERVE! | Cook show: flames on the finished skewer, blown-up flaming skewer | braids lady | Skewer Jam, Food Sort |
| 04 | HAPPY / CUSTOMERS | Serve moment: heart + "Yummy!", zoomed customer with plated skewer | granny | Food Pop ss02 |
| 05 | UNWRAP / SURPRISES | Mystery "?" foil + locked tray, blown-up "?" piece popping open | curly boy | Food Sort ss03 |
| 06 | MELT THE / ICE! | Frozen tray level, blown-up ice tray | pigtails girl | Food Sort ss03 |
| 07 | HANDY / BOOSTERS | Booster bar blown up (Undo, Hint, Shuffle, Extra Tray) | blond guy | Food Sort "Useful power-ups" |
| 08 | TASTY / REWARDS | "Well Done!" win screen with coins | ponytail girl | Triple Food ss05, Satay ss08 |
| FG | (logo left) | Landscape key art: customers at the counter + grill, logo on the left | crowd | Foodie Fever ss07, Hot Pot ss06 |

Icon stays `Assets/GrillSort/Icon/app_icon_v4.png` (user, 2026-12-08: "use this on all icons").

## 3. Art needed
- Key art (01) and feature graphic: painted in Figma with our customer images as the reference so the people match the game.
- Corner customers: our bust art has no hands; Food Pop's corner characters wave. Figma "cheering / waving, hands visible" versions of our 7 customers, from their own art as the reference.
- Everything else: real Editor captures (`Screenshots/store/`) + compositing (`Tools/ArtPipeline/make_store_assets.py`).
