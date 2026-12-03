# Trello update, 2026-12-01 (Slack + iKame Workspace read)

Source: Slack #ikame-codeclays-newidea, iKame's Workspace sheet (Timeline, Quality Checklist, SDK + Task, PC Build,
Level Curve) and the shared Drive. Every card below is something iKame asked for (no optional extras), except the
last list. SDK keys and iKame's tester email live in the Workspace sheet only, never on Trello or in this repo.

Push: `python -I Tools/trello_push.py --plan Docs/TrelloUpdate-2026-12-01.md --board <boardId>`
(lists are reused by name; cards that already exist in a list are skipped).

## Changes to the cards already on the board (from Docs/LevelDesignPlan.md section 4)
Checked against git history (last commit 27/11) and the new iKame data.

Move to **Done** (shipped, in git):
- "Finished skewer detaches from the grill and flies up" (40d80b18, Lift and Turn)
- "Order bubbles: stop the order skewers overlapping" (40d80b18)
- "5-level tier demo build" (6d89c2b4 ... e89b83df; Aaron signed off 27/11)
- "Send Aaron an update on Slack" (27/11 message + APK)
- "Mystery piece (foil-wrapped "?")" (b2cae7d5, e89b83df: fully hidden, reveal animation)
- "Locked tray" (b2cae7d5, 87b8b95a; used in demo levels 3-5)

Move to **Doing**:
- "Design levels 1-50 from recipes" (comment: now laid out on iKame's Level Curve, see new card)

Update the text / checklist:
- "Remote Config: Home screen and Daily Rewards off for the first test": SDK is now **iKame SDK v4.0.0** with
  iKame's Firebase (google-services.json in Drive > Tracking Files), not our own Firebase. Today only a
  `homeScreen` bool exists; the remote value still has to be wired. Link to the new SDK card.
- "UI buttons: tone down the gloss once more": still open (no UI_Soft_v2 in the repo). Keep in To Do.
- "Korean BBQ skewer art set": Aaron called it a market signal, not a must; mark **Optional** and move to
  "Suggested by iKame (optional)".
- "Sawtooth pacing + Hard / Super Hard badges": replace "Hard at x5, Super Hard at x0, breather after each" with
  iKame's curve: Hard 10, 19, 25, 35, 45; Very Hard 15, 29, 39, 49; Easy + new mechanic 5, 11, 20, 30, 40;
  win-rate bands Easy 90-100 / Normal 75-90 / Hard 35-50 / Super Hard 15-30%.
- "Level plan table": add columns for iKame's tier and "attempts per user" target per level.
- "Hand-made teaching levels": teaching levels move to 5, 11, 20, 30, 40 (one per new mechanic, "everyone can pass").
- "Frozen piece": was L32; now one of the 4 mechanic slots (5 / 11 / 20 / 30 / 40), pick which.
- "Order size 5 from L6 + full arrivals": keep, check it fits the Easy level 5 mechanic slot.
- "Difficulty score in the baker": target = iKame's win-rate band per tier (bot win rate as the proxy).
- "Analytics events for tuning": do it through iKame's plan tracking (guideline + tracking file), not our own events.
- "Win streak", "Chef score bar": not asked by iKame; move to optional. Their checklist asks for **combos**
  instead (new Quality card).
- "Playtest pass on a real phone": add iKame checklist checks: app opens < 5 s, no FPS drops, no heat after 15 min.
- Decisions card "Firebase Remote Config + Firebase Analytics": change to "iKame SDK v4.0.0 (their Firebase,
  Adjust, AdMob/MAX)".
- Decisions card "Locked tray (L22) and Frozen piece (L32) are in": change the levels to iKame's mechanic slots.

## 4. Task list

### List: Milestones (iKame timeline)
### Milestone · Art sign-off (25/11) — DONE on time
- Aaron signed off the art phase on 25/11
### Milestone · 5-level core build sign-off (due 07/12) — DONE 27/11
- Aaron: "The difficulty across the 5 levels feels good now"
- 6 notes fixed in the 27/11 APK; phase signed off 27/11, 10 days early
### Milestone · Store upload + SDK start + PC build + creative assets (08/12, assets by 10/12)
- Core build on our Play Console (internal test, then Production)
- SDK integrated, PC build and creative assets sent
### Milestone · 50-level build handover (14/12)
- All 4 tiers, 4 blocker/mechanic types, iKame's Level Curve
### Milestone · Campaign start (17/12)
- iKame sets up monetization 15/12, minor polish 16/12

### List: iKame asks · To Do
### Build · Rename to "Sizzle Streak Sort" + package com.codeclays.sizzle.streak.sort
- Product name, Android package id, iOS bundle id
- Update CLAUDE.md, loading screen and win texts that say "Grill Sort"
### Levels · Redesign the 50-level plan to iKame's Level Curve
- Easy 1-4; Easy + NEW MECHANIC on 5, 11, 20, 30, 40 ("everyone can pass")
- Hard on 10, 19, 25, 35, 45; Very Hard on 15, 29, 39, 49; Normal elsewhere
- Win-rate bands: Easy 90-100%, Normal 75-90%, Hard 35-50%, Super Hard 15-30%
- Attempts-per-user targets from the sheet (1 -> 4.49)
- Our old plan put Super Hard on 20/30/40: those are their easy mechanic levels, so move them
- Update Docs/LevelDesignPlan.md
### Levels · 4 blocker / mechanic types for the 50-level build
- Pick 4 (e.g. "?" mystery, locked tray, frozen piece, late 2nd helper) and the levels that teach each
- A dedicated teaching level for each new mechanic (checklist item)
### Levels · Design + verify the 50 levels
- Every level solver-proven; bot win rate inside iKame's band per tier
- 1 helper from the start, 2nd helper arrives late (~L22)
- After level 5 each level takes 2-5 minutes; 1-1.5 h of content in total
- Autoplay L1-50, zero console errors
### Build · Deliver the 50-level build to Aaron (handover 14/12)
- Promised "by tomorrow" on 30/11: send it or tell Aaron the real date
- Aaron reviews the levels first
### SDK · Integrate iKame SDK v4.0.0 (keys in Workspace > SDK + Task)
- Adjust token + paid ad impression; IAP token + subscribe
- AdMob app id; MAX rewarded / interstitial / banner; AppLovin SDK key
- google-services.json from Drive > Tracking Files; environment = Production
- Home screen + Daily Rewards OFF behind Remote Config (Aaron 25/11)
### SDK · Integrate plan tracking (guideline + tracking file in Drive)
### SDK · Remove old Firebase / monetization networks from the project
### SDK · Send iKame a screenshot of the ad IDs and MAX adapters to double-check
### Store · Upload to our Play Console: internal test first, then Production, then tell Aaron
- Internal test shared with iKame's tester email (Workspace)
- Production upload early (review takes longer later)
### Store · Closed testing: 12 testers x 14 days (starts the Production clock)
- Add iKame's tester email to the testers list
- Start THIS WEEK: 14 days from 1-2/12 ends ~15-16/12, right before the 17/12 campaign
### Store · Grant iKame access
- Google Play account admin for this game only (iKame's tester email)
- Service account access (required, guideline in the sheet)
- Send the email that has admin on our Play Console so iKame BI can link Firebase (required for IAP games)
### Store · app-ads.txt + store listing
- Set up app-ads.txt (guideline in the sheet)
- Update the store listing with the new name
### Build · PC build (.exe) for ad recording, due 10/12
- F12 cheat menu: music on/off, SFX on/off, hide ALL UI, disable ads
- Level select, unlock all, add coins (+1,000,000), add boosters
- Swap customers, food and key items live
- Alt+Enter fullscreen; mouse cursor can't leave the main monitor
- Background: hex colour (green screen #00FF00) or a local .png/.jpg (PC build only: an exception to the no-runtime-loading rule)
- Not for public release
### Creative · Store assets with the new name, due 10/12
- New logo + app icon for "Sizzle Streak Sort"
- 6 store screenshots, total < 55 MB
### Creative · Gameplay videos + a screenshot of every level, due 10/12
- A few raw gameplay videos
- Screenshot of every level -> Drive > Asset > Level Screenshots (empty now)
### Creative · Upload assets for creative & design to Drive
- Full UI source / UI pack, 2D assets, logo files -> Drive > Assets for Creative Production > Graphic/Video
### Creative · Upload playable-ad assets to Drive
- Prefabs, sprites/UI, animations, audio, particles, materials, scenes for 1-2 levels
- Strip all scripts, keep .meta files and the hierarchy; no full source code
- -> Drive > Assets for Creative Production > Playable
### QA · Run iKame's QA checklist before handover
- QA checklist link in Workspace > SDK + Task
### Admin · Tick our rows in Workspace > SDK + Task as each one is done
- 16 partner rows, "ALL STEPS ARE REQUIRED"; none ticked yet
- Provide team emails for Slack (first row)

### List: Quality checklist gaps (iKame grades the build)
### Quality · Combos: consecutive serves trigger a combo with its own VFX + sound
### Quality · "Includes 3D" + characters a bit more 3D
- Checklist row "Includes 3D"; Aaron's team also suggested Playrix-style characters
### Quality · Lives, coins and boosters saved and tracked correctly
- Lives system is optional in the timeline but on the checklist
### Quality · Progression shows level + booster / mechanic unlock progress
### Quality · App opens in < 5 s; no FPS drops or heat after 15 min (check on a real phone)
### Quality · At least 3 Hard / Super Hard levels in every 10 (checklist) vs 2 in their curve
- Decide: follow the curve (their own sheet) and note it

### List: Suggested by iKame (optional, if time)
### Optional · Win streak + chef score bar (our own idea, not asked by iKame)
### Optional · More character animations and expressions (Aaron 27/11)
### Optional · More varied customers, e.g. a delivery rider (ref Foodie Sizzle)
### Optional · More appetizing food (refs Foodie Sizzle, Skewer Jam)
### Optional · Korean BBQ skewers in the early levels (Aaron 25/11)
### Optional · Basic economy + lives, rewarded ad placements, main menu, shop (timeline OPTIONAL)
