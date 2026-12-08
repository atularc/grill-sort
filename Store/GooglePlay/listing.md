# Sizzle Streak Sort: Google Play listing data

## 1. Create app (Play Console > Create app)
| Field | Value |
|---|---|
| App name | Sizzle Streak Sort |
| Default language | English (United States) – en-US |
| App or game | Game |
| Free or paid | Free (cannot be changed to paid later) |
| Declarations | Tick Developer Program Policies + US export laws |
| Package name (asked on this form, press Check availability; permanent) | com.codeclays.sizzle.streak.sort |

## 2. Main store listing
**App name (max 30):** `Sizzle Streak Sort`
(Optional keyword version, exactly 30 chars: `Sizzle Streak Sort: BBQ Puzzle`)

**Short description (max 80, this one is 78):**
Sort sizzling BBQ skewers, serve hungry customers and relax with cozy puzzles!

**Full description (max 4000):**
```
Fire up the grill and get sorting! 🔥

Sizzle Streak Sort is a cozy BBQ puzzle game. Hungry customers line up at your food stall, each one waiting for a skewer of their favorite food. Drag sausages, corn, peppers, shrimp and more between the trays until every skewer holds one kind of food, then watch it sizzle on the grill and serve it with a smile!

HOW TO PLAY
• Drag a piece of food to move it, along with everything below it
• Drop it on an empty tray or on the same food
• Fill a tray with one customer's order to grill it and serve it
• Serve every order to clear the level

FEATURES
• Easy to learn, satisfying to master: just drag and drop
• Mouth-watering cartoon BBQ food, with flames, sizzles and sauce on every served skewer
• Friendly customers who cheer when their order arrives
• New surprises as you play: mystery foods to unwrap, locked trays, countdown trays and frozen trays to melt
• Handy boosters when you get stuck: Undo, Hint, Shuffle and an Extra Tray
• Relaxing music and juicy sound effects
• No timer and no rush: think every move through at your own pace

Grab your apron, light the coals and become the top chef of the BBQ stall. Start sorting today!
```

## 3. Store settings
| Field | Value |
|---|---|
| App category | Game > Puzzle |
| Tags (up to 5, from Console's list) | Puzzle, Casual, Brain games / Logic, Cooking, Single player (use the closest names the list offers) |
| Email address | **[needs your support email]** (also missing in the privacy policy) |
| Website | optional, leave empty |
| Phone | optional, leave empty |

## 4. App content (Policy > App content)
| Section | Answer |
|---|---|
| Privacy policy | `https://sizzle-streak-sort-privacy.netlify.app/` once the folder `PrivacyPolicies/sizzle-streak-sort` is deployed (add the contact email first) |
| Ads | Yes, the app contains ads |
| App access | All functionality is available without special access |
| Content rating (IARC) | Category: Game. Violence / sexuality / language / drugs / gambling: all No. User interaction / sharing location / digital purchases: users don't interact; digital purchases Yes (IAP). Expected result: Everyone / PEGI 3 |
| Target audience | 18 and over (not 13-17, never under 13: keeps it out of the Families policy; the game targets adults, iKame's checklist says women 35+) |
| Appeals to children? | No |
| News app | No |
| COVID-19 tracing | No |
| Data safety | See section 5 |
| Government app | No |
| Financial features | None |
| Health | No |

## 5. Data safety (from the SDKs in the privacy policy: Firebase, AppLovin MAX, AdMob, Adjust)
- Collects or shares data: **Yes**. Encrypted in transit: **Yes**. Users can request deletion: **No** (no account; say Yes only if the policy gets a deletion contact).
- **Device or other IDs** (advertising ID, app set ID): collected + shared; purposes: Advertising or marketing, Analytics, Fraud prevention.
- **App activity > App interactions**: collected; Analytics.
- **App info and performance > Crash logs, Diagnostics**: collected; Analytics / App functionality.
- **Location > Approximate location** (from IP by ad networks): collected + shared; Advertising.
- **Financial info > Purchase history**: collected only if IAP is live; App functionality, Analytics.
- Collection is not optional (required by the SDKs); data is not used for account management.
- Recheck once the final iKame SDK build is in.

## 6. Graphics (in this folder, made by `Tools/ArtPipeline/make_store_assets.py`)
- App icon 512x512: `icon_512.png`
- Feature graphic 1024x500: `feature_graphic_1024x500.png`
- Phone screenshots 1080x1920 (2-8 allowed, iKame asked for 6): `screenshots/01.png` .. `06.png`
