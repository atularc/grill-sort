"""Popup restyle MOCKUPS (2026-12-05, user: "not glossy, but a really good amount of depth ... outlines, good edges, shadows
... colours that are soothing, make humans feel good, relaxed and charming"; reference = a settings popup the user sent:
blue panel with a cream rim, orange tab header, round red close, 3D toggle tiles in a cream well, chunky Home / Retry
buttons with a thick bottom lip). Design only, nothing in the game changes.
Every element is built the same way (matte depth): soft drop shadow -> dark same-hue outline -> darker bottom lip ->
face with a gentle top-to-bottom gradient -> a soft light band on the upper part (matte, no mirror streak) -> thin rim
light. Drawn at 2x and scaled down.
Out: Docs/Mockups/V2-Popups-Calm.png (+ Build/Shots/popup_<palette>_<kind>.png)
Run: python -I Tools/ArtPipeline/make_popup_mockups.py"""
import os, colorsys
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
FB = os.path.join(ROOT, "Assets", "GrillSort", "Fonts", "Fredoka-Bold.ttf")
FS = os.path.join(ROOT, "Assets", "GrillSort", "Fonts", "Fredoka-SemiBold.ttf")
UI = os.path.join(ROOT, "ArtSource", "V2", "ui")
SHOTS = os.path.join(ROOT, "Build", "Shots")
K = 2                                   # supersampling
W, H = 1080, 2340

def hx(s): s = s.lstrip("#"); return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
def shade(c, v=1.0, s=1.0):
    h, l, sa = colorsys.rgb_to_hls(*[x / 255 for x in c[:3]])
    r, g, b = colorsys.hls_to_rgb(h, max(0, min(1, l * v)), max(0, min(1, sa * s)))
    return (round(r * 255), round(g * 255), round(b * 255))

# soothing palettes: cool calm bases (blue / teal / lavender / sage) with ONE warm accent for the header, so it still feels
# friendly; buttons stay green = go, warm = again. Every outline is a deep tone of its own colour, never black.
PALETTES = {
    "Ocean Breeze": dict(panel=hx("5DB7EC"), rim=hx("FFF7EA"), line=hx("1F4F86"), tab=hx("FFB25E"), tile=hx("4FA3E8"),
                         ok=hx("6CCB5F"), alt=hx("FFC94D"), close=hx("F2675E"), label=hx("23446E"), dim=hx("0E2A44")),
    "Mint Spa":     dict(panel=hx("6CCFB8"), rim=hx("FFF9EE"), line=hx("1E6B5E"), tab=hx("FF9F87"), tile=hx("3FB7A0"),
                         ok=hx("5DBF7A"), alt=hx("FFB86B"), close=hx("EE6B6B"), label=hx("1C5A4F"), dim=hx("0F3530")),
    "Lavender Dusk": dict(panel=hx("A493E6"), rim=hx("FFF8F0"), line=hx("4A3A8C"), tab=hx("FFD36E"), tile=hx("8C79DE"),
                         ok=hx("5FC7A6"), alt=hx("FF9EB5"), close=hx("F2677A"), label=hx("43337E"), dim=hx("241B45")),
    "Sage & Cream": dict(panel=hx("9CCB8E"), rim=hx("FFF8EC"), line=hx("3F6B3A"), tab=hx("F6B36B"), tile=hx("78B46B"),
                         ok=hx("57B86A"), alt=hx("F2C35A"), close=hx("E8705F"), label=hx("3A5E35"), dim=hx("1E321C")),
}

def font(path, px): return ImageFont.truetype(path, px * K)

def rrect(draw, box, r, fill): draw.rounded_rectangle([v * K for v in box], radius=r * K, fill=fill)

def blob(base, box, r, c, line, lip=12, ow=6, shadow=True, band=True):
    """One matte 3D shape: shadow, outline, lip, face, soft band, rim light. box = (x0, y0, x1, y1) of the whole shape."""
    x0, y0, x1, y1 = box
    if shadow:
        sh = Image.new("RGBA", base.size, (0, 0, 0, 0)); d = ImageDraw.Draw(sh)
        rrect(d, (x0 - ow, y0 + 10, x1 + ow, y1 + ow + 12), r + ow, (0, 0, 0, 70))
        base.alpha_composite(sh.filter(ImageFilter.GaussianBlur(9 * K)))
    d = ImageDraw.Draw(base)
    rrect(d, (x0 - ow, y0 - ow, x1 + ow, y1 + ow), r + ow, line + (255,))
    rrect(d, (x0, y0, x1, y1), r, shade(c, .74) + (255,))                       # lip (shows at the bottom)
    face = Image.new("RGBA", base.size, (0, 0, 0, 0)); fd = ImageDraw.Draw(face)
    top, bot = shade(c, 1.10, 1.02), shade(c, .96)
    fh = y1 - lip - y0
    grad = Image.new("RGBA", (1, max(1, fh * K)))
    for y in range(fh * K):
        t = y / max(1, fh * K - 1); grad.putpixel((0, y), tuple(round(top[i] + (bot[i] - top[i]) * t) for i in range(3)) + (255,))
    grad = grad.resize(((x1 - x0) * K, fh * K))
    m = Image.new("L", grad.size, 0); ImageDraw.Draw(m).rounded_rectangle([0, 0, grad.width - 1, grad.height - 1], radius=r * K, fill=255)
    face.paste(grad, (x0 * K, y0 * K), m)
    if band:                                                                     # soft matte light on the upper part
        bd = Image.new("RGBA", base.size, (0, 0, 0, 0)); bdd = ImageDraw.Draw(bd)
        inset = max(6, min(18, (x1 - x0) // 14))
        rrect(bdd, (x0 + inset, y0 + 5, x1 - inset, y0 + int(fh * .46)), max(4, r - inset // 2), (255, 255, 255, 34))
        face.alpha_composite(bd.filter(ImageFilter.GaussianBlur(6 * K)))
        rl = Image.new("RGBA", base.size, (0, 0, 0, 0)); rd = ImageDraw.Draw(rl)   # thin rim light along the top edge
        rd.rounded_rectangle([(x0 + 3) * K, (y0 + 3) * K, (x1 - 3) * K, (y0 + r) * K], radius=(r - 3) * K, outline=(255, 255, 255, 110), width=2 * K)
        cut = Image.new("L", base.size, 0); ImageDraw.Draw(cut).rectangle([0, 0, base.width, (y0 + r * .55) * K], fill=255)
        rl.putalpha(Image.composite(rl.getchannel("A"), Image.new("L", base.size, 0), cut)); face.alpha_composite(rl)
    base.alpha_composite(face)

def text(base, xy, s, size, fill, stroke=None, sw=0, anchor="mm", path=FB, drop=True):
    d = ImageDraw.Draw(base); f = font(path, size); x, y = xy[0] * K, xy[1] * K
    if drop and stroke:
        d.text((x, y + 4 * K), s, font=f, fill=stroke, anchor=anchor, stroke_width=sw * K, stroke_fill=stroke)
    d.text((x, y), s, font=f, fill=fill, anchor=anchor, stroke_width=sw * K, stroke_fill=stroke)

def glyph(base, name, cx, cy, size, line):
    g = Image.open(os.path.join(UI, f"glyph_{name}.png")).convert("RGBA").resize((size * K, size * K), Image.LANCZOS)
    a = g.getchannel("A")
    sh = Image.new("RGBA", g.size, line + (0,)); sh.putalpha(a.point(lambda v: v * .55))
    base.alpha_composite(sh, ((cx - size // 2) * K, (cy - size // 2 + 4) * K))
    base.alpha_composite(g, ((cx - size // 2) * K, (cy - size // 2) * K))

def close_btn(base, cx, cy, p):
    blob(base, (cx - 52, cy - 52, cx + 52, cy + 58), 52, p["close"], shade(p["close"], .45), lip=10, ow=6)
    d = ImageDraw.Draw(base)
    for a, b in (((-20, -18), (20, 22)), ((20, -18), (-20, 22))):
        d.line([(cx + a[0]) * K, (cy + a[1]) * K, (cx + b[0]) * K, (cy + b[1]) * K], fill=shade(p["close"], .45), width=22 * K)
    for a, b in (((-20, -20), (20, 20)), ((20, -20), (-20, 20))):
        d.line([(cx + a[0]) * K, (cy + a[1]) * K, (cx + b[0]) * K, (cy + b[1]) * K], fill=(255, 255, 255), width=14 * K)

def panel(base, box, p, title):
    x0, y0, x1, y1 = box
    blob(base, (x0, y0, x1, y1), 64, p["rim"], p["line"], lip=0, ow=8, band=False)        # cream rim
    blob(base, (x0 + 18, y0 + 18, x1 - 18, y1 - 18), 50, p["panel"], shade(p["panel"], .8), lip=16, ow=0, shadow=False)
    # tab header (overlaps the top edge) + paper clip
    tw = 520; tx = (x0 + x1) // 2
    blob(base, (tx - tw // 2, y0 - 70, tx + tw // 2, y0 + 62), 34, p["tab"], shade(p["tab"], .5), lip=14, ow=6)
    text(base, (tx, y0 - 10), title, 66, (255, 255, 255), shade(p["tab"], .42), 7)
    close_btn(base, x1 - 10, y0 - 6, p)

def well(base, box, p):
    x0, y0, x1, y1 = box
    d = ImageDraw.Draw(base)
    rrect(d, (x0 - 5, y0 - 5, x1 + 5, y1 + 5), 44, shade(p["panel"], .72) + (255,))
    rrect(d, (x0, y0, x1, y1), 40, p["rim"] + (255,))
    ins = Image.new("RGBA", base.size, (0, 0, 0, 0)); idr = ImageDraw.Draw(ins)        # inner shadow along the top
    rrect(idr, (x0, y0, x1, y0 + 26), 40, shade(p["panel"], .6) + (70,))
    base.alpha_composite(ins.filter(ImageFilter.GaussianBlur(5 * K)))

def button(base, cx, cy, w, h, c, label, p, size=58):
    blob(base, (cx - w // 2, cy - h // 2, cx + w // 2, cy + h // 2), 40, c, shade(c, .5), lip=16, ow=6)
    text(base, (cx, cy - 8), label, size, (255, 255, 255), shade(c, .42), 6)

def tile(base, cx, cy, p, g, label, on=True):
    c = p["tile"] if on else hx("B9B9C4")
    blob(base, (cx - 74, cy - 70, cx + 74, cy + 76), 34, c, shade(c, .5), lip=14, ow=5)
    glyph(base, g, cx, cy - 6, 84, shade(c, .45))
    text(base, (cx, cy + 122), label, 40, p["label"], drop=False)

def frame(bgname, p):
    bg = Image.open(os.path.join(SHOTS, f"bgopt_{bgname}.png")).convert("RGBA").resize((W * K, H * K), Image.LANCZOS)
    dim = Image.new("RGBA", bg.size, p["dim"] + (165,)); bg.alpha_composite(dim)
    return bg

def settings(p, bgname):
    im = frame(bgname, p)
    px0, py0, px1, py1 = 110, 760, 970, 1560
    panel(im, (px0, py0, px1, py1), p, "Settings")
    well(im, (165, 880, 915, 1180), p)
    for x, g, l in ((290, "sound", "Sound"), (540, "music", "Music"), (790, "vibrate", "Haptic")):
        tile(im, x, 990, p, g, l, on=(g != "music"))
    button(im, 340, 1300, 330, 140, p["ok"], "Home", p)
    button(im, 740, 1300, 330, 140, p["alt"], "Retry", p)
    text(im, (540, 1450), "Version 0.2.3", 34, shade(p["panel"], .45), drop=False, path=FS)
    return im.resize((W, H), Image.LANCZOS)

def stuck(p, bgname):
    im = frame(bgname, p)
    panel(im, (110, 700, 970, 1640), p, "Stuck?")
    text(im, (540, 845), "No moves left. Pick a helper!", 42, (255, 255, 255), shade(p["panel"], .45), 4)
    well(im, (165, 920, 915, 1230), p)
    for x, ic, l in ((290, "undo", "Undo"), (540, "shuffle", "Shuffle"), (790, "add_tray", "+Tray")):
        blob(im, (x - 74, 960, x + 74, 1106), 34, p["rim"], shade(p["alt"], .5), lip=14, ow=5)
        icon = Image.open(os.path.join(ROOT, "Assets", "GrillSort", "Art", "V2", "UI", f"icon_{ic}.png")).convert("RGBA").resize((104 * K, 104 * K), Image.LANCZOS)
        im.alpha_composite(icon, ((x - 52) * K, (1026 - 56) * K))
        blob(im, (x + 34, 942, x + 86, 994), 26, p["close"], shade(p["close"], .45), lip=6, ow=4, shadow=False, band=False)
        text(im, (x + 60, 966), "1", 30, (255, 255, 255), drop=False)
        text(im, (x, 1166), l, 40, p["label"], drop=False)
    button(im, 540, 1350, 560, 150, p["ok"], "Continue", p, 58)
    blob(im, (712, 1300, 800, 1350), 18, p["alt"], shade(p["alt"], .5), lip=6, ow=4, shadow=False, band=False)
    text(im, (756, 1323), "AD", 30, (255, 255, 255), shade(p["alt"], .45), 3, drop=False)
    button(im, 540, 1520, 400, 120, p["close"], "Give up", p, 46)
    return im.resize((W, H), Image.LANCZOS)

def main():
    bgs = {"Ocean Breeze": "seaside", "Mint Spa": "garden", "Lavender Dusk": "lavender", "Sage & Cream": "park"}
    cells = []
    for name, p in PALETTES.items():
        a, b = settings(p, bgs[name]), stuck(p, bgs[name])
        tag = name.lower().replace(" ", "_").replace("&", "and")
        a.save(os.path.join(SHOTS, f"popup_{tag}_settings.png")); b.save(os.path.join(SHOTS, f"popup_{tag}_stuck.png"))
        cells.append((name, p, a, b))
    cw, ch = 480, 1040
    sheet = Image.new("RGB", (len(cells) * (cw + 24) + 24, 80 + 2 * (ch - 330) + 150), (36, 30, 30)); d = ImageDraw.Draw(sheet)
    d.text((24, 18), "Popup restyle: matte depth (outline + lip + soft light), 4 calm palettes. Mockups only.", font=ImageFont.truetype(FB, 34), fill="white")
    for i, (name, p, a, b) in enumerate(cells):
        x = 24 + i * (cw + 24)
        sheet.paste(a.resize((cw, ch), Image.LANCZOS).crop((0, 230, cw, ch - 120)).resize((cw, ch - 350)), (x, 80))
        sheet.paste(b.resize((cw, ch), Image.LANCZOS).crop((0, 230, cw, ch - 120)).resize((cw, ch - 350)), (x, 80 + ch - 330))
        y = 80 + 2 * (ch - 330) + 10
        d.text((x, y), f"{i + 1}  {name}", font=ImageFont.truetype(FB, 36), fill=(255, 214, 90))
        for j, k in enumerate(("panel", "tab", "ok", "alt", "close")):
            d.rounded_rectangle([x + j * 92, y + 52, x + j * 92 + 80, y + 100], radius=12, fill=p[k], outline=p["line"], width=3)
            d.text((x + j * 92 + 40, y + 120), "#%02X%02X%02X" % p[k], font=ImageFont.truetype(FS, 18), fill=(210, 210, 210), anchor="mm")
    sheet.save(os.path.join(ROOT, "Docs", "Mockups", "V2-Popups-Calm.png"), optimize=True)
    print(sheet.size)

if __name__ == "__main__":
    main()
