"""Popup restyle MOCKUPS v2 (2026-12-05). The user rejected v1 (pastel palettes) and wants them close to their reference
(a Settings popup: saturated royal-blue panel, thick cream rim with a tan outline, yellow->orange header tab with a paper
clip, red round close, cyan->blue "pillow" tiles in a cream well, lime-green / golden-yellow chunky buttons with a dark
lip, white text with a thick dark stroke). Colours are sampled from that screenshot. Matte: no mirror streaks, depth comes
from the lip, a soft inner light at the top and a soft inner shade at the bottom of every face ("pillow" bevel).
Design only, nothing in the game changes.
Out: Docs/Mockups/V2-Popups-Ref.png (+ Build/Shots/popup2_<palette>_<kind>.png)
Run: python -I Tools/ArtPipeline/make_popup_mockups_v2.py"""
import os, math, sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
FB = os.path.join(ROOT, "Assets", "GrillSort", "Fonts", "Fredoka-Bold.ttf")
UI = os.path.join(ROOT, "ArtSource", "V2", "ui")
ICONS = os.path.join(ROOT, "Assets", "GrillSort", "Art", "V2", "UI")
SHOTS = os.path.join(ROOT, "Build", "Shots")
K = 2
W, H = 1080, 2340

def hx(s): s = s.lstrip("#"); return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))

# one look, four colourings. (top, mid, lip, line) per element; the first is sampled from the user's reference
BTN_GREEN = (hx("8BEA2A"), hx("3FC10A"), hx("1E8A05"), hx("1B6A07"))
BTN_YELLOW = (hx("FFE43A"), hx("F8B70C"), hx("D9820A"), hx("A05A08"))
BTN_RED = (hx("FF7A6B"), hx("EE3B2E"), hx("B51F17"), hx("861510"))
TAB = (hx("FFE04A"), hx("FFB12E"), hx("E07F22"), hx("B45C16"))
PALETTES = {
    "Reference Blue": dict(panel=hx("0B6EF0"), panelEdge=hx("0656CC"), tile=(hx("4ED6FC"), hx("0A86FD"), hx("0162E4"), hx("1E609C")),
                           label=hx("2E3560"), version=hx("0A3A94")),
    "Ocean Teal":     dict(panel=hx("0FA3C9"), panelEdge=hx("0A80A6"), tile=(hx("6CE8F2"), hx("19B6D8"), hx("0C86AE"), hx("0A6A88")),
                           label=hx("1F4250"), version=hx("064A62")),
    "Sky Blue":       dict(panel=hx("3E98F2"), panelEdge=hx("2A7AD8"), tile=(hx("7FDCFF"), hx("3AA4F6"), hx("1E74D4"), hx("1A5CA8")),
                           label=hx("2E3560"), version=hx("103E8A")),
    "Royal Purple":   dict(panel=hx("7B55E6"), panelEdge=hx("5F3CC8"), tile=(hx("C49BFF"), hx("8E62F0"), hx("6438C8"), hx("4E2AA0")),
                           label=hx("3A2D66"), version=hx("3A1F8A")),
}
RIM, RIM_LINE, WELL, WELL_EDGE = hx("FBF1E0"), hx("D9B48F"), hx("F7EEDD"), hx("E3D3BA")

FONTVAR = None  # e.g. b"ExtraBold" for a variable font

def font(px):
    f = ImageFont.truetype(FB, round(px * K))
    if FONTVAR: f.set_variation_by_name(FONTVAR)
    return f
def S(*v): return [round(x * K) for x in v]

def rr_mask(size, box, r):
    m = Image.new("L", size, 0); ImageDraw.Draw(m).rounded_rectangle(S(*box), radius=r * K, fill=255); return m

def vgrad(size, box, top, bot):
    x0, y0, x1, y1 = S(*box); g = Image.new("RGBA", (1, max(1, y1 - y0)))
    for y in range(y1 - y0):
        t = y / max(1, y1 - y0 - 1); g.putpixel((0, y), tuple(round(top[i] + (bot[i] - top[i]) * t) for i in range(3)) + (255,))
    layer = Image.new("RGBA", size, (0, 0, 0, 0)); layer.paste(g.resize((x1 - x0, y1 - y0)), (x0, y0)); return layer

def put(base, layer, mask):
    layer.putalpha(ImageChops.multiply(layer.getchannel("A"), mask)); base.alpha_composite(layer)

def pillow(base, box, r, cols, lip=14, ow=5, shadow=True):
    """Matte 3D 'pillow' shape: shadow, outline, lip, gradient face, soft inner light on top, soft inner shade below."""
    top, mid, lipc, line = cols
    x0, y0, x1, y1 = box
    if shadow:
        sh = Image.new("RGBA", base.size, (0, 0, 0, 0))
        ImageDraw.Draw(sh).rounded_rectangle(S(x0 - ow, y0 + 6, x1 + ow, y1 + ow + 10), radius=(r + ow) * K, fill=(20, 20, 40, 80))
        base.alpha_composite(sh.filter(ImageFilter.GaussianBlur(7 * K)))
    d = ImageDraw.Draw(base)
    d.rounded_rectangle(S(x0 - ow, y0 - ow, x1 + ow, y1 + ow), radius=(r + ow) * K, fill=line)
    d.rounded_rectangle(S(x0, y0, x1, y1), radius=r * K, fill=lipc)
    fb = (x0, y0, x1, y1 - lip); m = rr_mask(base.size, fb, r)
    put(base, vgrad(base.size, fb, top, mid), m)
    hl = Image.new("RGBA", base.size, (0, 0, 0, 0)); hd = ImageDraw.Draw(hl)              # soft light, upper half
    inset = max(6, min(16, (x1 - x0) // 12))
    hd.rounded_rectangle(S(x0 + inset, y0 + 4, x1 - inset, y0 + (fb[3] - y0) * .5), radius=max(6, r - inset) * K, fill=(255, 255, 255, 64))
    put(base, hl.filter(ImageFilter.GaussianBlur(11 * K)), m)
    shd = Image.new("RGBA", base.size, (0, 0, 0, 0)); sd = ImageDraw.Draw(shd)            # soft shade along the lower edge
    sd.rounded_rectangle(S(x0 - 10, fb[3] - 16, x1 + 10, fb[3] + 20), radius=r * K, fill=lipc + (120,))
    put(base, shd.filter(ImageFilter.GaussianBlur(6 * K)), m)

def ref_tile(base, box, r, cols):
    """Toggle tile copied from the user's reference: thin rosy-grey outline, dark blue edge, cyan rim on top,
    gradient face, a short darker bottom edge and a soft shadow on the cream well."""
    top, mid, lipc, line = cols
    x0, y0, x1, y1 = box
    sh = Image.new("RGBA", base.size, (0, 0, 0, 0))
    ImageDraw.Draw(sh).rounded_rectangle(S(x0, y0 + 8, x1, y1 + 10), radius=r * K, fill=(90, 70, 50, 70))
    base.alpha_composite(sh.filter(ImageFilter.GaussianBlur(5 * K)))
    d = ImageDraw.Draw(base)
    d.rounded_rectangle(S(x0 - 4, y0 - 4, x1 + 4, y1 + 4), radius=(r + 4) * K, fill=hx("C3B6B2"))    # rosy outline
    d.rounded_rectangle(S(x0, y0, x1, y1), radius=r * K, fill=lipc)                                     # dark edge / bottom
    m = rr_mask(base.size, (x0 + 3, y0 + 3, x1 - 3, y1 - 9), r - 3)
    put(base, vgrad(base.size, (x0, y0, x1, y1 - 9), top, mid), m)                                      # cyan rim colour
    m2 = rr_mask(base.size, (x0 + 9, y0 + 12, x1 - 9, y1 - 13), r - 9)
    put(base, vgrad(base.size, (x0, y0 + 12, x1, y1 - 13), tuple(round(a * .45 + b * .55) for a, b in zip(top, mid)), mid), m2)
    hl = Image.new("RGBA", base.size, (0, 0, 0, 0))                                                     # soft light, top
    ImageDraw.Draw(hl).rounded_rectangle(S(x0 + 14, y0 + 8, x1 - 14, y0 + (y1 - y0) * .35), radius=(r - 12) * K, fill=(255, 255, 255, 46))
    put(base, hl.filter(ImageFilter.GaussianBlur(12 * K)), m)

def label(base, xy, s, size, fill, stroke=None, sw=0, drop=0):
    d = ImageDraw.Draw(base); f = font(size); x, y = xy[0] * K, xy[1] * K
    if drop: d.text((x, y + drop * K), s, font=f, fill=stroke, anchor="mm", stroke_width=sw * K, stroke_fill=stroke)
    d.text((x, y), s, font=f, fill=fill, anchor="mm", stroke_width=sw * K, stroke_fill=stroke)

def glyph(base, name, cx, cy, size, shade):
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import toggle_icons
    g = toggle_icons.render(name, size * K, tuple(shade))
    base.alpha_composite(g, S(cx - size / 2, cy - size / 2)); return
    g = Image.open(os.path.join(UI, f"glyph_{name}.png")).convert("RGBA").resize((size * K, size * K), Image.LANCZOS)
    sh = Image.new("RGBA", g.size, shade + (0,)); sh.putalpha(g.getchannel("A").point(lambda v: v * .5))
    base.alpha_composite(sh, S(cx - size / 2, cy - size / 2 + 4)); base.alpha_composite(g, S(cx - size / 2, cy - size / 2))

def clip(base, x, y):
    """Grey paper clip hooked over the tab's left end, tilted like the reference."""
    L = Image.new("RGBA", S(80, 140), (0, 0, 0, 0)); d = ImageDraw.Draw(L)
    for col, w in ((hx("5E6B7A"), 10), (hx("C9D3DE"), 5)):
        d.rounded_rectangle(S(20, 10, 58, 128), radius=19 * K, outline=col, width=w * K)
        d.rounded_rectangle(S(30, 26, 48, 104), radius=9 * K, outline=col, width=w * K)
    L = L.rotate(28, resample=Image.BICUBIC, expand=True)
    base.alpha_composite(L, S(x - 20, y - 10))

def close(base, cx, cy):
    pillow(base, (cx - 50, cy - 50, cx + 50, cy + 56), 50, (hx("FF6E5E"), hx("E8322A"), hx("A8180F"), hx("7A120C")), lip=10, ow=5)
    d = ImageDraw.Draw(base)
    for w, col in ((24, hx("8C1A12")), (14, hx("FFF4E8"))):
        for a, b in (((-17, -19), (17, 15)), ((17, -19), (-17, 15))):
            d.line(S(cx + a[0], cy + a[1], cx + b[0], cy + b[1]), fill=col, width=w * K)
        for p in ((-17, -19), (17, 15), (17, -19), (-17, 15)):
            d.ellipse(S(cx + p[0] - w / 2, cy + p[1] - w / 2, cx + p[0] + w / 2, cy + p[1] + w / 2), fill=col)

def panel(base, box, p, title):
    x0, y0, x1, y1 = box
    sh = Image.new("RGBA", base.size, (0, 0, 0, 0))
    ImageDraw.Draw(sh).rounded_rectangle(S(x0, y0 + 14, x1, y1 + 22), radius=80 * K, fill=(10, 20, 50, 110))
    base.alpha_composite(sh.filter(ImageFilter.GaussianBlur(12 * K)))
    d = ImageDraw.Draw(base)
    d.rounded_rectangle(S(x0 - 6, y0 - 6, x1 + 6, y1 + 6), radius=84 * K, fill=RIM_LINE)          # tan outline
    d.rounded_rectangle(S(x0, y0, x1, y1), radius=78 * K, fill=RIM)                                  # cream rim
    ib = (x0 + 20, y0 + 20, x1 - 20, y1 - 20)
    d.rounded_rectangle(S(*ib), radius=62 * K, fill=p["panelEdge"])
    m = rr_mask(base.size, (ib[0] + 8, ib[1] + 6, ib[2] - 8, ib[3] - 12), 56)                       # inner face, darker ring around it
    put(base, vgrad(base.size, ib, tuple(min(255, c + 14) for c in p["panel"]), p["panel"]), m)
    tx, tw = (x0 + x1) // 2, 470                                                                     # header tab + clip
    pillow(base, (tx - tw // 2, y0 - 78, tx + tw // 2, y0 + 44), 30, TAB, lip=12, ow=5)
    label(base, (tx, y0 - 24), title, 74, hx("FFFFFF"), hx("7E2A12"), 9, drop=5)
    clip(base, tx - tw // 2 - 26, y0 - 96)
    close(base, x1 + 6, y0 - 26)

def well(base, box):
    x0, y0, x1, y1 = box; d = ImageDraw.Draw(base)
    d.rounded_rectangle(S(x0 - 5, y0 - 5, x1 + 5, y1 + 5), radius=46 * K, fill=WELL_EDGE)
    d.rounded_rectangle(S(x0, y0, x1, y1), radius=42 * K, fill=WELL)
    ins = Image.new("RGBA", base.size, (0, 0, 0, 0))
    ImageDraw.Draw(ins).rounded_rectangle(S(x0, y0, x1, y0 + 24), radius=42 * K, fill=WELL_EDGE + (160,))
    put(base, ins.filter(ImageFilter.GaussianBlur(5 * K)), rr_mask(base.size, box, 42))

def button(base, cx, cy, w, h, cols, text, size=64):
    pillow(base, (cx - w // 2, cy - h // 2, cx + w // 2, cy + h // 2), 44, cols, lip=16, ow=5)
    label(base, (cx, cy - 9), text, size, hx("FFFFFF"), cols[3], 8, drop=4)

def frame(bg):
    im = Image.open(os.path.join(SHOTS, f"bgopt_{bg}.png")).convert("RGBA").resize((W * K, H * K), Image.LANCZOS)
    im.alpha_composite(Image.new("RGBA", im.size, (10, 15, 30, 150))); return im

def settings(p, bg):
    im = frame(bg)
    panel(im, (140, 800, 940, 1560), p, "Settings")
    well(im, (200, 900, 880, 1215))
    for x, g, l in ((320, "sound", "Sound"), (540, "music", "Music"), (760, "vibrate", "Haptic")):
        ref_tile(im, (x - 84, 926, x + 84, 1094), 56, p["tile"])
        glyph(im, g, x, 1002, 100, p["tile"][3])
        label(im, (x, 1150), l, 44, p["label"])
    button(im, 362, 1340, 310, 140, BTN_GREEN, "Home")
    button(im, 718, 1340, 310, 140, BTN_YELLOW, "Retry")
    label(im, (540, 1480), "Version 0.2.3", 40, p["version"])
    return im.resize((W, H), Image.LANCZOS)

def stuck(p, bg):
    im = frame(bg)
    panel(im, (140, 740, 940, 1640), p, "Stuck?")
    label(im, (540, 860), "No moves left. Pick a helper!", 42, hx("FFFFFF"), p["panelEdge"], 5)
    well(im, (200, 930, 880, 1250))
    for x, ic, l in ((320, "undo", "Undo"), (540, "shuffle", "Shuffle"), (760, "add_tray", "+Tray")):
        pillow(im, (x - 82, 960, x + 82, 1120), 36, (hx("FFF9EE"), hx("F6EAD4"), hx("DCC6A2"), hx("B8996E")), lip=14, ow=4)
        icon = Image.open(os.path.join(ICONS, f"icon_{ic}.png")).convert("RGBA").resize((112 * K, 112 * K), Image.LANCZOS)
        im.alpha_composite(icon, S(x - 56, 1032 - 62))
        pillow(im, (x + 46, 942, x + 100, 996), 27, (hx("FF6E5E"), hx("E8322A"), hx("A8180F"), hx("7A120C")), lip=5, ow=4, shadow=False)
        label(im, (x + 73, 966), "1", 32, hx("FFFFFF"))
        label(im, (x, 1180), l, 44, p["label"])
    button(im, 540, 1380, 560, 150, BTN_GREEN, "Continue", 64)
    pillow(im, (712, 1318, 800, 1368), 20, BTN_YELLOW, lip=6, ow=4, shadow=False)
    label(im, (756, 1340), "AD", 30, hx("FFFFFF"), BTN_YELLOW[3], 3)
    button(im, 540, 1545, 380, 120, BTN_RED, "Give up", 52)
    return im.resize((W, H), Image.LANCZOS)

def main():
    bgs = {"Reference Blue": "park", "Ocean Teal": "seaside", "Sky Blue": "sunset", "Royal Purple": "lavender"}
    cells = []
    for name, p in PALETTES.items():
        a, b = settings(p, bgs[name]), stuck(p, bgs[name])
        tag = name.lower().replace(" ", "_")
        a.save(os.path.join(SHOTS, f"popup2_{tag}_settings.png")); b.save(os.path.join(SHOTS, f"popup2_{tag}_stuck.png"))
        cells.append((name, p, a, b))
    cw = 480; ph = 690
    sheet = Image.new("RGB", (len(cells) * (cw + 24) + 24, 80 + 2 * ph + 30 + 70), (36, 30, 30)); d = ImageDraw.Draw(sheet)
    d.text((24, 18), "Popups in your reference's style (colours sampled from it) + 3 close colour variants. Mockups only.",
           font=ImageFont.truetype(FB, 32), fill="white")
    for i, (name, p, a, b) in enumerate(cells):
        x = 24 + i * (cw + 24)
        for j, im in enumerate((a, b)):
            c = im.crop((60, 560, 1020, 560 + round(960 * ph / cw))).resize((cw, ph), Image.LANCZOS)
            sheet.paste(c, (x, 80 + j * (ph + 10)))
        d.text((x, 80 + 2 * ph + 34), f"{i + 1}  {name}", font=ImageFont.truetype(FB, 38), fill=(255, 214, 90))
    sheet.save(os.path.join(ROOT, "Docs", "Mockups", "V2-Popups-Ref.png"), optimize=True)
    print(sheet.size)

if __name__ == "__main__":
    main()
