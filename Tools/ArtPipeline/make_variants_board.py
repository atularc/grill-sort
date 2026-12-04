# Variants for the user to pick from (2026-12-04, "make some variants of this bg and the grills"):
#   trays:  ArtSource/V2/sheets/trays_variants_v1.png (Figma: steel | red enamel | slate cast iron | bamboo) cut to
#           360x1540 like tray_wood (Board/Variants/tray_<name>.png); coal beds muted the same way so food stays readable
#   floors: the Park background with the play area (below the counter front, row 532 of 1536) redrawn in code
#           (Backgrounds/Park/Variants/background_<name>.png): flat and calm, Skewer Jam / Foodie Fever style
# New files only.  python -I Tools/ArtPipeline/make_variants_board.py
import os, sys, math, random
sys.path.insert(0, os.path.dirname(__file__))
from PIL import Image, ImageDraw, ImageFilter
import cut_trays_bright as ct

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
V2 = os.path.join(ROOT, "Assets", "GrillSort", "Art", "V2")
SHEET = os.path.join(ROOT, "ArtSource", "V2", "sheets", "trays_variants_v1.png")
FLOOR_TOP = 532

def trays():
    out = os.path.join(V2, "Board", "Variants"); os.makedirs(out, exist_ok=True)
    sheet = ct.cutout(Image.open(SHEET))
    a = sheet.getchannel("A").point(lambda v: 255 if v > 40 else 0)
    cols = [x for x in range(sheet.width) if a.crop((x, 0, x + 1, sheet.height)).getbbox()]
    runs, s = [], cols[0]
    for p, q in zip(cols, cols[1:] + [None]):
        if q != p + 1: runs.append((s, p + 1)); s = q
    runs = [r for r in runs if r[1] - r[0] > 60]
    names = ["steel", "red", "slate", "bamboo"]
    assert len(runs) == 4, runs
    for (x0, x1), n in zip(runs, names):
        t = sheet.crop((x0, 0, x1, sheet.height)); t = t.crop(t.getbbox())
        ct.SAT_MIN, ct.HUE_MAX = 120, 30
        ct.vstretch(ct.mute(t, ct.bed_mask(t), .5, .7), 360, 1540).save(os.path.join(out, f"tray_{n}.png"), optimize=True)
        ct.vstretch(t, 360, 1540).save(os.path.join(out, f"tray_{n}_lit.png"), optimize=True)
        print("tray", n, t.size)

def lerp(a, b, k): return tuple(round(a[i] + (b[i] - a[i]) * k) for i in range(3))

def vgrad(w, h, top, bottom):
    im = Image.new("RGB", (w, h)); d = ImageDraw.Draw(im)
    for y in range(h): d.line([(0, y), (w, y)], fill=lerp(top, bottom, y / max(1, h - 1)))
    return im

def vignette(im, strength=.18):
    w, h = im.size
    m = Image.new("L", (w, h), 0); d = ImageDraw.Draw(m)
    d.ellipse((-w * .25, -h * .15, w * 1.25, h * 1.2), fill=255)
    m = m.filter(ImageFilter.GaussianBlur(w * .12))
    dark = Image.new("RGB", (w, h), (60, 30, 20))
    return Image.composite(im, Image.blend(im, dark, strength), m)

def floor_pink(w, h):          # Skewer Jam (play_15 frame): flat dusty pink-cream with a faint diamond pattern
    im = vgrad(w, h, (236, 210, 198), (224, 192, 180)); d = ImageDraw.Draw(im, "RGBA")
    s = 96
    for y in range(-s, h + s, s):
        for x in range(-s, w + s, s):
            o = (s // 2) if (y // s) % 2 else 0
            cx, cy = x + o, y
            d.polygon([(cx, cy - 18), (cx + 18, cy), (cx, cy + 18), (cx - 18, cy)], fill=(255, 255, 255, 26))
    return vignette(im, .12)

def floor_gingham(w, h):       # picnic cloth: red / white gingham, soft
    base = (250, 244, 236); red = (226, 84, 76)
    im = Image.new("RGB", (w, h), base); d = ImageDraw.Draw(im, "RGBA")
    s = 64
    for x in range(0, w, s * 2): d.rectangle((x, 0, x + s - 1, h), fill=red + (110,))
    for y in range(0, h, s * 2): d.rectangle((0, y, w, y + s - 1), fill=red + (110,))
    return vignette(im.filter(ImageFilter.GaussianBlur(.6)), .14)

def floor_tiles(w, h):         # warm cream tiles with thin grout
    im = vgrad(w, h, (246, 232, 206), (236, 216, 184)); d = ImageDraw.Draw(im, "RGBA")
    s = 128
    for x in range(0, w + 1, s): d.line([(x, 0), (x, h)], fill=(196, 160, 120, 150), width=4)
    for y in range(0, h + 1, s): d.line([(0, y), (w, y)], fill=(196, 160, 120, 150), width=4)
    for y in range(0, h, s):
        for x in range(0, w, s): d.rectangle((x + 8, y + 8, x + s - 30, y + 18), fill=(255, 255, 255, 50))
    return vignette(im, .12)

def floor_slate(w, h):         # dark blue-grey slate counter (food pops most)
    im = vgrad(w, h, (82, 92, 108), (62, 70, 84)); d = ImageDraw.Draw(im, "RGBA")
    rnd = random.Random(4)
    for _ in range(260):
        x, y, r = rnd.randrange(w), rnd.randrange(h), rnd.randrange(20, 90)
        d.ellipse((x - r, y - r * .6, x + r, y + r * .6), fill=(255, 255, 255, rnd.randrange(4, 10)))
    im = im.filter(ImageFilter.GaussianBlur(6))
    return vignette(im, .2)

def floor_mint(w, h):          # mint food-truck floor with soft stripes
    im = vgrad(w, h, (196, 234, 220), (172, 218, 204)); d = ImageDraw.Draw(im, "RGBA")
    for x in range(-h, w, 90): d.polygon([(x, 0), (x + 40, 0), (x + 40 + h * .35, h), (x + h * .35, h)], fill=(255, 255, 255, 30))
    return vignette(im, .12)

def floor_planks_light(w, h):  # pale birch planks (lighter, calmer than the current wood)
    im = vgrad(w, h, (240, 220, 186), (228, 202, 162)); d = ImageDraw.Draw(im, "RGBA")
    ph = 150; rnd = random.Random(7)
    for i, y in enumerate(range(0, h, ph)):
        d.line([(0, y), (w, y)], fill=(176, 132, 86, 160), width=5)
        x = rnd.randrange(150, 450) if i % 2 else rnd.randrange(500, 850)
        d.line([(x, y), (x, y + ph)], fill=(176, 132, 86, 120), width=4)
        for _ in range(5):
            yy = y + rnd.randrange(20, ph - 10)
            d.line([(rnd.randrange(w), yy), (rnd.randrange(w), yy + rnd.randrange(-3, 4))], fill=(190, 150, 104, 40), width=2)
    return vignette(im, .12)

def floor_peach(w, h):         # Satay Grill (full_3s frame): warm peach tiles (246,205,161) with pale grout + soft gloss
    im = vgrad(w, h, (250, 212, 172), (240, 196, 152)); d = ImageDraw.Draw(im, "RGBA")
    s = 112
    for y in range(0, h, s):
        for x in range(0, w, s):
            d.rounded_rectangle((x + 4, y + 4, x + s - 4, y + s - 4), 14, fill=(255, 226, 192, 90))
            d.rounded_rectangle((x + 12, y + 10, x + s - 40, y + 22), 6, fill=(255, 255, 255, 46))
    for x in range(0, w + 1, s): d.line([(x, 0), (x, h)], fill=(214, 160, 120, 120), width=5)
    for y in range(0, h + 1, s): d.line([(0, y), (w, y)], fill=(214, 160, 120, 120), width=5)
    return vignette(im, .12)

FLOORS = {"peach": floor_peach, "pink": floor_pink, "gingham": floor_gingham, "tiles": floor_tiles, "slate": floor_slate,
          "mint": floor_mint, "birch": floor_planks_light}

def floors():
    src = Image.open(os.path.join(V2, "Backgrounds", "Park", "background.png")).convert("RGB")
    out = os.path.join(V2, "Backgrounds", "Park", "Variants"); os.makedirs(out, exist_ok=True)
    W, H = src.size
    for n, f in FLOORS.items():
        bg = src.copy()
        fl = f(W, H - FLOOR_TOP)
        # soft shadow under the counter front
        sh = Image.new("L", fl.size, 0); ImageDraw.Draw(sh).rectangle((0, 0, W, 18), fill=110)
        fl = Image.composite(Image.new("RGB", fl.size, (70, 40, 20)), fl, sh.filter(ImageFilter.GaussianBlur(10)))
        bg.paste(fl, (0, FLOOR_TOP))
        bg.save(os.path.join(out, f"background_{n}.png"), optimize=True)
        # the counter-front layer covers everything from the counter top (row 400) down, so it needs the same floor
        front = bg.convert("RGBA"); m = Image.new("L", bg.size, 0); m.paste(255, (0, 400, W, H)); front.putalpha(m)
        front.save(os.path.join(out, f"layer_front_{n}.png"), optimize=True)
        print("floor", n)

if __name__ == "__main__":
    if "floors" not in sys.argv: trays()
    floors()
