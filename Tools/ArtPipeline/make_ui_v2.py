# Art direction v2 UI kit (2026-12-04): Skewer Jam-level panels, buttons, pills, discs and badges drawn in code.
# Look: chunky 3D cartoon, flat lighter top band + darker bottom lip, thick outline, NO mirror gloss streaks.
# Every shape is drawn at SS x the final size and downsampled with LANCZOS, so edges are crisp and clean.
# Output: ArtSource/V2/ui/*.png at the exact in-game size for a 1080x1920 layout (9-slice borders listed in BORDERS).
# Usage (repo root):  python -I Tools/ArtPipeline/make_ui_v2.py
import os, json
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "ArtSource", "V2", "ui")
FONT = os.path.join(ROOT, "Assets", "GrillSort", "Fonts", "Fredoka-Bold.ttf")
SS = 4

# ---- palette (also in Docs/ArtDirection-v2.md) ----
CREAM, CREAM_IN, PEACH_WELL = (255, 246, 226), (255, 240, 212), (246, 222, 196)
ORANGE_LINE, BROWN_TITLE = (226, 128, 46), (168, 78, 36)
YELLOW, YELLOW_TOP, YELLOW_LIP = (255, 209, 72), (255, 228, 120), (236, 160, 38)
BUTTONS = {  # name: (top band, body, lip, outline, text outline)
    "green": ((150, 228, 80), (98, 196, 46), (62, 146, 30), (44, 112, 22), (40, 104, 20)),
    "red": ((255, 124, 108), (240, 76, 66), (190, 46, 42), (150, 32, 30), (140, 30, 28)),
    "blue": ((120, 200, 255), (62, 164, 240), (34, 116, 196), (26, 88, 160), (24, 82, 150)),
    "gold": ((255, 226, 110), (255, 196, 52), (222, 142, 22), (176, 104, 18), (150, 84, 14)),
    "grey": ((206, 210, 218), (168, 174, 186), (126, 132, 146), (96, 100, 112), (90, 94, 104)),
    "orange": ((255, 196, 84), (252, 152, 30), (206, 100, 14), (168, 76, 10), (150, 66, 8)),
}

def rr(d, box, r, fill):
    d.rounded_rectangle([round(v) for v in box], radius=round(r), fill=fill)

def finish(big, w, h):
    return big.resize((w, h), Image.LANCZOS)

def canvas(w, h):
    return Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))

def button(w, h, color, radius=None):
    """Chunky button: outline, dark bottom lip, body, flat lighter top band, tiny soft highlight (no streaks)."""
    top, body, lip, line, _ = BUTTONS[color]
    im = canvas(w, h); d = ImageDraw.Draw(im); S = SS
    r = (radius or h * 0.30) * S
    o = 5 * S          # outline
    l = max(8, h * 0.08) * S   # lip height
    rr(d, (0, 0, w * S, h * S), r, line)
    rr(d, (o, o, w * S - o, h * S - o), r - o, lip)
    rr(d, (o, o, w * S - o, h * S - o - l), r - o, body)
    band = (h * S - o - l) * 0.48
    rr(d, (o + 4 * S, o + 3 * S, w * S - o - 4 * S, o + band), (r - o) * 0.8, top)
    # soft little highlight dot, top-left (subtle, matte)
    hl = Image.new("RGBA", im.size, (0, 0, 0, 0)); hd = ImageDraw.Draw(hl)
    hd.ellipse([o + r * 0.35, o + 6 * S, o + r * 0.35 + 22 * S, o + 6 * S + 12 * S], fill=(255, 255, 255, 120))
    im.alpha_composite(hl.filter(ImageFilter.GaussianBlur(2 * S)))
    return finish(im, w, h)

def panel(w, h):
    """Popup body: thick orange outline, cream fill, a slightly darker inner rim at the bottom for depth."""
    im = canvas(w, h); d = ImageDraw.Draw(im); S = SS
    r, o = 52 * S, 11 * S
    rr(d, (0, 0, w * S, h * S), r, ORANGE_LINE)
    rr(d, (o, o, w * S - o, h * S - o), r - o, (238, 206, 166))
    rr(d, (o, o, w * S - o, h * S - o - 9 * S), r - o, CREAM)
    return finish(im, w, h)

def well(w, h):
    im = canvas(w, h); d = ImageDraw.Draw(im); S = SS
    rr(d, (0, 0, w * S, h * S), 30 * S, (232, 200, 168))
    rr(d, (0, 4 * S, w * S, h * S), 30 * S, PEACH_WELL)
    return finish(im, w, h)

def header_tab(w, h):
    """Yellow folder-tab header: a wide bar with a raised centre tab and a dark slot, orange outline, lip below."""
    bump_w, bump_h = w * 0.34, h * 0.22
    im = canvas(w, h); d = ImageDraw.Draw(im); S = SS
    o = 8 * S
    bx0, bx1 = (w * S - bump_w * S) / 2, (w * S + bump_w * S) / 2
    by = bump_h * S
    # outline silhouette
    rr(d, (bx0, 0, bx1, by + 60 * S), 26 * S, ORANGE_LINE)
    rr(d, (0, by, w * S, h * S), 36 * S, ORANGE_LINE)
    # lip
    rr(d, (o, by + o, w * S - o, h * S - o), 30 * S, YELLOW_LIP)
    # body
    rr(d, (bx0 + o, o, bx1 - o, by + 60 * S), 20 * S, YELLOW)
    rr(d, (o, by + o, w * S - o, h * S - o - 12 * S), 30 * S, YELLOW)
    # top band
    rr(d, (o + 10 * S, by + o + 6 * S, w * S - o - 10 * S, by + (h * S - by) * 0.42), 22 * S, YELLOW_TOP)
    # slot in the bump
    sw = bump_w * 0.42 * S
    rr(d, ((w * S - sw) / 2, by * 0.36, (w * S + sw) / 2, by * 0.36 + 13 * S), 7 * S, (214, 140, 34))
    return finish(im, w, h)

def disc(size, ring=(233, 199, 154), face=(255, 243, 216), line=(176, 130, 80)):
    """Round 'cookie' booster disc: outline, darker ring and bottom lip, cream face, soft top band."""
    im = canvas(size, size); d = ImageDraw.Draw(im); S = SS; z = size * S
    d.ellipse([0, 0, z, z], fill=line)
    d.ellipse([5 * S, 5 * S, z - 5 * S, z - 5 * S], fill=(200, 160, 110))
    d.ellipse([5 * S, 5 * S, z - 5 * S, z - 13 * S], fill=ring)
    d.ellipse([16 * S, 14 * S, z - 16 * S, z - 22 * S], fill=face)
    d.ellipse([28 * S, 20 * S, z - 28 * S, z * 0.52], fill=(255, 250, 236))
    return finish(im, size, size)

def pill(w, h, alpha=150):
    """HUD pill: dark warm see-through capsule."""
    im = canvas(w, h); d = ImageDraw.Draw(im); S = SS
    rr(d, (0, 0, w * S, h * S), h * S / 2, (58, 26, 14, alpha))
    return finish(im, w, h)

def badge(size, color=(232, 52, 44), line=(255, 255, 255)):
    im = canvas(size, size); d = ImageDraw.Draw(im); S = SS; z = size * S
    d.ellipse([0, 0, z, z], fill=line)
    d.ellipse([4 * S, 4 * S, z - 4 * S, z - 4 * S], fill=tuple(max(0, c - 50) for c in color))
    d.ellipse([4 * S, 4 * S, z - 4 * S, z - 9 * S], fill=color)
    return finish(im, size, size)

def plus_badge(size):
    """Green '+' badge (booster with 0 left, Skewer Jam style)."""
    im = canvas(size, size); d = ImageDraw.Draw(im); S = SS; z = size * S
    d.ellipse([0, 0, z, z], fill=(255, 255, 255))
    d.ellipse([4 * S, 4 * S, z - 4 * S, z - 4 * S], fill=(44, 112, 22))
    d.ellipse([4 * S, 4 * S, z - 4 * S, z - 9 * S], fill=(98, 196, 46))
    t, L = z * 0.085, z * 0.25
    c = z / 2 - 2 * S
    rr(d, (z / 2 - L, c - t, z / 2 + L, c + t), t * 0.6, (255, 255, 255))
    rr(d, (z / 2 - t, c - L, z / 2 + t, c + L), t * 0.6, (255, 255, 255))
    return finish(im, size, size)

def close_btn(size):
    im = canvas(size, size); d = ImageDraw.Draw(im); S = SS; z = size * S
    w = z * 0.17
    for a, b in (((z * .22, z * .22), (z * .78, z * .78)), ((z * .78, z * .22), (z * .22, z * .78))):
        d.line([a, b], fill=(176, 72, 20), width=int(w * 1.5))
    for a, b in (((z * .22, z * .2), (z * .78, z * .76)), ((z * .78, z * .2), (z * .22, z * .76))):
        d.line([a, b], fill=(240, 112, 36), width=int(w))
    return finish(im, size, size)

def card(w, h):
    """Order card above a customer: cream, soft orange outline, a small tail at the bottom."""
    im = canvas(w, h); d = ImageDraw.Draw(im); S = SS
    tail = 18 * S
    body_h = h * S - tail
    def shape(inset, col, dy=0):
        rr(d, (inset, inset + dy, w * S - inset, body_h - inset + dy), 26 * S - inset, col)
        d.polygon([(w * S / 2 - 22 * S + inset, body_h - inset - 4 * S + dy), (w * S / 2 + 22 * S - inset, body_h - inset - 4 * S + dy),
                   (w * S / 2, h * S - inset * 1.6 + dy)], fill=col)
    shape(0, (214, 150, 84))
    shape(5 * S, (240, 214, 176))
    shape(5 * S, (255, 249, 236), -4 * S)
    return finish(im, w, h)

def plate(w, h, rim=(214, 96, 60)):
    """Satay-style plate on the counter: thin coloured rim ring, cream face, soft inner shade."""
    im = canvas(w, h); d = ImageDraw.Draw(im); S = SS
    d.ellipse([0, 6 * S, w * S, h * S], fill=(170, 120, 80, 120))          # contact shadow
    d.ellipse([0, 0, w * S, h * S - 8 * S], fill=(236, 220, 196))
    d.ellipse([6 * S, 4 * S, w * S - 6 * S, h * S - 14 * S], fill=(255, 250, 238))
    d.ellipse([w * S * .1, h * S * .12, w * S * .9, h * S * .8], outline=rim, width=5 * S)
    d.ellipse([w * S * .16, h * S * .2, w * S * .84, h * S * .72], fill=(250, 240, 222))
    return finish(im, w, h)

def toggle_tile(size, on=True):
    return button(size, size, "green" if on else "grey", radius=size * 0.24)

def sticker(w, h):
    """Praise sticker (NICE / FANTASTIC): purple rounded banner with a white outline (text added in TMP)."""
    im = canvas(w, h); d = ImageDraw.Draw(im); S = SS
    rr(d, (0, 0, w * S, h * S), h * S / 2, (255, 255, 255))
    rr(d, (5 * S, 5 * S, w * S - 5 * S, h * S - 5 * S), h * S / 2 - 5 * S, (98, 50, 170))
    rr(d, (5 * S, 5 * S, w * S - 5 * S, h * S - 11 * S), h * S / 2 - 5 * S, (150, 84, 226))
    rr(d, (14 * S, 9 * S, w * S - 14 * S, h * S * .45), h * S / 4, (178, 120, 240))
    return finish(im, w, h)

def bar(w, h, fill_frac, fill=(126, 214, 60)):
    im = canvas(w, h); d = ImageDraw.Draw(im); S = SS
    rr(d, (0, 0, w * S, h * S), h * S / 2, (64, 28, 16, 200))
    fw = max(h, w * fill_frac) * S
    rr(d, (3 * S, 3 * S, fw - 3 * S, h * S - 3 * S), (h - 6) * S / 2, (78, 160, 34))
    rr(d, (3 * S, 3 * S, fw - 3 * S, h * S - 7 * S), (h - 6) * S / 2, fill)
    return finish(im, w, h)

def close_red(size):
    """Skewer Jam close: red ball, white rim, white X."""
    im = canvas(size, size); d = ImageDraw.Draw(im); S = SS; z = size * S
    d.ellipse([0, 0, z, z], fill=(255, 255, 255))
    d.ellipse([5 * S, 5 * S, z - 5 * S, z - 5 * S], fill=(176, 28, 40))
    d.ellipse([5 * S, 5 * S, z - 5 * S, z - 11 * S], fill=(236, 54, 68))
    d.ellipse([z * .22, z * .12, z * .78, z * .42], fill=(250, 110, 120))
    w = int(z * 0.13)
    for a, b in (((z * .32, z * .3), (z * .68, z * .66)), ((z * .68, z * .3), (z * .32, z * .66))):
        d.line([a, b], fill=(255, 255, 255), width=w)
    for x, y in ((z * .32, z * .3), (z * .68, z * .66), (z * .68, z * .3), (z * .32, z * .66)):
        d.ellipse([x - w / 2, y - w / 2, x + w / 2, y + w / 2], fill=(255, 255, 255))
    return finish(im, size, size)

def pause_btn(size):
    """Rounded square cream button with brown pause bars (bottom-right of the level, Skewer Jam)."""
    im = canvas(size, size); d = ImageDraw.Draw(im); S = SS; z = size * S
    rr(d, (0, 0, z, z), 30 * S, (120, 56, 24))
    rr(d, (5 * S, 5 * S, z - 5 * S, z - 5 * S), 26 * S, (214, 160, 108))
    rr(d, (5 * S, 5 * S, z - 5 * S, z - 13 * S), 26 * S, (255, 243, 222))
    bw, bh = z * .14, z * .42
    for cx in (z * .38, z * .62):
        rr(d, (cx - bw / 2, z * .25, cx + bw / 2, z * .25 + bh), bw / 2, (150, 70, 30))
    return finish(im, size, size)

def video_tag(w, h):
    """Blue clapperboard with a white play triangle (rewarded-ad marker)."""
    im = canvas(w, h); d = ImageDraw.Draw(im); S = SS
    rr(d, (0, 0, w * S, h * S), 14 * S, (255, 255, 255))
    rr(d, (4 * S, 4 * S, w * S - 4 * S, h * S - 4 * S), 11 * S, (38, 92, 210))
    top = h * S * .32
    rr(d, (4 * S, 4 * S, w * S - 4 * S, top), 9 * S, (24, 40, 90))
    for k in range(4):
        x = 10 * S + k * (w * S - 20 * S) / 4
        d.polygon([(x, 4 * S), (x + 12 * S, 4 * S), (x + 4 * S, top), (x - 8 * S, top)], fill=(255, 255, 255))
    cx, cy, r = w * S * .52, h * S * .64, h * S * .2
    d.polygon([(cx - r * .8, cy - r), (cx - r * .8, cy + r), (cx + r, cy)], fill=(255, 255, 255))
    return finish(im, w, h)

def frame_square(size, done=False):
    """'Up next' booster frame: orange-brown rounded square, dark inside."""
    im = canvas(size, size); d = ImageDraw.Draw(im); S = SS; z = size * S
    rr(d, (0, 0, z, z), 30 * S, (150, 70, 20))
    rr(d, (5 * S, 5 * S, z - 5 * S, z - 5 * S), 26 * S, (238, 136, 50))
    rr(d, (5 * S, 5 * S, z - 5 * S, z * .5), 26 * S, (250, 166, 76))
    rr(d, (18 * S, 18 * S, z - 18 * S, z - 18 * S), 18 * S, (110, 46, 18))
    rr(d, (22 * S, 22 * S, z - 22 * S, z - 22 * S), 15 * S, (78, 34, 14))
    return finish(im, size, size)

def track(w, h, frac):
    """Thick progress track with orange frame, green fill (win screen 'Up next')."""
    im = canvas(w, h); d = ImageDraw.Draw(im); S = SS
    d.rectangle([0, 0, w * S, h * S], fill=(150, 70, 20))
    d.rectangle([0, 5 * S, w * S, h * S - 5 * S], fill=(232, 130, 46))
    d.rectangle([0, 12 * S, w * S, h * S - 12 * S], fill=(84, 36, 16))
    fw = w * S * frac
    d.rectangle([0, 12 * S, fw, h * S - 12 * S], fill=(96, 180, 40))
    d.rectangle([0, 12 * S, fw, h * S * .46], fill=(140, 220, 70))
    return finish(im, w, h)

def mult_bar(w, h):
    """Multiplier bar X2 X3 X5 X3 X2 in a cream frame (labels added in compose)."""
    cols = [(46, 180, 210), (252, 196, 52), (236, 66, 84), (252, 196, 52), (46, 180, 210)]
    widths = [.18, .2, .24, .2, .18]
    im = canvas(w, h); d = ImageDraw.Draw(im); S = SS
    rr(d, (0, 0, w * S, h * S), 26 * S, (214, 178, 130))
    rr(d, (4 * S, 4 * S, w * S - 4 * S, h * S - 4 * S), 23 * S, (255, 246, 226))
    inner = (16 * S, 14 * S, w * S - 16 * S, h * S - 14 * S)
    mask = Image.new("L", im.size, 0); ImageDraw.Draw(mask).rounded_rectangle(inner, 14 * S, fill=255)
    bars = Image.new("RGBA", im.size, (0, 0, 0, 0)); bd = ImageDraw.Draw(bars)
    x = inner[0]; iw = inner[2] - inner[0]
    for c, f in zip(cols, widths):
        bd.rectangle([x, inner[1], x + iw * f + 1, inner[3]], fill=c); x += iw * f
    im.paste(bars, (0, 0), mask)
    return finish(im, w, h)

def pointer(w, h):
    """Pink gem pointer for the multiplier bar."""
    im = canvas(w, h); d = ImageDraw.Draw(im); S = SS
    d.polygon([(0, h * S * .28), (w * S * .25, 0), (w * S * .75, 0), (w * S, h * S * .28), (w * S / 2, h * S)], fill=(200, 40, 120))
    d.polygon([(6 * S, h * S * .28), (w * S * .27, 5 * S), (w * S * .73, 5 * S), (w * S - 6 * S, h * S * .28), (w * S / 2, h * S - 8 * S)], fill=(250, 100, 180))
    d.polygon([(w * S * .3, 8 * S), (w * S * .7, 8 * S), (w * S * .62, h * S * .26), (w * S * .38, h * S * .26)], fill=(255, 170, 215))
    return finish(im, w, h)

def disc_locked(size):
    """Locked booster: blue-grey disc (padlock + 'Lv.5' pill added in compose)."""
    return disc(size, ring=(120, 150, 186), face=(150, 178, 210), line=(64, 84, 112))

def banner_strip(w, h):
    im = canvas(w, h); d = ImageDraw.Draw(im); S = SS
    d.rectangle([0, 0, w * S, h * S], fill=(92, 44, 22)); d.rectangle([0, 0, w * S, 6 * S], fill=(140, 72, 36))
    return finish(im, w, h)

# 9-slice borders (left, bottom, right, top) for Unity's Sprite Editor, in final px
BORDERS = {
    "panel.png": (64, 64, 64, 64), "well.png": (34, 34, 34, 34), "header_tab.png": (60, 30, 60, 40),
    "pill_hud.png": (31, 31, 31, 31),
    **{f"btn_{c}.png": (52, 34, 52, 40) for c in BUTTONS}, "sticker.png": (40, 40, 40, 40),
}

def main():
    os.makedirs(OUT, exist_ok=True)
    items = {
        "panel.png": panel(960, 900), "well.png": well(820, 220), "header_tab.png": header_tab(830, 190),
        "disc_booster.png": disc(156), "disc_small.png": disc(110), "pill_hud.png": pill(260, 64),
        "badge_red.png": badge(54), "badge_plus.png": plus_badge(54), "close.png": close_btn(84),
        "card_order.png": card(186, 132), "plate.png": plate(176, 74), "sticker.png": sticker(300, 84),
        "toggle_on.png": toggle_tile(150, True), "toggle_off.png": toggle_tile(150, False),
        "bar_combo.png": bar(250, 26, 0.62),
        "close_red.png": close_red(96), "btn_pause.png": pause_btn(118), "video_tag.png": video_tag(92, 76),
        "frame_square.png": frame_square(150), "track.png": track(1080, 76, 0.5), "mult_bar.png": mult_bar(820, 116),
        "pointer.png": pointer(74, 62), "disc_locked.png": disc_locked(156), "banner_strip.png": banner_strip(1080, 200),
    }
    for c in BUTTONS:
        items[f"btn_{c}.png"] = button(420, 160, c)
        items[f"btn_{c}_small.png"] = button(270, 160, c)
    for name, im in items.items():
        im.save(os.path.join(OUT, name), optimize=True)
    with open(os.path.join(OUT, "borders.json"), "w") as f: json.dump(BORDERS, f, indent=1)
    print("UI kit:", len(items), "sprites ->", os.path.relpath(OUT, ROOT))

if __name__ == "__main__":
    main()
