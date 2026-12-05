# Audio sources and licences

Everything here is **CC0 (public domain)**: free for commercial use, no attribution required. Crediting is optional but kind.

| Use in game | Source file | Author / pack | Licence | Link |
|---|---|---|---|---|
| Effects (pick, click, invalid, star, whoosh, pop, drops, coins) | `Kenney/*.ogg` | Kenney: Interface Sounds, Impact Sounds, RPG Audio | CC0 1.0 | https://kenney.nl/assets/interface-sounds , /impact-sounds , /rpg-audio |
| Win / serve / no-moves jingles (steel drums) | `Kenney/jingles_STEEL*.ogg` | Kenney: Music Jingles | CC0 1.0 | https://kenney.nl/assets/music-jingles |
| **Background music (in use since 2026-12-05)** | `Music/candidates_calm/cozy_puzzle_in-game_3_bpm108.ogg` | "Cozy Puzzle In-Game 3" by MintoDog, OpenGameArt | CC0 | https://opengameart.org/content/cozy-puzzle-in-game-3 |
| Music candidate (calm) | `Music/candidates_calm/cozy_puzzle_in-game_1_bpm118.ogg` | "Cozy Puzzle In-Game 1" by MintoDog | CC0 | https://opengameart.org/content/cozy-puzzle-in-game-1 |
| Music candidate (calm) | `Music/candidates_calm/feel_good_island.ogg` | "Feel good island" by HaelDB (dual OGA-BY / CC0; we use CC0) | CC0 | https://opengameart.org/content/feel-good-island |
| Music candidate (calm) | `Music/candidates_calm/bossa_town.flac` | "Bossa Town" by KarateStudios | CC0 | https://opengameart.org/content/bossa-town |
| Popup bloop, win marimba jingle | synthesized | `Tools/ArtPipeline/make_audio.py` (our own) | ours | - |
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
| Order served (`SFX/serve.ogg`) | `iKameRef/serve_raw.wav` | Screwdom 3D (iKame), "Well Done" reward chime (first 0.75 s) | faint music removed |

These belong to iKame and are used in iKame's own game with the client's references. Replace them with iKame's original sound files before release (they are re-recordings from phone captures). Built by `Tools/ArtPipeline/extract_ref_sfx.py`. The earlier synthesized versions are `SFX/serve_synth.ogg` and `SFX/win_synth.ogg`.
