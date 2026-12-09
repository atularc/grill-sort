# Level report: iKame Level Curve (designed 2026-12-09)

Plan: `Docs/LevelCurve50.md`. Built by `Grill Sort > Design 50 Levels (iKame curve)` (`Editor/CurveLevels.cs`). Every level is proven winnable by the solver and its solution replayed on a fresh board. "Bot win" = how often a bot that serves when it can and otherwise plays a random move wins (200 games, lower = harder); the band is the win rate the iKame sheet gives for the level's tier, and the target inside it comes from the sheet's Attempt Per User (more attempts = lower in the band).

| Lv | iKame curve | Attempts | Order size | Trays | Orders | Foods | Look-alike pairs | "?" | Lock | New | Par | Bot win | Sheet band | Target (attempts) | |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Easy | 1 | 4 | 3 | 2 | 2 | 0 | 0 | - |  | 3 | 100% | 90%-100% | 100% | ok |
| 2 | Easy | 1 | 4 | 4 | 3 | 3 | 0 | 0 | - |  | 5 | 100% | 90%-100% | 100% | ok |
| 3 | Easy | 1.15 | 4 | 5 | 4 | 3 | 0 | 0 | - |  | 10 | 100% | 90%-100% | 90% | ok |
| 4 | Easy | 1.15 | 4 | 5 | 6 | 4 | 0 | 0 | - |  | 16~ | 91% | 90%-100% | 90% | ok |
| 5 | Easy | 1 | 4 | 5 | 6 | 4 | 0 | 5 | - | "?" food | 13 | 100% | 90%-100% | 100% | ok |
| 6 | Normal | 1.2 | 5 | 5 | 7 | 5 | 0 | 6 | - |  | 21~ | 82% | 75%-90% | 90% | ok |
| 7 | Normal | 1.2 | 5 | 5 | 7 | 5 | 0 | 7 | - |  | 26~ | 87% | 75%-90% | 90% | ok |
| 8 | Normal | 1.25 | 5 | 5 | 8 | 5 | 0 | 8 | - |  | 24~ | 81% | 75%-90% | 89% | ok |
| 9 | Normal | 1.3 | 5 | 6 | 8 | 6 | 0 | 7 | - |  | 30~ | 89% | 75%-90% | 88% | ok |
| 10 | **Hard** | 2 | 5 | 6 | 8 | 7 | 0 | 8 | - |  | 27~ | 49% | 35%-50% | 50% | ok |
| 11 | Easy | 1 | 5 | 5 | 7 | 5 | 0 | 2 | customer tray opens on tomato | locked tray | 16 | 100% | 90%-100% | 100% | ok |
| 12 | Normal | 1.4 | 5 | 5 | 8 | 5 | 0 | 8 | customer tray opens on zucchini |  | 27~ | 88% | 75%-90% | 86% | ok |
| 13 | Normal | 1.45 | 5 | 6 | 8 | 6 | 0 | 7 | - |  | 26~ | 90% | 75%-90% | 85% | ok |
| 14 | Normal | 1.5 | 5 | 6 | 8 | 6 | 0 | 7 | customer tray opens on potato |  | 25~ | 83% | 75%-90% | 84% | ok |
| 15 | **Very Hard** | 3 | 5 | 6 | 8 | 6 | 0 | 12 | customer tray opens on corn |  | 32~ | 16% | 15%-30% | 30% | ok |
| 16 | Normal | 1.55 | 5 | 6 | 8 | 6 | 2 | 7 | - |  | 21~ | 80% | 75%-90% | 83% | ok |
| 17 | Normal | 1.6 | 5 | 6 | 8 | 6 | 3 | 7 | customer tray opens on sausage |  | 28~ | 84% | 75%-90% | 82% | ok |
| 18 | Normal | 1.65 | 5 | 6 | 8 | 7 | 2 | 7 | customer tray opens on onion |  | 26~ | 85% | 75%-90% | 81% | ok |
| 19 | **Hard** | 2.5 | 5 | 6 | 9 | 7 | 2 | 14 | customer tray opens on halloumi |  | 29~ | 46% | 35%-50% | 42% | ok |
| 20 | Easy | 1 | 5 | 5 | 7 | 5 | 0 | 2 | countdown tray (2 orders) | countdown tray | 19~ | 98% | 90%-100% | 100% | ok |
| 21 | Normal | 1.5 | 5 | 6 | 8 | 7 | 2 | 7 | customer tray opens on broccoli |  | 22~ | 85% | 75%-90% | 84% | ok |
| 22 | Normal | 1.55 | 5 | 6 | 7 | 6 | 2 | 6 | countdown tray (2 orders); customer tray opens on meatball |  | 20 | 76% | 75%-90% | 83% | ok |
| 23 | Normal | 1.6 | 5 | 6 | 8 | 7 | 3 | 7 | - |  | 27~ | 76% | 75%-90% | 82% | ok |
| 24 | Normal | 1.65 | 5 | 6 | 6 | 5 | 1 | 5 | countdown tray (3 orders); customer tray opens on mushroom |  | 17 | 79% | 75%-90% | 81% | ok |
| 25 | **Hard** | 2.99 | 5 | 6 | 9 | 7 | 1 | 14 | customer tray opens on mushroom |  | 31~ | 40% | 35%-50% | 35% | ok |
| 26 | Normal | 1.7 | 5 | 6 | 7 | 6 | 3 | 6 | countdown tray (2 orders); customer tray opens on bacon |  | 26~ | 84% | 75%-90% | 81% | ok |
| 27 | Normal | 1.75 | 5 | 6 | 8 | 7 | 2 | 7 | customer tray opens on meatball |  | 26~ | 79% | 75%-90% | 80% | ok |
| 28 | Normal | 1.8 | 5 | 6 | 7 | 6 | 2 | 7 | countdown tray (3 orders) |  | 25~ | 75% | 75%-90% | 79% | ok |
| 29 | **Very Hard** | 3.5 | 5 | 6 | 6 | 5 | 2 | 8 | customer tray opens on squid |  | 17~ | 30% | 15%-30% | 25% | ok |
| 30 | Easy | 1 | 5 | 5 | 6 | 4 | 0 | 2 | frozen tray (1 serve) | frozen tray | 14 | 100% | 90%-100% | 100% | ok |
| 31 | Normal | 1.6 | 5 | 6 | 8 | 7 | 1 | 7 | frozen tray (1 serve) |  | 21~ | 82% | 75%-90% | 82% | ok |
| 32 | Normal | 1.65 | 5 | 6 | 7 | 6 | 1 | 6 | customer tray opens on pineapple |  | 25~ | 82% | 75%-90% | 81% | ok |
| 33 | Normal | 1.7 | 5 | 6 | 8 | 8 | 2 | 8 | frozen tray (2 serves) |  | 27~ | 77% | 75%-90% | 81% | ok |
| 34 | Normal | 1.75 | 5 | 6 | 5 | 5 | 0 | 5 | countdown tray (2 orders); customer tray opens on mushroom |  | 16 | 86% | 75%-90% | 80% | ok |
| 35 | **Hard** | 2.5 | 5 | 6 | 9 | 8 | 1 | 14 | frozen tray (1 serve) |  | 29~ | 48% | 35%-50% | 42% | ok |
| 36 | Normal | 1.8 | 5 | 6 | 8 | 8 | 0 | 8 | frozen tray (1 serve) |  | 29~ | 81% | 75%-90% | 79% | ok |
| 37 | Normal | 1.85 | 5 | 6 | 6 | 6 | 2 | 6 | countdown tray (3 orders) |  | 15 | 78% | 75%-90% | 78% | ok |
| 38 | Normal | 1.9 | 5 | 6 | 8 | 8 | 3 | 8 | frozen tray (1 serve) |  | 25~ | 78% | 75%-90% | 77% | ok |
| 39 | **Very Hard** | 4 | 5 | 6 | 8 | 7 | 2 | 13 | customer tray opens on mushroom |  | 26~ | 28% | 15%-30% | 20% | ok |
| 40 | Easy | 1 | 5 | 5 | 7 | 5 | 0 | 2 | - |  | 21~ | 96% | 90%-100% | 100% | ok |
| 41 | Normal | 1.65 | 5 | 6 | 5 | 5 | 1 | 5 | countdown tray (2 orders); customer tray opens on pepper |  | 16 | 88% | 75%-90% | 81% | ok |
| 42 | Normal | 1.7 | 5 | 6 | 8 | 7 | 1 | 7 | frozen tray (1 serve) |  | 29~ | 79% | 75%-90% | 81% | ok |
| 43 | Normal | 1.75 | 5 | 6 | 7 | 7 | 1 | 7 | countdown tray (2 orders) |  | 23~ | 78% | 75%-90% | 80% | ok |
| 44 | Normal | 1.8 | 5 | 6 | 8 | 8 | 2 | 8 | frozen tray (1 serve) |  | 23~ | 75% | 75%-90% | 79% | ok |
| 45 | **Hard** | 2.7 | 5 | 6 | 7 | 6 | 2 | 10 | countdown tray (2 orders); customer tray opens on tomato |  | 24~ | 44% | 35%-50% | 39% | ok |
| 46 | Normal | 1.85 | 5 | 6 | 6 | 6 | 2 | 6 | frozen tray (1 serve) |  | 14 | 80% | 75%-90% | 78% | ok |
| 47 | Normal | 1.9 | 5 | 6 | 8 | 7 | 1 | 8 | - |  | 29~ | 86% | 75%-90% | 77% | ok |
| 48 | Normal | 1.95 | 5 | 6 | 7 | 7 | 1 | 7 | frozen tray (1 serve) |  | 23~ | 80% | 75%-90% | 76% | ok |
| 49 | **Very Hard** | 4.49 | 5 | 6 | 8 | 7 | 3 | 12 | customer tray opens on squid |  | 27~ | 19% | 15%-30% | 15% | ok |
| 50 | Normal | 1.7 | 5 | 6 | 8 | 8 | 1 | 8 | customer tray opens on onion |  | 27~ | 83% | 75%-90% | 81% | ok |

50 of 50 levels inside their band. `~` = solution from the fallback search (not proven shortest).
New mechanics: "?" food L5, locked tray L11, countdown tray L20, frozen tray L30 (6-piece orders dropped 2026-12-09).

## Boards (top of each tray first; `*` = wrapped; `[H]` = helper tray; `lock:x` = opens when x is served)

### Level 1: Easy, par 3
On screen:
- corn order: corn, corn, corn, pepper
- pepper order: pepper, pepper, pepper, corn
- [H]: (empty)
Queue (arrives in this order):

### Level 2: Easy, par 5
On screen:
- [H]: (empty)
- zucchini order: zucchini, zucchini, halloumi, halloumi
- meatball order: meatball, zucchini, zucchini, halloumi
- [H]: (empty)
Queue (arrives in this order):
- 1. halloumi order: halloumi, meatball, meatball, meatball

### Level 3: Easy, par 10
On screen:
- [H]: (empty)
- tomato order: tomato, corn, beef, tomato
- corn order: corn, corn, tomato, tomato
- beef order: beef, tomato, corn, tomato
- [H]: (empty)
Queue (arrives in this order):
- 1. tomato order: tomato, beef, beef, tomato

### Level 4: Easy, par 16
On screen:
- [H]: (empty)
- mushroom order: mushroom, shrimp, mushroom, shrimp
- shrimp order: shrimp, mushroom, mushroom, pineapple
- pineapple order: pineapple, pineapple, mushroom, shrimp
- [H]: (empty)
Queue (arrives in this order):
- 1. beef order: beef, beef, shrimp, pineapple
- 2. shrimp order: shrimp, shrimp, beef, mushroom
- 3. mushroom order: mushroom, mushroom, beef, shrimp

### Level 5: Easy, par 13
On screen:
- [H]: (empty)
- zucchini order: zucchini*, onion, zucchini, zucchini
- potato order: potato, zucchini, chicken, chicken
- chicken order: chicken*, potato, potato, potato
- [H]: (empty)
Queue (arrives in this order):
- 1. onion order: onion, onion, potato*, chicken
- 2. potato order: potato, potato, onion*, zucchini
- 3. zucchini order: zucchini, potato*, zucchini, zucchini

### Level 6: Normal, par 21
On screen:
- [H]: (empty)
- halloumi order: halloumi, pepper, bacon, tomato, tomato
- tomato order: tomato, tomato, bacon*, bacon, bacon
- bacon order: bacon, tomato*, halloumi, halloumi, halloumi
- [H]: (empty)
Queue (arrives in this order):
- 1. onion order: onion*, onion, pepper, bacon, pepper
- 2. pepper order: pepper, onion, onion, onion*, bacon
- 3. bacon order: bacon, halloumi, halloumi*, halloumi, pepper
- 4. halloumi order: halloumi, halloumi, halloumi*, bacon, bacon

### Level 7: Normal, par 26
On screen:
- [H]: (empty)
- pineapple order: pineapple*, tomato, squid, tomato, bacon
- tomato order: tomato*, pineapple, pineapple, squid, pineapple
- squid order: squid, tomato, bacon, pineapple*, tomato
- [H]: (empty)
Queue (arrives in this order):
- 1. bacon order: bacon, bacon, squid*, squid, broccoli
- 2. broccoli order: broccoli, bacon, bacon*, broccoli, pineapple
- 3. pineapple order: pineapple*, bacon, bacon, broccoli, broccoli
- 4. bacon order: bacon, bacon, pineapple*, pineapple, pineapple

### Level 8: Normal, par 24
On screen:
- [H]: (empty)
- tomato order: tomato, tomato, broccoli, broccoli, broccoli
- broccoli order: broccoli, bacon, tomato, tomato, tomato
- bacon order: bacon*, salmon*, broccoli, salmon*, bacon
- [H]: (empty)
Queue (arrives in this order):
- 1. salmon order: salmon*, salmon, bacon, bacon, bacon
- 2. corn order: corn*, corn, bacon, salmon, salmon
- 3. bacon order: bacon, corn, broccoli, corn*, corn
- 4. broccoli order: broccoli, broccoli, salmon*, salmon, bacon
- 5. salmon order: salmon, salmon, bacon, broccoli*, broccoli

### Level 9: Normal, par 30
On screen:
- [H]: (empty)
- tomato order: tomato, chicken, bacon, chicken, bacon
- chicken order: chicken, tomato, tomato, bacon*, tomato
- bacon order: bacon, tomato*, zucchini, chicken, chicken
- zucchini order: zucchini*, zucchini, bacon, potato, potato
- [H]: (empty)
Queue (arrives in this order):
- 1. potato order: potato*, zucchini, zucchini, shrimp, shrimp
- 2. shrimp order: shrimp, shrimp, tomato, tomato*, potato
- 3. tomato order: tomato, chicken, shrimp*, chicken, chicken
- 4. chicken order: chicken, chicken, tomato*, tomato, potato

### Level 10: Hard (Hard), par 27
On screen:
- [H]: (empty)
- corn order: corn, zucchini, onion, shrimp, shrimp
- zucchini order: zucchini*, sausage, corn, corn, sausage
- sausage order: sausage, sausage*, zucchini, zucchini*, corn
- shrimp order: shrimp, chicken, sausage, corn*, chicken
- [H]: (empty)
Queue (arrives in this order):
- 1. chicken order: chicken, shrimp, shrimp, onion*, onion
- 2. onion order: onion, chicken*, tomato, tomato, chicken
- 3. tomato order: tomato, onion*, corn, corn, corn
- 4. corn order: corn, corn*, zucchini, tomato, tomato

### Level 11: Easy, par 16
On screen:
- [H]: (empty)
- tomato order: tomato, tomato, shrimp, beef, beef
- shrimp order: shrimp, shrimp*, tomato*, tomato, tomato
- beef order lock:tomato: beef, beef, shrimp, shrimp, potato
- [H]: (empty)
Queue (arrives in this order):
- 1. potato order: potato, mushroom, beef, mushroom, mushroom
- 2. mushroom order: mushroom, tomato, potato, potato, potato
- 3. tomato order: tomato, shrimp, shrimp, shrimp, mushroom
- 4. shrimp order: shrimp, shrimp, tomato, tomato, tomato

### Level 12: Normal, par 27
On screen:
- [H]: (empty)
- zucchini order: zucchini, beef, beef, beef, zucchini
- beef order: beef, zucchini*, zucchini, zucchini*, squid
- squid order lock:zucchini: squid*, squid, zucchini, pineapple, pineapple
- [H]: (empty)
Queue (arrives in this order):
- 1. pineapple order: pineapple, squid*, tomato, squid, beef
- 2. tomato order: tomato, tomato, pineapple, pineapple*, zucchini
- 3. zucchini order: zucchini*, zucchini, tomato, pineapple, tomato
- 4. pineapple order: pineapple, tomato, zucchini*, tomato, tomato
- 5. tomato order: tomato*, tomato, pineapple, pineapple, pineapple

### Level 13: Normal, par 26
On screen:
- [H]: (empty)
- meatball order: meatball, meatball, mushroom, mushroom, mushroom
- mushroom order: mushroom, meatball, zucchini, meatball, squid
- zucchini order: zucchini*, zucchini, onion, onion*, onion
- onion order: onion, squid, zucchini*, mushroom, squid
- [H]: (empty)
Queue (arrives in this order):
- 1. squid order: squid, meatball, chicken, onion*, chicken
- 2. chicken order: chicken, chicken*, squid, zucchini, zucchini
- 3. zucchini order: zucchini, onion, onion*, onion, onion
- 4. onion order: onion, zucchini, zucchini, zucchini*, chicken

### Level 14: Normal, par 25
On screen:
- [H]: (empty)
- potato order: potato, potato, onion, chicken, onion
- onion order: onion, potato, potato, beef*, potato
- beef order: beef, beef*, chicken, onion, onion
- chicken order lock:potato: chicken*, chicken, broccoli, broccoli, beef
- [H]: (empty)
Queue (arrives in this order):
- 1. broccoli order: broccoli, shrimp, chicken*, shrimp, shrimp
- 2. shrimp order: shrimp, shrimp, beef, broccoli*, broccoli
- 3. potato order: potato*, potato, onion, onion, onion
- 4. onion order: onion*, onion, potato, potato, potato

### Level 15: Very Hard (Hard), par 32
On screen:
- [H]: (empty)
- mushroom order: mushroom, onion*, zucchini, bacon, onion
- onion order: onion, onion, salmon, mushroom, mushroom
- salmon order: salmon*, mushroom, zucchini, onion, mushroom
- zucchini order lock:corn: zucchini, zucchini, salmon*, salmon*, salmon
- [H]: (empty)
Queue (arrives in this order):
- 1. corn order: corn, corn*, zucchini*, bacon, zucchini
- 2. bacon order: bacon*, mushroom, corn*, corn, corn
- 3. mushroom order: mushroom*, zucchini, bacon, zucchini*, zucchini
- 4. zucchini order: zucchini, bacon, mushroom*, mushroom*, mushroom

### Level 16: Normal, par 21
On screen:
- [H]: (empty)
- corn order: corn, corn, salmon*, sausage*, salmon
- salmon order: salmon, sausage, corn, corn, corn
- sausage order: sausage, sausage*, salmon, salmon, zucchini
- zucchini order: zucchini, zucchini, squid, squid, squid
- [H]: (empty)
Queue (arrives in this order):
- 1. squid order: squid, potato*, sausage, zucchini, zucchini
- 2. potato order: potato, potato*, squid, corn, corn
- 3. corn order: corn, corn*, sausage, potato, potato
- 4. sausage order: sausage, sausage*, sausage, corn, sausage

### Level 17: Normal, par 28
On screen:
- [H]: (empty)
- sausage order: sausage, sausage, halloumi, shrimp, halloumi
- halloumi order: halloumi*, sausage, sausage, shrimp, sausage
- shrimp order: shrimp, shrimp*, halloumi*, halloumi, bacon
- bacon order lock:sausage: bacon, bacon, salmon, salmon, shrimp
- [H]: (empty)
Queue (arrives in this order):
- 1. salmon order: salmon, shrimp, bacon, bacon*, potato
- 2. potato order: potato, potato, salmon*, shrimp, salmon
- 3. halloumi order: halloumi, potato, potato, shrimp*, shrimp
- 4. shrimp order: shrimp, halloumi, halloumi, halloumi*, halloumi

### Level 18: Normal, par 26
On screen:
- [H]: (empty)
- onion order: onion*, onion, halloumi, halloumi, halloumi
- halloumi order: halloumi, halloumi, pepper, onion, pepper
- pepper order: pepper*, chicken, chicken, onion, chicken
- chicken order lock:onion: chicken*, broccoli, broccoli, broccoli, pepper
- [H]: (empty)
Queue (arrives in this order):
- 1. broccoli order: broccoli, chicken*, pepper, potato, onion
- 2. potato order: potato, potato, meatball*, meatball, broccoli
- 3. meatball order: meatball, meatball, halloumi*, potato, potato
- 4. halloumi order: halloumi, halloumi, meatball, halloumi*, halloumi

### Level 19: Hard (Hard), par 29
On screen:
- [H]: (empty)
- halloumi order: halloumi*, halloumi, pineapple, pineapple, pineapple
- pineapple order: pineapple*, pineapple, zucchini, halloumi*, halloumi
- zucchini order: zucchini, zucchini, halloumi*, sausage, shrimp
- sausage order lock:halloumi: sausage, zucchini, shrimp, zucchini, shrimp
- [H]: (empty)
Queue (arrives in this order):
- 1. shrimp order: shrimp*, sausage*, mushroom, mushroom, sausage
- 2. mushroom order: mushroom*, mushroom, meatball, meatball*, shrimp
- 3. meatball order: meatball*, meatball, mushroom, halloumi*, halloumi
- 4. halloumi order: halloumi, shrimp*, shrimp, shrimp*, sausage
- 5. shrimp order: shrimp, shrimp*, halloumi, halloumi*, meatball

### Level 20: Easy, par 19
On screen:
- [H]: (empty)
- shrimp order: shrimp, shrimp, bacon, bacon, bacon
- bacon order: bacon, bacon*, shrimp, shrimp, shrimp
- mushroom order countdown:2: mushroom, mushroom*, halloumi, halloumi, halloumi
- [H]: (empty)
Queue (arrives in this order):
- 1. halloumi order: halloumi, onion, mushroom, onion, mushroom
- 2. onion order: onion, mushroom, halloumi, mushroom, mushroom
- 3. mushroom order: mushroom, onion, bacon, onion, bacon
- 4. bacon order: bacon, bacon, bacon, mushroom, mushroom

### Level 21: Normal, par 22
On screen:
- [H]: (empty)
- broccoli order: broccoli*, broccoli, meatball, meatball*, meatball
- meatball order: meatball, broccoli, broccoli, squid, broccoli
- squid order: squid, squid, pineapple, pineapple, pineapple
- pineapple order lock:broccoli: pineapple*, tomato, meatball, squid, squid
- [H]: (empty)
Queue (arrives in this order):
- 1. tomato order: tomato, tomato*, pineapple, sausage, sausage
- 2. sausage order: sausage, tomato, tomato, pepper*, pepper
- 3. pepper order: pepper*, pepper, sausage, sausage, broccoli
- 4. broccoli order: broccoli, broccoli*, pepper, broccoli, broccoli

### Level 22: Normal, par 20
On screen:
- [H]: (empty)
- meatball order: meatball, meatball*, squid, squid, squid
- squid order: squid*, meatball, broccoli, meatball*, meatball
- broccoli order countdown:2: broccoli, shrimp, shrimp, squid, squid
- shrimp order lock:meatball: shrimp, broccoli, squid, broccoli, potato
- [H]: (empty)
Queue (arrives in this order):
- 1. potato order: potato, potato, beef*, shrimp, shrimp
- 2. beef order: beef, beef, potato*, potato, squid
- 3. squid order: squid*, squid, beef, beef, broccoli

### Level 23: Normal, par 27
On screen:
- [H]: (empty)
- sausage order: sausage, shrimp, corn*, pineapple, corn
- corn order: corn, sausage, sausage*, salmon*, sausage
- salmon order: salmon, salmon, corn, shrimp, shrimp
- shrimp order: shrimp, shrimp, sausage, salmon, salmon
- [H]: (empty)
Queue (arrives in this order):
- 1. meatball order: meatball, meatball*, shrimp, pineapple, pineapple
- 2. pineapple order: pineapple, mushroom, meatball*, meatball, meatball
- 3. mushroom order: mushroom*, shrimp, shrimp, shrimp, pineapple
- 4. shrimp order: shrimp, mushroom, mushroom, mushroom*, corn

### Level 24: Normal, par 17
On screen:
- [H]: (empty)
- mushroom order: mushroom, mushroom, tomato, potato, tomato
- tomato order: tomato, corn, mushroom, mushroom*, mushroom
- corn order countdown:3: corn, tomato*, potato*, tomato, tomato
- potato order lock:mushroom: potato, corn, corn, shrimp, corn
- [H]: (empty)
Queue (arrives in this order):
- 1. shrimp order: shrimp, tomato*, potato, potato, tomato
- 2. tomato order: tomato*, tomato, shrimp, shrimp, shrimp

### Level 25: Hard (Hard), par 31
On screen:
- [H]: (empty)
- mushroom order: mushroom, mushroom*, shrimp, pineapple, onion
- onion order: onion, mushroom, mushroom, sausage*, mushroom
- sausage order: sausage, sausage*, onion, onion, onion
- shrimp order lock:mushroom: shrimp, shrimp, broccoli*, broccoli, sausage
- [H]: (empty)
Queue (arrives in this order):
- 1. broccoli order: broccoli, shrimp*, zucchini, zucchini*, shrimp
- 2. zucchini order: zucchini*, broccoli*, pineapple, pineapple, broccoli
- 3. pineapple order: pineapple, zucchini*, sausage, zucchini*, shrimp
- 4. onion order: onion, onion*, pineapple, shrimp*, shrimp
- 5. shrimp order: shrimp, shrimp, onion*, onion*, onion

### Level 26: Normal, par 26
On screen:
- [H]: (empty)
- bacon order: bacon*, salmon, bacon, bacon, salmon
- salmon order: salmon, salmon, bacon, bacon, sausage
- sausage order countdown:2: sausage, sausage*, bacon, squid*, bacon
- squid order lock:bacon: squid, squid, halloumi, sausage, sausage
- [H]: (empty)
Queue (arrives in this order):
- 1. halloumi order: halloumi, squid, squid, potato*, salmon
- 2. potato order: potato, halloumi*, halloumi, bacon, bacon
- 3. bacon order: bacon, potato, halloumi*, potato, potato

### Level 27: Normal, par 26
On screen:
- [H]: (empty)
- meatball order: meatball, mushroom*, mushroom, salmon, mushroom
- mushroom order: mushroom, mushroom, pineapple, meatball, meatball
- pineapple order: pineapple, pineapple, salmon, meatball, meatball
- salmon order lock:meatball: salmon, sausage*, pineapple, pineapple*, salmon
- [H]: (empty)
Queue (arrives in this order):
- 1. sausage order: sausage*, sausage, salmon, salmon, salmon
- 2. potato order: potato, potato, sausage*, broccoli, sausage
- 3. broccoli order: broccoli*, broccoli, potato, potato, salmon
- 4. salmon order: salmon, salmon, broccoli*, broccoli, potato

### Level 28: Normal, par 25
On screen:
- [H]: (empty)
- mushroom order: mushroom, halloumi*, sausage*, halloumi, halloumi
- halloumi order: halloumi, mushroom, mushroom, mushroom, mushroom
- sausage order: sausage, sausage, halloumi*, beef*, beef
- beef order countdown:3: beef, sausage, zucchini, sausage, sausage
- [H]: (empty)
Queue (arrives in this order):
- 1. zucchini order: zucchini, zucchini, potato, beef*, beef
- 2. potato order: potato, zucchini*, sausage, zucchini, sausage
- 3. sausage order: sausage*, potato, sausage, potato, potato

### Level 29: Very Hard (Hard), par 17
On screen:
- [H]: (empty)
- tomato order: tomato*, halloumi, tomato, tomato, halloumi
- halloumi order: halloumi, tomato, tomato*, tomato*, salmon
- salmon order: salmon, halloumi*, halloumi, potato, potato
- potato order lock:squid: potato, potato, salmon, salmon, salmon
- [H]: (empty)
Queue (arrives in this order):
- 1. squid order: squid*, squid*, tomato, potato, tomato
- 2. tomato order: tomato, tomato*, squid, squid*, squid

### Level 30: Easy, par 14
On screen:
- [H]: (empty)
- halloumi order ice:1: halloumi, halloumi, tomato, shrimp*, tomato
- beef order: beef, beef, halloumi, halloumi*, tomato
- tomato order: tomato, halloumi, beef, beef, beef
- [H]: (empty)
Queue (arrives in this order):
- 1. shrimp order: shrimp, shrimp, halloumi, halloumi, halloumi
- 2. halloumi order: halloumi, halloumi, shrimp, tomato, tomato
- 3. tomato order: tomato, tomato, shrimp, tomato, tomato

### Level 31: Normal, par 21
On screen:
- [H]: (empty)
- onion order ice:1: onion, onion, squid, mushroom, mushroom
- squid order: squid*, squid, pineapple, onion, pineapple
- pineapple order: pineapple, pineapple, onion, onion*, squid
- potato order: potato, potato, potato*, squid, pineapple
- [H]: (empty)
Queue (arrives in this order):
- 1. zucchini order: zucchini, zucchini, potato*, mushroom, mushroom
- 2. mushroom order: mushroom, chicken, zucchini*, zucchini, zucchini
- 3. chicken order: chicken*, chicken, potato, potato, potato
- 4. potato order: potato, potato, potato*, chicken, chicken

### Level 32: Normal, par 25
On screen:
- [H]: (empty)
- pineapple order: pineapple, tomato, mushroom, tomato, mushroom
- tomato order: tomato, tomato, pineapple, pineapple, mushroom
- mushroom order: mushroom, tomato, beef*, pineapple*, pineapple
- beef order lock:pineapple: beef, beef*, mushroom, potato, mushroom
- [H]: (empty)
Queue (arrives in this order):
- 1. potato order: potato, potato, beef*, chicken, beef
- 2. chicken order: chicken, mushroom, potato, potato*, mushroom
- 3. mushroom order: mushroom*, mushroom, chicken, chicken, chicken

### Level 33: Normal, par 27
On screen:
- [H]: (empty)
- sausage order ice:2: sausage*, pineapple, zucchini, tomato, pineapple
- pineapple order: pineapple, pineapple, sausage, shrimp, sausage
- shrimp order: shrimp*, mushroom, sausage, pineapple, sausage
- mushroom order: mushroom*, mushroom, shrimp, shrimp*, shrimp
- [H]: (empty)
Queue (arrives in this order):
- 1. zucchini order: zucchini, zucchini*, tomato, mushroom, mushroom
- 2. tomato order: tomato, tomato, potato*, zucchini, zucchini
- 3. potato order: potato, meatball*, meatball, tomato, meatball
- 4. meatball order: meatball*, meatball, potato, potato, potato

### Level 34: Normal, par 16
On screen:
- [H]: (empty)
- mushroom order: mushroom, mushroom*, beef, beef*, beef
- beef order: beef, tomato, mushroom, mushroom, mushroom
- tomato order countdown:2: tomato, tomato, zucchini, beef, zucchini
- zucchini order lock:mushroom: zucchini, tomato*, squid*, squid, squid
- [H]: (empty)
Queue (arrives in this order):
- 1. squid order: squid, zucchini*, squid, tomato, zucchini

### Level 35: Hard (Hard), par 29
On screen:
- [H]: (empty)
- chicken order ice:1: chicken*, chicken*, onion, onion, pineapple
- onion order: onion*, chicken, chicken, chicken, tomato
- tomato order: tomato, tomato, onion, onion, broccoli
- broccoli order: broccoli, broccoli, sausage, tomato*, tomato
- [H]: (empty)
Queue (arrives in this order):
- 1. sausage order: sausage, sausage*, chicken*, broccoli, broccoli
- 2. potato order: potato*, potato, sausage*, sausage, pineapple
- 3. pineapple order: pineapple, mushroom, potato*, potato*, potato
- 4. mushroom order: mushroom, mushroom, pineapple*, chicken*, chicken
- 5. chicken order: chicken*, chicken, pineapple, mushroom*, mushroom

### Level 36: Normal, par 29
On screen:
- [H]: (empty)
- tomato order ice:1: tomato*, squid, onion*, squid, beef
- beef order: beef, beef, pepper, tomato, tomato
- pepper order: pepper*, pepper*, tomato, mushroom, beef
- mushroom order: mushroom, squid, tomato, pepper, pepper
- [H]: (empty)
Queue (arrives in this order):
- 1. squid order: squid, onion, onion, mushroom*, mushroom
- 2. onion order: onion, chicken*, chicken, chicken, squid
- 3. chicken order: chicken, onion, pineapple, pineapple*, pineapple
- 4. pineapple order: pineapple, pineapple, chicken*, beef, mushroom

### Level 37: Normal, par 15
On screen:
- [H]: (empty)
- corn order: corn*, corn*, mushroom*, bacon, mushroom
- mushroom order: mushroom, mushroom, bacon, corn, corn
- bacon order: bacon, bacon, salmon, mushroom, corn
- salmon order countdown:3: salmon, salmon, bacon*, meatball, meatball
- [H]: (empty)
Queue (arrives in this order):
- 1. meatball order: meatball, shrimp*, salmon, salmon, shrimp
- 2. shrimp order: shrimp*, shrimp, shrimp, meatball, meatball

### Level 38: Normal, par 25
On screen:
- [H]: (empty)
- zucchini order ice:1: zucchini, zucchini, potato, potato*, shrimp
- potato order: potato, halloumi*, beef, beef, beef
- beef order: beef*, beef*, halloumi, potato, halloumi
- halloumi order: halloumi, potato, broccoli, shrimp, zucchini
- [H]: (empty)
Queue (arrives in this order):
- 1. broccoli order: broccoli, broccoli*, shrimp, shrimp, halloumi
- 2. shrimp order: shrimp, broccoli, mushroom, mushroom*, broccoli
- 3. mushroom order: mushroom, mushroom*, meatball, meatball, meatball
- 4. meatball order: meatball, meatball, zucchini, zucchini*, mushroom

### Level 39: Very Hard (Hard), par 26
On screen:
- [H]: (empty)
- bacon order: bacon, pepper, pepper*, pepper, pepper
- pepper order: pepper*, bacon, bacon, tomato, bacon
- tomato order: tomato, bacon, potato, potato*, potato
- potato order lock:mushroom: potato*, tomato*, potato, tomato, tomato
- [H]: (empty)
Queue (arrives in this order):
- 1. mushroom order: mushroom, mushroom*, sausage*, sausage, potato
- 2. sausage order: sausage, halloumi*, mushroom*, mushroom, mushroom
- 3. halloumi order: halloumi*, halloumi, sausage, potato*, potato
- 4. potato order: potato*, potato, sausage*, halloumi, halloumi

### Level 40: Easy, par 21
On screen:
- [H]: (empty)
- salmon order: salmon, halloumi, onion*, onion, onion
- onion order: onion, halloumi*, salmon, salmon, salmon
- halloumi order: halloumi, tomato, tomato, onion, salmon
- [H]: (empty)
Queue (arrives in this order):
- 1. tomato order: tomato, tomato, bacon, halloumi, bacon
- 2. bacon order: bacon, bacon, tomato, halloumi, onion
- 3. onion order: onion, onion, halloumi, halloumi, bacon
- 4. halloumi order: halloumi, halloumi, halloumi, onion, onion

### Level 41: Normal, par 16
On screen:
- [H]: (empty)
- pepper order: pepper*, beef, corn, zucchini, beef
- beef order: beef, pepper*, pepper, pepper, pepper
- zucchini order countdown:2: zucchini*, zucchini, beef, mushroom, mushroom
- mushroom order lock:pepper: mushroom, corn, zucchini, corn*, zucchini
- [H]: (empty)
Queue (arrives in this order):
- 1. corn order: corn, corn, mushroom*, beef, mushroom

### Level 42: Normal, par 29
On screen:
- [H]: (empty)
- mushroom order ice:1: mushroom, mushroom, broccoli, halloumi*, broccoli
- halloumi order: halloumi, halloumi, squid*, mushroom*, squid
- squid order: squid, halloumi, mushroom, halloumi, halloumi
- tomato order: tomato, mushroom, squid, tomato, squid
- [H]: (empty)
Queue (arrives in this order):
- 1. sausage order: sausage, sausage, tomato*, tomato, broccoli
- 2. broccoli order: broccoli, tomato, sausage*, sausage, sausage
- 3. salmon order: salmon, salmon, halloumi*, halloumi, broccoli
- 4. halloumi order: halloumi, halloumi, salmon*, salmon, salmon

### Level 43: Normal, par 23
On screen:
- [H]: (empty)
- chicken order: chicken*, beef*, squid, beef, beef
- beef order: beef, chicken, chicken*, zucchini, zucchini
- zucchini order: zucchini, squid, chicken, beef, chicken
- squid order countdown:2: squid, zucchini, shrimp*, zucchini, shrimp
- [H]: (empty)
Queue (arrives in this order):
- 1. shrimp order: shrimp*, shrimp, mushroom, squid, squid
- 2. mushroom order: mushroom*, tomato, tomato, tomato, shrimp
- 3. tomato order: tomato, tomato, mushroom, mushroom*, mushroom

### Level 44: Normal, par 23
On screen:
- [H]: (empty)
- broccoli order ice:1: broccoli, onion*, bacon, squid, bacon
- bacon order: bacon, bacon, halloumi, halloumi*, broccoli
- halloumi order: halloumi, broccoli*, bacon*, chicken, broccoli
- chicken order: chicken, chicken, broccoli, halloumi, halloumi
- [H]: (empty)
Queue (arrives in this order):
- 1. salmon order: salmon, salmon*, squid, chicken, chicken
- 2. squid order: squid, squid*, salmon, salmon, salmon
- 3. beef order: beef, beef*, onion, squid, onion
- 4. onion order: onion*, onion, beef, beef, beef

### Level 45: Hard (Hard), par 24
On screen:
- [H]: (empty)
- tomato order: tomato, beef, beef, beef, beef
- beef order: beef, halloumi, tomato, tomato*, tomato
- halloumi order countdown:2: halloumi*, halloumi, squid, squid*, squid
- squid order lock:tomato: squid, corn*, halloumi, corn, halloumi
- [H]: (empty)
Queue (arrives in this order):
- 1. corn order: corn*, meatball, tomato*, meatball, squid
- 2. meatball order: meatball*, beef*, beef, beef, corn
- 3. beef order: beef*, corn, meatball, beef*, meatball

### Level 46: Normal, par 14
On screen:
- [H]: (empty)
- chicken order ice:1: chicken, chicken*, pineapple, pineapple, pineapple
- halloumi order: halloumi*, chicken, chicken, chicken, meatball
- meatball order: meatball*, meatball, halloumi, halloumi, halloumi
- pineapple order: pineapple, bacon, meatball, halloumi*, meatball
- [H]: (empty)
Queue (arrives in this order):
- 1. bacon order: bacon, bacon, pepper, pepper*, pineapple
- 2. pepper order: pepper*, pepper, bacon, bacon, pepper

### Level 47: Normal, par 29
On screen:
- [H]: (empty)
- meatball order: meatball, meatball, mushroom, chicken, halloumi
- tomato order: tomato*, halloumi, meatball, meatball, meatball
- halloumi order: halloumi, tomato*, tomato, mushroom, tomato
- mushroom order: mushroom, mushroom*, halloumi, onion*, halloumi
- [H]: (empty)
Queue (arrives in this order):
- 1. onion order: onion, onion, chicken, chicken*, mushroom
- 2. chicken order: chicken, halloumi, onion*, onion, tomato
- 3. sausage order: sausage, sausage, chicken, halloumi*, halloumi
- 4. halloumi order: halloumi, halloumi, sausage*, sausage, sausage

### Level 48: Normal, par 23
On screen:
- [H]: (empty)
- meatball order ice:1: meatball, sausage, tomato, tomato, onion
- sausage order: sausage, sausage, zucchini, zucchini*, zucchini
- zucchini order: zucchini, zucchini*, sausage*, sausage, meatball
- tomato order: tomato, tomato, meatball*, meatball, onion
- [H]: (empty)
Queue (arrives in this order):
- 1. onion order: onion*, onion, pineapple, tomato, pineapple
- 2. pineapple order: pineapple, onion*, shrimp, shrimp, shrimp
- 3. shrimp order: shrimp*, shrimp, pineapple, meatball, pineapple

### Level 49: Very Hard (Hard), par 27
On screen:
- [H]: (empty)
- squid order: squid, squid*, broccoli*, meatball, meatball
- meatball order: meatball*, squid, corn, squid, squid
- corn order: corn, corn, meatball*, meatball, potato
- potato order lock:squid: potato, potato, corn, broccoli, corn
- [H]: (empty)
Queue (arrives in this order):
- 1. broccoli order: broccoli, potato*, shrimp*, potato, shrimp
- 2. shrimp order: shrimp, shrimp*, bacon*, broccoli, broccoli
- 3. bacon order: bacon, meatball*, shrimp*, meatball, meatball
- 4. meatball order: meatball, bacon*, meatball*, bacon, bacon

### Level 50: Normal, par 27
On screen:
- [H]: (empty)
- onion order: onion*, bacon, bacon, onion, bacon
- bacon order: bacon, onion, tomato, onion, onion
- tomato order: tomato, tomato*, bacon*, corn, corn
- corn order lock:onion: corn, tomato, mushroom*, mushroom, tomato
- [H]: (empty)
Queue (arrives in this order):
- 1. mushroom order: mushroom, shrimp*, corn, corn, shrimp
- 2. shrimp order: shrimp, shrimp*, halloumi, mushroom, mushroom
- 3. halloumi order: halloumi, broccoli, broccoli*, shrimp, broccoli
- 4. broccoli order: broccoli, broccoli, halloumi, halloumi*, halloumi

