"""Food style test v6 (2026-12-05, user: "variety is really less, some foods look flat (the yellow ones) ... look at the
foods in Grill Sort / Foodie Fever / Skewer Jam ... improve, don't replace blindly; keep the Korean BBQ feel").
10 Figma singles (ArtSource/V2/food_v6/<name>.png, white background, prompts in Docs/ArtPrompts.md) are cut to 512
squares (ArtSource/V2/food_v6/cut/), then two mockups are drawn: Docs/Mockups/V2-Food-v6.png = today's 18 foods vs the
new pieces, and the same level board with today's food and with the new food. Design only, nothing in the game changes.
Run: python -I Tools/ArtPipeline/make_food_v6_mockup.py"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
# SET=food_v7 (2026-12-05, user: v6 "too glossy, too many lines, too overwhelming"): simple matte Foodie Fever-style redo
SET = os.environ.get("SET", "food_v6")
SRC = os.path.join(ROOT, "ArtSource", "V2", SET)
CUT = os.path.join(SRC, "cut")
ART = os.path.join(ROOT, "Assets", "GrillSort", "Art")
FB = os.path.join(ROOT, "Assets", "GrillSort", "Fonts", "Fredoka-Bold.ttf")
FS = os.path.join(ROOT, "Assets", "GrillSort", "Fonts", "Fredoka-SemiBold.ttf")
NEW = sorted(f[:-4] for f in os.listdir(SRC) if f.endswith(".png"))
OLD = "bacon beef broccoli chicken corn halloumi meatball mushroom onion pepper pineapple potato salmon sausage shrimp squid tomato zucchini".split()
KOREAN = {"chicken": "dakkochi", "bacon": "samgyeopsal", "sausage": "sotteok", "beef": "galbi", "mushroom": "king_oyster",
          "pepper": "green_chili", "halloumi": "eomuk", "tomato": "tteok"}

def alpha_white(a, thresh=236):
    """Background = near-white region connected to the border (same recipe as process_assets.py)."""
    near = (a.min(axis=2) >= thresh).astype(np.uint8) * 255
    m = Image.fromarray(near, "L").copy(); Wd, Ht = m.size     # copy: floodfill does nothing on an array-backed image
    for i in (0,):
        for s in [(x, i) for x in range(i, Wd - i, 8)] + [(x, Ht - 1 - i) for x in range(i, Wd - i, 8)] + [(i, y) for y in range(i, Ht - i, 8)] + [(Wd - 1 - i, y) for y in range(i, Ht - i, 8)]:
            if m.getpixel(s) == 255: ImageDraw.floodfill(m, s, 128)
    alpha = np.where(np.asarray(m) == 128, 0, 255).astype(np.uint8)
    A = np.asarray(Image.fromarray(alpha, "L").filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(1.2))).astype(np.float32) / 255
    k = A[..., None]
    with np.errstate(divide="ignore", invalid="ignore"):
        un = (a - (1 - k) * 255.0) / np.maximum(k, 1e-3)
    rgb = np.where(k > .02, np.clip(un, 0, 255), 0)
    return Image.fromarray(np.dstack([rgb, A * 255]).astype(np.uint8), "RGBA")

def square(im, size=512, pad=.035):
    im = im.crop(im.getbbox()); inner = round(size * (1 - 2 * pad)); s = inner / max(im.size)
    im = im.resize((max(1, round(im.width * s)), max(1, round(im.height * s))), Image.LANCZOS)
    out = Image.new("RGBA", (size, size), (0, 0, 0, 0)); out.alpha_composite(im, ((size - im.width) // 2, (size - im.height) // 2))
    return out

def old_food(n):
    if n in KOREAN: return os.path.join(ART, "V2", "Food", KOREAN[n] + ".png")
    for f in ("FoodFinal_v5/Grilled/", "FoodFinal_v4/Grilled/", "FoodFinal_v3/Grilled/"):
        if os.path.exists(os.path.join(ART, f + n + ".png")): return os.path.join(ART, f + n + ".png")

def shadow(food, size):
    a = food.getchannel("A").filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(size * .05))
    sh = Image.new("RGBA", food.size, (12, 5, 0, 0)); sh.putalpha(a.point(lambda v: int(v * .8))); return sh

def board(foods, title):
    """One-row level board, 6 trays of 5, food at the game's size (~11% of the width), on the seaside option's floor."""
    W, H = 1080, 1500
    bg = Image.open(os.path.join(ART, "V2", "Backgrounds", "Options", "seaside", "background.png")).convert("RGBA")
    s = W / 1024; bg = bg.resize((W, round(1536 * s)), Image.LANCZOS).crop((0, 0, W, H))
    tray = Image.open(os.path.join(ART, "V2", "Board", "tray_wood.png")).convert("RGBA")
    helper = Image.open(os.path.join(ART, "V2", "Board", "tray_wood_helper.png")).convert("RGBA")
    skew = Image.open(os.path.join(ART, "V2", "Board", "skewer_v2.png")).convert("RGBA")
    gs = .8; tw, th = round(180 * gs), round(770 * gs); step = 174; y0 = 680
    rng = np.random.default_rng(7)
    stacks = [[], [foods[i % len(foods)] for i in rng.permutation(15)[:5]], [foods[i % len(foods)] for i in rng.permutation(15)[:5]],
              [foods[i % len(foods)] for i in rng.permutation(15)[:5]], [foods[i % len(foods)] for i in rng.permutation(15)[:5]], []]
    for i, st in enumerate(stacks):
        cx = round(W / 2 + (i - 2.5) * step)
        t = (helper if i in (0, 5) else tray).resize((tw, th), Image.LANCZOS)
        bg.alpha_composite(t, (cx - tw // 2, y0))
        sk = skew.resize((round(skew.width * th / skew.height * .97), round(th * .97)), Image.LANCZOS)
        bg.alpha_composite(sk, (cx - sk.width // 2, y0 + 8))
        for j, f in enumerate(st):
            fw = round(150 * gs); im = f.resize((fw, fw), Image.LANCZOS)
            cy = y0 + th // 2 + round((2 - j) * -139.5 * gs)
            bg.alpha_composite(shadow(im, fw), (cx - fw // 2 + 5, cy - fw // 2 + 11)); bg.alpha_composite(im, (cx - fw // 2, cy - fw // 2))
    d = ImageDraw.Draw(bg)
    d.rounded_rectangle([40, 560, 1040, 640], radius=40, fill=(255, 255, 255, 235))
    d.text((540, 600), title, font=ImageFont.truetype(FB, 46), fill=(35, 60, 100), anchor="mm")
    return bg

def main():
    os.makedirs(CUT, exist_ok=True)
    new = {}
    for n in NEW:
        out = os.path.join(CUT, n + ".png")
        if not os.path.exists(out):
            square(alpha_white(np.asarray(Image.open(os.path.join(SRC, n + ".png")).convert("RGB")).astype(np.float32))).save(out, optimize=True)
        new[n] = Image.open(out).convert("RGBA")
    old = {n: Image.open(old_food(n)).convert("RGBA").resize((512, 512), Image.LANCZOS) for n in OLD}
    # sheet: lineups + the two boards
    F, f2 = ImageFont.truetype(FB, 40), ImageFont.truetype(FS, 24)
    cell = 150; Wd = 2 * 1080 + 3 * 40
    sheet = Image.new("RGB", (Wd, 2 * (cell + 60) + 260 + 1500 + 120), (245, 236, 222)); d = ImageDraw.Draw(sheet)
    d.text((40, 24), "Today's 18 foods", font=F, fill=(70, 50, 40))
    for i, n in enumerate(OLD):
        x = 30 + i * 122; im = old[n].resize((110, 110), Image.LANCZOS); sheet.paste(im, (x, 80), im)
        d.text((x + 55, 80 + 128), KOREAN.get(n, n), font=ImageFont.truetype(FS, 17), fill=(110, 90, 80), anchor="mm")
    y = 80 + cell + 60
    d.text((40, y), "New style test (10 Figma images): " + ("simple, matte, Foodie Fever-like" if SET != "food_v6" else "rounder, juicier, more shape variety"), font=F, fill=(70, 50, 40))
    for i, n in enumerate(NEW):
        x = 40 + i * (cell + 50); im = new[n].resize((cell + 20, cell + 20), Image.LANCZOS); sheet.paste(im, (x, y + 56), im)
        d.text((x + (cell + 20) // 2, y + 56 + cell + 34), n, font=f2, fill=(110, 90, 80), anchor="mm")
    y += cell + 140
    a = board([old[n] for n in ("corn", "pineapple", "potato", "halloumi", "squid", "chicken", "bacon", "beef")], "Today's food")
    b = board([new[n] for n in NEW[:8]], "New food style")
    sheet.paste(a.convert("RGB"), (40, y + 20)); sheet.paste(b.convert("RGB"), (40 + 1080 + 40, y + 20))
    sheet.save(os.path.join(ROOT, "Docs", "Mockups", "V2-Food-" + SET.split("_")[1] + ".png"), optimize=True)
    print(sheet.size)

if __name__ == "__main__":
    main()
