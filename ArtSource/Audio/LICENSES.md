# Audio sources and licences

Everything here is **CC0 (public domain)**: free for commercial use, no attribution required. Crediting is optional but kind.

| Use in game | Source file | Author / pack | Licence | Link |
|---|---|---|---|---|
| Effects (pick, click, invalid, star, whoosh, pop, drops, coins) | `Kenney/*.ogg` | Kenney: Interface Sounds, Impact Sounds, RPG Audio | CC0 1.0 | https://kenney.nl/assets/interface-sounds , /impact-sounds , /rpg-audio |
| Win / serve / no-moves jingles (steel drums) | `Kenney/jingles_STEEL*.ogg` | Kenney: Music Jingles | CC0 1.0 | https://kenney.nl/assets/music-jingles |
| Popup bloop, win marimba jingle | synthesized | `Tools/ArtPipeline/make_audio.py` (our own) | ours | - |
| **Background music (in use)** | `Music/mustard_bossa.ogg` "Which Brand of Mustard Shall I Buy?" (see the Music option row) | | | |
| Background music (earlier) | `Music/buy_something_bossa.mp3` | "Buy Something!" (Shop Theme), OpenGameArt | CC0 | https://opengameart.org/content/shop-theme |
| Background music (alternate) | `Music/apple_cider_alt.ogg` | "Apple Cider" by Zane Little Music, OpenGameArt | CC0 | https://opengameart.org/content/apple-cider |
| Music option | `Music/mustard_bossa.ogg` | "Which Brand of Mustard Shall I Buy?", OpenGameArt | CC0 | https://opengameart.org/content/which-brand-of-mustard-shall-i-buy |
| Music option | `Music/two_left_socks_bossa.ogg` | "Two Left Socks", OpenGameArt | CC0 | https://opengameart.org/content/two-left-socks |
| Music option | `Music/chill_lofi.ogg` | "Chill Lofi Inspired", OpenGameArt | CC0 | https://opengameart.org/content/chill-lofi-inspired |
| Music option | `Music/funked_up.mp3` | "Funked Up", OpenGameArt | CC0 | https://opengameart.org/content/funked-up |
| Sizzle one-shot + sizzle ambience | synthesized | `Tools/ArtPipeline/make_audio.py` (our own) | ours | - |

Checked on 2026-11-21 on each page (Kenney `License.txt` in every pack: "Creative Commons Zero, CC0 ... free to use in personal, educational and commercial projects").

## From the client's own games (NOT CC0)

Button click (`SFX/click.ogg`, since 2026-12-05): cut from the user's own game, `iKameRef/click_video_full.wav` (audio of their screen recording `WhatsApp Video 2026-12-05 at 11.07.26.mp4`, 10 identical taps, no music under them).

| Use in game | File | Source | Notes |
|---|---|---|---|
| Win jingle (`SFX/win.ogg`) | `iKameRef/win_raw.wav` | Skewer Jam (iKame), level complete, from the client's screen recording | music-free moment |
| Order served (`SFX/serve_soft.ogg`, in use since 2026-12-05; old `SFX/serve.ogg` kept) | `iKameRef/serve_raw.wav` | Screwdom 3D (iKame), "Well Done" reward chime (first 0.75 s) | faint music removed; soft version pitched an octave down, top rolled off, ~12 dB quieter (`soften_serve.py`) |

These belong to iKame and are used in iKame's own game with the client's references. Replace them with iKame's original sound files before release (they are re-recordings from phone captures). Built by `Tools/ArtPipeline/extract_ref_sfx.py`. The earlier synthesized versions are `SFX/serve_synth.ogg` and `SFX/win_synth.ogg`.

## Serve sound options (2026-12-05; the old serve chime was removed, user: "frustrating")
Six soft candidates in `Assets/GrillSort/Audio/SFX/ServeOptions/` (mono, low-passed at 6.5 kHz, matched loudness), sources in
`OpenGameArt/`. All **CC0** (checked on each page). E is cut from our own `win_soft.ogg`.

| Option | Source | Page |
|---|---|---|
| A bell low / B bell mid | `bell-dingschimes/bell_ding3.wav`, `bell_ding4.wav` | https://opengameart.org/content/bell-dingschimes |
| C kalimba | `kalimba-two-notes/kalimba.wav` | https://opengameart.org/content/kalimba-two-notes |
| D soft swell | `achievement/achievement.wav` | https://opengameart.org/content/achievement |
| E marimba | first 0.75 s of `SFX/win_soft.ogg` (ours) | - |
| F pling | `plingy-coin/coin.wav` | https://opengameart.org/content/plingy-coin |

## Music in use from 2026-12-05 (user's pick)
`Music/alexguz-soul-kitchens-food-299232.mp3`: "Soul Kitchens" by alexguz, from Pixabay (the user downloaded it; Pixabay Content
License: free for commercial use, no attribution required, can't be resold as a standalone track). Built into
`Assets/GrillSort/Audio/Music/bgm_soul_kitchens.ogg`: cut at 173.22 s (48 x 3.609 s, on a bar line just before the
ending fade), the first 0.6 s cross-faded with what follows the cut so it loops without a seam, gain -8.7 dB to the
old track's loudness (-19.7 LUFS). The old track `bgm_main.ogg` stays on disk, unused.

## Music in use from 2026-12-14 (user's pick)
`Music/the_mountain-food-645574.mp3`: "Food" by the_mountain, from Pixabay (the user downloaded it; Pixabay Content
License: free for commercial use, no attribution required, can't be resold as a standalone track). Built into
`Assets/GrillSort/Audio/Music/bgm_mountain_food.ogg`: cut at 68.571 s (where the track repeats its opening, correlation
0.95, before the ending fade at ~82 s), the first 50 ms cross-faded with what follows the cut so it loops without a seam,
gain -6.9 dB to the same loudness (-19.4 LUFS). `bgm_soul_kitchens.ogg` and `bgm_main.ogg` stay on disk, unused.
