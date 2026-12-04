"""Level background options (2026-12-04, user: "more options close to Skewer Jam and Foodie ... colors that make the
human feel calm, relax and good"; every option is kept so the client's pick can be applied). Each is one Figma image
(ArtSource/V2/sheets/bg_opt_<name>.png, 1024x1536, prompts in Docs/ArtPrompts.md) cut like make_bg_park.py:
background.png + layer_front.png (transparent above the counter top, so customers stand behind the counter).
COUNTERS = counter top / bottom of the counter front, px of the 1024x1536 source (measured by eye on a strip).
Also writes Assets/GrillSort/Data/BackgroundOptions.json (keeps its "active" value): GrillSortSetup reads it, so applying
the client's pick = set "active" to its name and run Grill Sort > Run Full Setup.
Out: Assets/GrillSort/Art/V2/Backgrounds/Options/<name>/
Run: python -I Tools/ArtPipeline/make_bg_options.py"""
import os, json
from PIL import Image
COUNTERS = {   # name: (counter top, counter bottom, reference game / mood)
    "sakura": (384, 540, "Skewer Jam pink world"), "grillhouse": (394, 549, "Skewer Jam brown BBQ house"),
    "diner": (337, 491, "Food Sort Puzzle diner"), "sunset": (454, 597, "Foodie Fever sunset promenade"),
    "beach": (379, 547, "Grill Match / Food Sort beach"), "restaurant": (351, 492, "Grill Sort (10M+) restaurant"),
    "nightmarket": (443, 605, "Korean night market"), "garden": (435, 595, "calm: sage garden cafe"),
    "seaside": (430, 590, "calm: pale-blue seaside"), "lavender": (395, 556, "calm: lavender patio"),
}
OUT = "Assets/GrillSort/Art/V2/Backgrounds/Options"
REG = "Assets/GrillSort/Data/BackgroundOptions.json"
def main():
    reg = {"active": "park", "note": "set active to an option name, then Grill Sort > Run Full Setup", "options": {}}
    if os.path.exists(REG): reg["active"] = json.load(open(REG, encoding="utf-8")).get("active", "park")
    reg["options"]["park"] = {"dir": "Backgrounds/Park", "counterTop": 400, "counterBottom": 532, "ref": "current (city park)"}
    for n, (top, bottom, ref) in COUNTERS.items():
        src = Image.open(f"ArtSource/V2/sheets/bg_opt_{n}.png").convert("RGBA")
        d = os.path.join(OUT, n); os.makedirs(d, exist_ok=True)
        src.convert("RGB").save(os.path.join(d, "background.png"), optimize=True)
        m = Image.new("L", src.size, 0); m.paste(255, (0, top, src.width, src.height))
        f = src.copy(); f.putalpha(m); f.save(os.path.join(d, "layer_front.png"), optimize=True)
        reg["options"][n] = {"dir": f"Backgrounds/Options/{n}", "counterTop": top, "counterBottom": bottom, "ref": ref}
        print(n)
    json.dump(reg, open(REG, "w", encoding="utf-8"), indent=2)
if __name__ == "__main__":
    main()
