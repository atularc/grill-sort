# 50-level plan on iKame's Level Curve (2026-12-01)

Source: iKame Workspace sheet, tab **Level Curve** (Curve, Attempt Per User, New Blocker/Mechanic) and its win-rate
targets: **Easy 90-100%, Normal 75-90%, Hard 35-50%, Super/Very Hard 15-30%**. This replaces the old sawtooth
(Hard x5 / Super Hard x0) in `LevelDesignPlan.md` 3.5. Built by `Grill Sort > Design 50 Levels (iKame curve)`
(`Editor/CurveLevels.cs`), report in `Docs/LevelCurveReport.md`.

## Rules taken from the sheet (nothing added)
- **Tier of every level** = the sheet's Curve column (Easy / Normal / Hard / Very Hard).
- **Win-rate band** = the sheet's WIN RATE box: Easy 90-100%, Normal 75-90%, Hard 35-50%, Super Hard 15-30% (the
  Curve column calls that tier "VERY HARD").
- **Target inside the band** = the sheet's Attempt Per User: the tier's lowest attempts aim at the top of the band, its
  highest at the bottom (Easy 1 -> 1.15, Normal 1.2 -> 1.99, Hard 2 -> 2.99, Very Hard 3 -> 4.49).
  Example: L49 Very Hard, 4.49 attempts -> 15%; L15 Very Hard, 3 attempts -> 30%.
- **New mechanic levels** = the sheet's "New Blocker/Obstacle/Mechanic" rows: 5, 11, 20, 30, 40 ("Everyone can pass
  this level" = Easy).

How the win rate is measured: before release there are no players, so each candidate board is played 200 times by a
bot that serves when it can and otherwise plays a random legal move (`DemoLevels.WinRate`). A board is kept only when
the bot's win rate is inside the sheet's band. The bot plays worse than a person, so real players will win a little
more often than these numbers; the real rates come from iKame's tracking after launch and are tuned then.

Every level is also **proven winnable** by the solver, and its solution is replayed on a fresh board before it is kept.

What the sheet does NOT give (trays, orders, foods, order size, how many "?" pieces): these are the board's building
blocks. They start from the 5-tier demo recipes Aaron approved and are only there to reach the sheet's win rate; the
designer tries boards with 0-2 extra empty slots until one lands in the band.

## Mechanics (one new one on each "Easy + New Mechanic" level of the sheet)
| Level | New mechanic | Status |
|---|---|---|
| 5 | Wrapped "?" food (hidden until it is the bottom piece) | built, used in the demo |
| 11 | Locked tray (opens when the food on its sign is served) | built, used in the demo |
| 20 | Countdown tray: a locked tray whose sign shows a number; every served order counts it down, it opens at 0 | built 2026-12-01 (Board, Solver, sign with the number) |
| 30 | Frozen tray: ice over a tray; nothing can be taken out (food can still be dropped on it, and it can be served); every served order melts it by one | built 2026-12-01 (Board, Solver, `Generated/ice_sheet.png` + `snowflake.png` from `Tools/ArtPipeline/make_ice.py`) |
| 40 | ~~Bigger orders: 6 pieces per order~~ dropped 2026-12-09 (the user: the 6-piece grill was too tall); L40 is a plain breather | trays of 6 still supported, unused |

After its teaching level each mechanic keeps coming back: countdown on 22, 24, 26, 28, 34, 37, 41, 43, 45; ice on 31,
33, 35, 36, 38, 42, 44, 46, 48 (the exact boards are in `Docs/LevelCurveReport.md`). A Normal level carries one blocker
on top of the board: a food lock PLUS ice / countdown measured 52-65%, under the sheet's 75-90%.

Order size: 4 pieces in L1-5, 5 from L6 (6 on L40 / L42 until 2026-12-09, dropped: every level is 4 or 5). Orders per level stay at 7-9: measured 2026-12-01, boards of 10+ orders were almost never solvable (0 of ~24 tried per size), 8 orders solve and cover bot win rates from 25% to 100%; 8-9 orders is ~25-35 moves, inside the sheet's 2-5 minutes per level. Trays on screen include **2 empty helper
trays** in every level, as in the approved demo (the late 2nd helper made every tier far too hard, see
`LevelDesignPlan.md` Decisions). Look-alike foods start at L16.

## The 50 levels
Trays = trays on screen (customers + 2 helpers). "?" = wrapped pieces on screen + per queued tray. Lock:
customer = a customer tray opened by the first order on screen; queue = a customer tray opened by a food that only
arrives later (plan ahead). Locks never sit on an empty helper tray: that left the player one helper and made an Easy
level measure 33% (2026-12-01).

| Lv | iKame curve | Attempts | Order size | Trays | Orders | Foods | Look-alikes | "?" | Lock | New |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Easy | 1 | 4 | 3 | 2 | 2 | - | - | - | tutorial (hand-made) |
| 2 | Easy | 1 | 4 | 4 | 3 | 3 | - | - | - |  |
| 3 | Easy | 1.15 | 4 | 5 | 4 | 3 | - | - | - | queue (tip) |
| 4 | Easy | 1.15 | 4 | 5 | 6 | 4 | - | - | - |  |
| 5 | Easy | 1 | 4 | 5 | 6 | 4 | - | 2 + 1 | - | **"?" food** |
| 6 | Normal | 1.2 | 5 | 5 | 7 | 5 | - | 2 + 1 | - |  |
| 7 | Normal | 1.2 | 5 | 5 | 7 | 5 | - | 3 + 1 | - |  |
| 8 | Normal | 1.25 | 5 | 5 | 8 | 5 | - | 3 + 1 | - |  |
| 9 | Normal | 1.3 | 5 | 6 | 8 | 6 | - | 3 + 1 | - |  |
| 10 | **Hard** | 2 | 5 | 6 | 8 | 7 | - | 4 + 1 | - |  |
| 11 | Easy | 1 | 5 | 5 | 7 | 5 | - | 2 + 0 | customer | **locked tray** |
| 12 | Normal | 1.4 | 5 | 5 | 8 | 5 | - | 3 + 1 | customer |  |
| 13 | Normal | 1.45 | 5 | 6 | 8 | 6 | - | 3 + 1 | - |  |
| 14 | Normal | 1.5 | 5 | 6 | 8 | 6 | - | 3 + 1 | customer |  |
| 15 | **Very Hard** | 3 | 5 | 6 | 9 | 7 | - | 4 + 2 | queue |  |
| 16 | Normal | 1.55 | 5 | 6 | 8 | 6 | pairs | 3 + 1 | - | look-alikes start |
| 17 | Normal | 1.6 | 5 | 6 | 8 | 6 | pairs | 3 + 1 | customer |  |
| 18 | Normal | 1.65 | 5 | 6 | 8 | 7 | pairs | 3 + 1 | customer |  |
| 19 | **Hard** | 2.5 | 5 | 6 | 9 | 7 | pairs | 4 + 2 | customer |  |
| 20 | Easy | 1 | 5 | 5 | 7 | 5 | - | 2 + 0 | customer | **countdown tray** (to build) |
| 21 | Normal | 1.5 | 5 | 6 | 8 | 7 | pairs | 3 + 1 | customer |  |
| 22 | Normal | 1.55 | 5 | 6 | 8 | 7 | pairs | 3 + 1 | customer |  |
| 23 | Normal | 1.6 | 5 | 6 | 8 | 7 | pairs | 3 + 1 | - |  |
| 24 | Normal | 1.65 | 5 | 6 | 8 | 7 | pairs | 3 + 1 | customer |  |
| 25 | **Hard** | 2.99 | 5 | 6 | 9 | 7 | pairs | 4 + 2 | customer |  |
| 26 | Normal | 1.7 | 5 | 6 | 8 | 7 | pairs | 3 + 1 | customer |  |
| 27 | Normal | 1.75 | 5 | 6 | 8 | 7 | pairs | 3 + 1 | customer |  |
| 28 | Normal | 1.8 | 5 | 6 | 8 | 7 | pairs | 4 + 1 | - |  |
| 29 | **Very Hard** | 3.5 | 5 | 6 | 9 | 8 | pairs | 4 + 2 | queue |  |
| 30 | Easy | 1 | 5 | 5 | 7 | 5 | - | 2 + 0 | customer | **frozen food** (to build) |
| 31 | Normal | 1.6 | 5 | 6 | 8 | 7 | pairs | 3 + 1 | customer |  |
| 32 | Normal | 1.65 | 5 | 6 | 8 | 7 | pairs | 3 + 1 | customer |  |
| 33 | Normal | 1.7 | 5 | 6 | 8 | 8 | pairs | 4 + 1 | - |  |
| 34 | Normal | 1.75 | 5 | 6 | 8 | 8 | pairs | 4 + 1 | customer |  |
| 35 | **Hard** | 2.5 | 5 | 6 | 9 | 8 | pairs | 4 + 2 | customer |  |
| 36 | Normal | 1.8 | 5 | 6 | 8 | 8 | pairs | 4 + 1 | customer |  |
| 37 | Normal | 1.85 | 5 | 6 | 8 | 8 | pairs | 4 + 1 | customer |  |
| 38 | Normal | 1.9 | 5 | 6 | 8 | 8 | pairs | 4 + 1 | customer |  |
| 39 | **Very Hard** | 4 | 5 | 6 | 9 | 8 | pairs | 5 + 2 | queue |  |
| 40 | Easy | 1 | 5 | 5 | 7 | 5 | - | 2 + 0 | - |  |
| 41 | Normal | 1.65 | 5 | 6 | 8 | 8 | pairs | 4 + 1 | customer |  |
| 42 | Normal | 1.7 | 5 | 6 | 8 | 7 | pairs | 3 + 1 | - |  |
| 43 | Normal | 1.75 | 5 | 6 | 8 | 8 | pairs | 4 + 1 | customer |  |
| 44 | Normal | 1.8 | 6 | 5 | 7 | 5 | pairs | 3 + 1 | customer |  |
| 45 | **Hard** | 2.7 | 5 | 6 | 9 | 8 | pairs | 4 + 2 | customer |  |
| 46 | Normal | 1.85 | 5 | 6 | 8 | 8 | pairs | 4 + 1 | customer |  |
| 47 | Normal | 1.9 | 6 | 5 | 7 | 6 | pairs | 4 + 1 | - |  |
| 48 | Normal | 1.95 | 5 | 6 | 8 | 8 | pairs | 4 + 1 | customer |  |
| 49 | **Very Hard** | 4.49 | 5 | 6 | 9 | 8 | pairs | 4 + 2 | customer |  |
| 50 | Normal | 1.7 | 5 | 6 | 8 | 8 | pairs | 4 + 1 | customer |  |

Hard and Very Hard levels show the red HARD / VERY HARD tag and pay x2 coins (already in the game).
The numbers are the starting recipe; the designer keeps the first candidate board whose bot win rate lands in the
level's band, and the report lists what each level really measured.

Extra tray: never more than 6 trays on screen (user rule), so on the 6-tray levels the booster says "No room for an
extra tray here!". A 7th grill was tried on 2026-12-01 and removed.
