# Sizzle Streak Sort - playable ad assets

Assets for 2 level(s), taken from the game exactly as it looks on a 1080x1920 portrait screen.
No game code is included: every object keeps only Unity's own components (Canvas, Image, TextMeshPro, CanvasGroup,
layout groups). All files keep their .meta, so references work after import.

## What's inside
- `PlayableExport/Level1`, `Level2`: `Playable_LevelN.unity` (open this) and `Screen_LevelN.prefab` = the whole screen:
  background, customers with order bubbles, counter, grills with skewers and food, HUD, booster bar. Popups that are
  hidden in the scene (Well Done, tutorial hand, tip, toast) are in it too, switched off.
- `PlayableExport/Pieces`: single prefabs of the main parts: Tray (grill + skewer + food slots), Customer (body, head,
  eyes, order bubble), HUD pills, BoosterBar, WellDone, TutorialHand, ServeSkewer, Tip, Toast.
- `GrillSort/Art/...`: the sprites these use, plus each level's foods with their sear / sauce looks, the customers'
  blink frames and the cook-show flames and sauce bottle.
- `GrillSort/Audio/...`: pick, drop (3), invalid, sizzle, serve, coin, win, click, pop, star, whoosh, popup, music.
- Font: M PLUS Rounded 1c Black (SIL Open Font License) as a TextMeshPro font asset (needs TMP Essentials).

## Setup
Unity 6 (6000.3) or newer with the Unity UI package (com.unity.ugui, it includes TextMeshPro).
If the texts don't show, import TextMeshPro's essentials once: Window > TextMeshPro > Import TMP Essential Resources.
Captured on a 1080x1920 screen: preview it in a 1080x1920 (9:16) Game view. Canvas: Screen Space Overlay, Scale With Screen Size 1080x1920,
match width. The EventSystem has no input module: add the one your project uses.

## How the game plays (what to rebuild)
- Each grill holds one skewer; food hangs from the top. Drag any piece: it and every piece below it move together.
- A drop is allowed when the target skewer is empty or its bottom piece is the same food, and the group fits (4 pieces).
- A skewer with 4 of the customer's food is served: cook show, the skewer flies to the customer's plate, the bubble
  shows a check, the customer leaves and the next one steps up. Level 1 = 2 customers, tutorial hand on.

## Motion (from the game code; times in seconds)
- Pick up: piece lifts 70 px over 0.16, grill glow fades in 0.18.
- Drop: flight 0.36 (arc), land 0.22 ease-in, then a bounce (scale 1.16, 0.26). Several pieces: 0.12 apart, the drop
  sound rises in pitch each time.
- Wrong drop: grill shakes 8 px for 0.2 + invalid sound.
- Serve: cook show ~1.75 (flames flare under each piece bottom-up on each fan stroke, then the sauce bottle tips and
  glazes them), skewer lifts, turns flat and shrinks into the customer's plate; customer leaves (bubble 0.2, body down
  0.3 ease-in); next customer rises 0.35 (overshoot), bubble pops 0.3 (overshoot).
- Orders bar fills in 0.4 (ease-out); the orders pill bounces (1.14, 0.3).
- Customers blink every 2.2-5.5 s (frames 1-2-3-3-2-1, 35 ms each).
