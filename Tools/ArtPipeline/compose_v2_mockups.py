# Art direction v2 mockups (2026-12-04) for Aaron: level screen, win screen, popups, customer cast.
# Uses the cut Figma art (ArtSource/V2/cut/) and the code-drawn UI kit (ArtSource/V2/ui/, make_ui_v2.py).
# Layout = the real game's (1080x1920, vertical trays, food hanging from the top, 1 helper + customer trays).
# Output: Docs/Mockups/V2-*.png (new files). Usage (repo root):  python -I Tools/ArtPipeline/compose_v2_mockups.py
import os, math
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageEnhance

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
CUT = os.path.join(ROOT, "ArtSource", "V2", "cut")
UI = os.path.join(ROOT, "ArtSource", "V2", "ui")
BG = os.path.join(ROOT, "ArtSource", "V2", "sheets", "bg_korean_stall.png")
SKEWER = os.path.join(ROOT, "Assets", "GrillSort", "Art", "Board", "skewer_cartoon.png")
FONT = os.path.join(ROOT, "Assets", "GrillSort", "Fonts", "Fredoka-Bold.ttf")
OUT = os.path.join(ROOT, "Docs", "Mockups")
W, H = 1080, 1920
TRAY_X = [140, 340, 540, 740, 940]
TRAY_TOP, TRAY_H, TRAY_W = 742, 762, 182
SLOT_Y = [TRAY_TOP + 108 + i * 180 for i in range(4)]
BOOSTER_Y, BANNER_Y = 1610, 1720          # banner ad strip 1720-1920 on every screen (Skewer Jam)
PEOPLE = "people2"
PEOPLE_SCALE = 0.37
CARD_Y = 214
COUNTER_TOP, COUNTER_BOT = 565, 691
BROWN_OUT = (92, 40, 16)

_cache = {}
def L(group, name):
    key = (group, name)
    if key not in _cache:
        base = UI if group == "ui" else os.path.join(CUT, group)
        _cache[key] = Image.open(os.path.join(base, name + ".png")).convert("RGBA")
    return _cache[key]

def fit(im, w=None, h=None):
    s = (w / im.width) if w else (h / im.height)
    return im.resize((max(1, round(im.width * s)), max(1, round(im.height * s))), Image.LANCZOS)

def put(dst, im, cx, cy):
    dst.alpha_composite(im, (round(cx - im.width / 2), round(cy - im.height / 2)))

def nine(im, w, h, b):
    """9-slice scale (b = border px on every side)."""
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    sw, sh = im.size
    xs, dx = [0, b, sw - b, sw], [0, b, w - b, w]
    for i in range(3):
        for j in range(3):
            tile = im.crop((xs[i], xs[j] if False else [0, b, sh - b, sh][j], xs[i + 1], [0, b, sh - b, sh][j + 1]))
            tw, th = dx[i + 1] - dx[i], [0, b, h - b, h][j + 1] - [0, b, h - b, h][j]
            if tw > 0 and th > 0:
                out.alpha_composite(tile.resize((tw, th), Image.LANCZOS), (dx[i], [0, b, h - b, h][j]))
    return out

def vstretch(im, w, h, cap=0.2):
    """Scale to width w, then stretch only the middle band to reach height h (keeps frame ends round)."""
    im = fit(im, w=w)
    c = round(im.height * cap)
    top, mid, bot = im.crop((0, 0, w, c)), im.crop((0, c, w, im.height - c)), im.crop((0, im.height - c, w, im.height))
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    out.alpha_composite(top, (0, 0)); out.alpha_composite(mid.resize((w, h - 2 * c), Image.LANCZOS), (0, c))
    out.alpha_composite(bot, (0, h - c))
    return out

def shadow_of(im, alpha=0.55, blur=9, color=(30, 12, 0)):
    a = im.split()[3].point(lambda v: v * alpha)
    s = Image.new("RGBA", im.size, color + (0,)); s.putalpha(a)
    pad = blur * 3
    big = Image.new("RGBA", (im.width + 2 * pad, im.height + 2 * pad), (0, 0, 0, 0)); big.alpha_composite(s, (pad, pad))
    return big.filter(ImageFilter.GaussianBlur(blur))

def text(dst, s, cx, cy, size, fill=(255, 255, 255), stroke=0, sfill=BROWN_OUT, anchor="mm", ss=2):
    f = ImageFont.truetype(FONT, size * ss)
    tmp = Image.new("RGBA", (1, 1)); d = ImageDraw.Draw(tmp)
    x0, y0, x1, y1 = d.textbbox((0, 0), s, font=f, stroke_width=stroke * ss)
    im = Image.new("RGBA", (x1 - x0 + 8 * ss, y1 - y0 + 8 * ss), (0, 0, 0, 0))
    ImageDraw.Draw(im).text((4 * ss - x0, 4 * ss - y0), s, font=f, fill=fill, stroke_width=stroke * ss, stroke_fill=sfill)
    im = im.resize((im.width // ss, im.height // ss), Image.LANCZOS)
    if anchor == "lm": put(dst, im, cx + im.width / 2, cy)
    else: put(dst, im, cx, cy)
    return im.width

def glow(size, color, alpha=200):
    g = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    ImageDraw.Draw(g).ellipse([size * .2, size * .2, size * .8, size * .8], fill=color + (alpha,))
    return g.filter(ImageFilter.GaussianBlur(size * .14))

# ---------------- pieces ----------------
def background():
    bg = Image.open(BG).convert("RGBA")
    bg = fit(bg, h=H)
    x0 = (bg.width - W) // 2
    return bg.crop((x0, 0, x0 + W, H))

def mini_skewer(foods, length=168, piece=46, angle=-14):
    """Order skewer (horizontal stick through the pieces), drawn on its own canvas then tilted."""
    cw, ch = length + 40, piece + 30
    im = Image.new("RGBA", (cw * 2, ch * 2), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    y = ch
    d.rounded_rectangle([20, y - 5, cw * 2 - 20, y + 5], 5, fill=(176, 120, 60))
    d.rounded_rectangle([20, y - 5, cw * 2 - 20, y + 1], 4, fill=(222, 170, 98))
    step = (length * 2 - piece * 2) / max(1, len(foods) - 1)
    for i, fname in enumerate(foods):
        p = fit(L("food", fname), w=piece * 2 + 8)
        put(im, p, 40 + piece + i * step, y)
    im = im.resize((cw, ch), Image.LANCZOS)
    return im.rotate(angle, resample=Image.BICUBIC, expand=True)

def booster(dst, cx, cy, icon, count):
    put(dst, L("ui", "disc_booster"), cx, cy)
    ic = L("icons", icon); ic = fit(ic, w=96) if ic.width >= ic.height else fit(ic, h=96)
    put(dst, ic, cx, cy - 6)
    if count: put(dst, L("ui", "badge_red"), cx + 52, cy + 50); text(dst, str(count), cx + 52, cy + 48, 30, stroke=0)
    else: put(dst, L("ui", "badge_plus"), cx + 52, cy + 50)

def hud(dst, level=12, orders=(3, 12), coins="1,250", combo=3):
    # orders pill (left) with the clipboard-ish check icon: reuse star? use a cream disc + tray icon
    put(dst, L("ui", "pill_hud"), 172, 92)
    put(dst, fit(mini_skewer(["tteok"] * 3, length=70, piece=30, angle=-30), w=84), 66, 90)
    text(dst, f"{orders[0]}/{orders[1]}", 190, 92, 40, stroke=0)
    # level + combo bar (centre)
    text(dst, f"Level {level}", 540, 76, 50, stroke=5)
    put(dst, L("ui", "bar_combo"), 540, 124)
    text(dst, f"Combo x{combo}", 540, 123, 20, stroke=3, sfill=(40, 96, 16))
    # coin pill (right)
    put(dst, L("ui", "pill_hud"), 908, 92)
    put(dst, fit(L("icons", "coin"), w=74), 800, 90)
    text(dst, coins, 925, 92, 40)

def tray(dst, cx, kind, foods, done=False):
    t = {"grill": "tray_grill", "helper": "tray_helper"}[kind]
    im = vstretch(L("board", t), TRAY_W, TRAY_H)
    sh = shadow_of(im, .45, 12)
    put(dst, sh, cx + 6, TRAY_TOP + TRAY_H / 2 + 14)
    if done:
        g = glow(520, (255, 196, 70), 230); g = g.resize((420, 1180), Image.LANCZOS); put(dst, g, cx, TRAY_TOP + TRAY_H / 2)
    put(dst, im, cx, TRAY_TOP + TRAY_H / 2)
    # skewer stick hanging from the top
    sk = Image.open(SKEWER).convert("RGBA"); sk = sk.resize((26, TRAY_H - 70), Image.LANCZOS)
    put(dst, sk, cx, TRAY_TOP + (TRAY_H - 70) / 2 + 20)
    if done:  # cook show still: flames rising behind the pieces
        fl = fit(L("props", "flame_strip"), w=168)
        for y in SLOT_Y:
            put(dst, fl, cx, y + 58)
    for i, f in enumerate(foods):
        p = L("food", f); p = fit(p, w=144) if p.width >= p.height else fit(p, h=134)
        s = shadow_of(p, .6, 8); put(dst, s, cx + 6, SLOT_Y[i] + 14)
        put(dst, p, cx, SLOT_Y[i])

def person(who, scale=PEOPLE_SCALE):
    im = L(PEOPLE, who)
    return im.resize((round(im.width * scale), round(im.height * scale)), Image.LANCZOS)

def customer(dst, cx, who, order, happy=False, served_card=False):
    p = person(who)
    put(dst, p, cx, COUNTER_TOP + 74 - p.height / 2)
    return CARD_Y

def order_card(dst, cx, order):
    put(dst, L("ui", "card_order"), cx, CARD_Y)
    put(dst, mini_skewer([order] * 4, length=138, piece=40), cx, CARD_Y - 10)

def banner(dst):
    """Bottom banner ad (adaptive banner area, Skewer Jam keeps it on every screen) with the remove-ads x."""
    dst.alpha_composite(L("ui", "banner_strip"), (0, BANNER_Y))
    ad = Image.new("RGBA", (900, 140), (0, 0, 0, 0)); d = ImageDraw.Draw(ad)
    d.rounded_rectangle([0, 0, 899, 139], 10, fill=(236, 240, 246)); d.rounded_rectangle([0, 0, 899, 139], 10, outline=(196, 204, 216), width=3)
    put(dst, ad, W / 2, BANNER_Y + 106)
    text(dst, "Banner ad", W / 2 - 60, BANNER_Y + 92, 40, fill=(120, 130, 146))
    text(dst, "320x50 adaptive", W / 2 - 60, BANNER_Y + 134, 26, fill=(150, 160, 176))
    tag = Image.new("RGBA", (70, 40), (0, 0, 0, 0)); ImageDraw.Draw(tag).rounded_rectangle([0, 0, 69, 39], 8, fill=(250, 196, 40))
    put(dst, tag, W / 2 + 330, BANNER_Y + 106); text(dst, "AD", W / 2 + 330, BANNER_Y + 104, 26, fill=(90, 60, 10))
    x = Image.new("RGBA", (46, 46), (0, 0, 0, 0)); xd = ImageDraw.Draw(x)
    xd.rounded_rectangle([0, 0, 45, 45], 8, fill=(220, 40, 40)); xd.line([(13, 13), (33, 33)], fill="white", width=6); xd.line([(33, 13), (13, 33)], fill="white", width=6)
    put(dst, x, W - 60, BANNER_Y - 6)

def counter_front(dst, bgimg):
    band = bgimg.crop((0, COUNTER_TOP, W, COUNTER_BOT))
    dst.alpha_composite(band, (0, COUNTER_TOP))

# ---------------- screens ----------------
def level_screen(cook=True):
    bgimg = background()
    im = bgimg.copy()
    hud(im)
    cast = [("idol", "tteok"), ("rider", "dakkochi"), ("builder", "samgyeopsal"), ("critic", "eomuk")]
    for (who, order), cx in zip(cast, TRAY_X[1:]):
        customer(im, cx, who, order)
    counter_front(im, bgimg)
    for cx in TRAY_X[1:]:
        put(im, L("ui", "plate"), cx, COUNTER_TOP + 34)
    for (who, order), cx in zip(cast, TRAY_X[1:]):
        order_card(im, cx, order)
    trays = [("helper", ["green_chili"], False),
             ("grill", ["tteok", "tteok", "samgyeopsal"], False),
             ("grill", ["dakkochi"] * 4, True) if cook else ("grill", [], False),
             ("grill", ["samgyeopsal", "eomuk", "green_chili", "tteok"], False),
             ("grill", ["eomuk", "eomuk", "samgyeopsal"], False)]
    for (kind, foods, done), cx in zip(trays, TRAY_X):
        tray(im, cx, kind, foods, done)
    if cook: cook_still(im)
    # boosters + pause (bottom-right, Skewer Jam) + banner ad
    for cx, (ic, n) in zip([128, 318, 508, 698], [("undo", 3), ("hint", 2), ("shuffle", 0), ("add_tray", 1)]):
        booster(im, cx, BOOSTER_Y, ic, n)
    put(im, L("ui", "btn_pause"), 940, BOOSTER_Y)
    banner(im)
    return im

def cook_still(im):
    # cook show props on the finished tray: fan + Sizzling!
    fan = fit(L("props", "fan"), w=120).rotate(18, resample=Image.BICUBIC, expand=True)
    put(im, fan, TRAY_X[2] + 96, SLOT_Y[2] + 40)
    text(im, "Sizzling!", TRAY_X[2], SLOT_Y[1] + 100, 54, fill=(255, 214, 64), stroke=6, sfill=(120, 48, 12))
    # praise sticker on the order being served
    put(im, fit(L("ui", "sticker"), w=210), TRAY_X[2], CARD_Y + 12); text(im, "NICE!", TRAY_X[2], CARD_Y + 8, 36, stroke=4, sfill=(70, 30, 120))
    for i, dx in enumerate((-50, 0, 50)):
        put(im, fit(L("icons", "star"), w=36 if i != 1 else 46), TRAY_X[2] + dx, CARD_Y - 24 - (6 if i == 1 else 0))

def ad_tag(dst, cx, cy):
    tag = Image.new("RGBA", (84, 46), (0, 0, 0, 0)); d = ImageDraw.Draw(tag)
    d.rounded_rectangle([0, 0, 83, 45], 14, fill=(255, 255, 255)); d.rounded_rectangle([3, 3, 80, 42], 12, fill=(120, 60, 200))
    put(dst, tag, cx, cy); text(dst, "AD", cx, cy - 1, 26)

def dim(im, a=0.62, blur=3):
    base = im.filter(ImageFilter.GaussianBlur(blur)) if blur else im
    return Image.alpha_composite(base, Image.new("RGBA", im.size, (20, 8, 4, int(255 * a))))

def popup(dst, title, body_h, top=None):
    pw = 960
    top = top if top is not None else (BANNER_Y - body_h) // 2 + 40
    panel = nine(L("ui", "panel"), pw, body_h, 64)
    put(dst, panel, W / 2, top + body_h / 2)
    tab = L("ui", "header_tab"); put(dst, tab, W / 2, top - 20)
    text(dst, title, W / 2, top - 8, 64, fill=(168, 78, 36))
    put(dst, L("ui", "close_red"), W / 2 + 420, top - 70)
    return top

def btn(dst, color, cx, cy, label, w=420, size=60, small=False):
    b = L("ui", f"btn_{color}_small" if small else f"btn_{color}")
    if w not in (420, 270): b = nine(b, w, 160, 60)
    put(dst, b, cx, cy)
    outl = {"green": (40, 104, 20), "red": (140, 30, 28), "blue": (24, 82, 150), "gold": (150, 84, 14), "grey": (90, 94, 104), "orange": (150, 66, 8)}[color]
    if label: text(dst, label, cx, cy - 8, size, stroke=5, sfill=outl)

def toggle_glyph(dst, cx, cy, kind):
    g = Image.new("RGBA", (200, 200), (0, 0, 0, 0)); d = ImageDraw.Draw(g)
    white = (255, 255, 255)
    if kind == "sound":
        d.rectangle([40, 78, 70, 122], fill=white); d.polygon([(70, 78), (110, 46), (110, 154), (70, 122)], fill=white)
        for r in (30, 52):
            d.arc([110 - r, 100 - r, 110 + r, 100 + r], -45, 45, fill=white, width=13)
    elif kind == "music":
        d.ellipse([46, 116, 92, 156], fill=white); d.ellipse([112, 100, 158, 140], fill=white)
        d.rectangle([80, 50, 92, 138], fill=white); d.rectangle([146, 34, 158, 122], fill=white)
        d.polygon([(80, 50), (158, 34), (158, 58), (80, 74)], fill=white)
    else:  # vibration
        d.rounded_rectangle([70, 38, 130, 162], 14, outline=white, width=12)
        for x in (40, 160):
            d.line([(x, 70), (x, 130)], fill=white, width=11)
    g = g.resize((100, 100), Image.LANCZOS); put(dst, g, cx, cy - 8)

def gradient_text(dst, s, cx, cy, size, top=(255, 238, 84), bot=(255, 146, 18), stroke=9, sfill=(206, 90, 8), shadow=(140, 50, 0)):
    """Big bubbly title (Skewer Jam 'Level Completed!'): vertical yellow->orange fill, orange outline, 3D drop."""
    ss = 2; f = ImageFont.truetype(FONT, size * ss)
    d0 = ImageDraw.Draw(Image.new("RGBA", (1, 1)))
    x0, y0, x1, y1 = d0.textbbox((0, 0), s, font=f, stroke_width=stroke * ss)
    w, h = x1 - x0 + 40, y1 - y0 + 60
    def layer(fill, st, sf, dy=0):
        im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        ImageDraw.Draw(im).text((20 - x0, 20 - y0 + dy), s, font=f, fill=fill, stroke_width=st, stroke_fill=sf)
        return im
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    out.alpha_composite(layer(shadow, stroke * ss, shadow, dy=10 * ss))
    out.alpha_composite(layer(sfill, stroke * ss, sfill))
    mask = layer((255, 255, 255), 0, None).split()[3]
    grad = Image.new("RGBA", (w, h))
    gd = ImageDraw.Draw(grad)
    for y in range(h):
        t = min(1, max(0, (y - 20) / max(1, (y1 - y0))))
        gd.line([(0, y), (w, y)], fill=tuple(int(top[k] + (bot[k] - top[k]) * t) for k in range(3)) + (255,))
    out.paste(grad, (0, 0), mask)
    out = out.resize((w // ss, h // ss), Image.LANCZOS)
    put(dst, out, cx, cy)

def booster_unlocked(dst):
    top = popup(dst, "Booster Unlocked", 760)
    put(dst, nine(L("ui", "well"), 820, 480, 34), W / 2, top + 290)
    gradient_text(dst, "Shuffle", W / 2, top + 130, 74, top=(255, 240, 110), bot=(250, 200, 40), stroke=6, sfill=(150, 80, 20), shadow=(150, 80, 20))
    put(dst, glow(520, (255, 236, 160), 230), W / 2, top + 300)
    put(dst, fit(L("icons", "shuffle"), w=220), W / 2, top + 300)
    for dx, dy, f in ((-250, 280, "tteok"), (250, 260, "eomuk"), (-190, 380, "dakkochi"), (200, 380, "samgyeopsal")):
        put(dst, fit(L("food", f), w=96), W / 2 + dx, top + dy)
    text(dst, "Mix up all the food", W / 2, top + 470, 44, fill=(140, 80, 44))
    btn(dst, "green", W / 2, top + 640, "Claim", size=64)

def popups_screen():
    base = dim(level_screen(cook=False))
    shots = []
    a = base.copy()
    top = popup(a, "Settings", 720)
    put(a, nine(L("ui", "well"), 820, 230, 34), W / 2, top + 190)
    for cx, k in zip((350, 540, 730), ("sound", "music", "vibration")):
        put(a, L("ui", "toggle_on"), cx, top + 190); toggle_glyph(a, cx, top + 190, k)
    btn(a, "blue", W / 2, top + 400, "Restore Purchases", w=700, size=50)
    btn(a, "red", 290, top + 590, "Home", small=True, w=270, size=54)
    btn(a, "green", 700, top + 590, "Resume", size=58)
    shots.append(a)
    b = base.copy()
    top = popup(b, "You're Stuck!", 740)
    text(b, "These orders can't all be filled now.", W / 2, top + 100, 36, fill=(140, 80, 44))
    text(b, "Use a booster to keep going!", W / 2, top + 148, 36, fill=(140, 80, 44))
    put(b, nine(L("ui", "well"), 820, 250, 34), W / 2, top + 330)
    for cx, (ic, n) in zip((350, 540, 730), [("undo", 0), ("shuffle", 2), ("add_tray", 0)]):
        booster(b, cx, top + 322, ic, n)
    btn(b, "green", 700, top + 592, "Play On", w=420, size=58); put(b, L("ui", "video_tag"), 700 - 186, top + 528)
    btn(b, "red", 290, top + 592, "Retry", small=True, w=270, size=54)
    shots.append(b)
    c = base.copy(); booster_unlocked(c); shots.append(c)
    e = base.copy()
    top = popup(e, "Level 20", 900)
    put(e, L("ui", "sticker"), W / 2, top + 96); text(e, "HARD LEVEL", W / 2, top + 91, 40, stroke=4, sfill=(70, 30, 120))
    put(e, nine(L("ui", "well"), 820, 260, 34), W / 2, top + 300)
    text(e, "Serve 12 orders", W / 2, top + 210, 42, fill=(140, 70, 30))
    strip = Image.new("RGBA", (800, 170), (0, 0, 0, 0))
    for i, who in enumerate(["critic", "taekwondo", "tourist", "gamer", "office", "chef"]):
        p = person(who, 0.17); put(strip, p, 70 + i * 132, 170 - p.height / 2 + 20)
    put(e, strip, W / 2, top + 330)
    text(e, "Select Booster:", W / 2, top + 480, 44, fill=(140, 70, 30))
    for cx, ic in ((440, "hint"), (640, "shuffle")):
        put(e, nine(L("ui", "btn_gold_small"), 150, 150, 52), cx, top + 580)
        put(e, fit(L("icons", ic), h=92), cx, top + 572)
        put(e, L("ui", "badge_red"), cx + 52, top + 630); text(e, "3", cx + 52, top + 628, 30)
    btn(e, "green", W / 2, top + 772, "Play", w=420, size=64)
    shots.append(e)
    out = Image.new("RGBA", (W * 4 + 120, H), (255, 255, 255, 255))
    for i, sc in enumerate(shots): out.alpha_composite(sc, (i * (W + 40), 0))
    return out

def coin_pile():
    pile = Image.new("RGBA", (520, 360), (0, 0, 0, 0))
    put(pile, glow(520, (255, 214, 90), 150).resize((520, 360)), 260, 180)
    for dx, dy, w in ((-110, 70, 140), (110, 70, 140), (-60, 10, 140), (60, 14, 140), (0, 80, 150), (-20, -40, 140), (30, 40, 170)):
        c = fit(L("icons", "coin"), w=w); put(pile, c.resize((c.width, int(c.height * 0.86)), Image.LANCZOS), 260 + dx, 180 + dy)
    return pile

def win_screen():
    """Skewer Jam win: dimmed level, big gradient title, 'Up next' booster track, coin pile, X2-X5 bar, 2 buttons."""
    im = dim(level_screen(cook=False), a=0.80, blur=0)
    gradient_text(im, "Level", W / 2, 250, 150)
    gradient_text(im, "Completed!", W / 2, 400, 150)
    text(im, "Up next", W / 2, 560, 46, stroke=4, sfill=(60, 30, 10))
    im.alpha_composite(L("ui", "track"), (0, 612))
    text(im, "1/2", W / 2, 648, 42, stroke=4, sfill=(40, 96, 16))
    for cx, icon, done in ((200, "add_tray", True), (880, "hint", False)):
        put(im, L("ui", "frame_square"), cx, 650)
        put(im, fit(L("icons", icon), w=96), cx, 646)
        if done:
            ck = Image.new("RGBA", (90, 80), (0, 0, 0, 0)); d = ImageDraw.Draw(ck)
            d.line([(10, 44), (34, 68), (82, 14)], fill=(30, 110, 20), width=22); d.line([(10, 40), (34, 64), (82, 10)], fill=(110, 220, 60), width=14)
            put(im, ck, cx + 40, 690)
    for k in range(14):  # sparkles
        x, y = 300 + (k * 97) % 480, 820 + (k * 53) % 260
        r = 3 + k % 4; ImageDraw.Draw(im).ellipse([x - r, y - r, x + r, y + r], fill=(255, 245, 200, 220))
    put(im, coin_pile(), W / 2, 960)
    text(im, "50", W / 2, 1110, 70, stroke=6, sfill=(34, 70, 170))
    put(im, L("ui", "mult_bar"), W / 2, 1245)
    xs = [W / 2 - 410 + 16 + (820 - 32) * f for f in (.09, .28, .5, .72, .91)]
    for x, lab in zip(xs, ("X2", "X3", "X5", "X3", "X2")):
        text(im, lab, x, 1243, 54, stroke=5, sfill=(40, 40, 70))
    put(im, L("ui", "pointer"), W / 2, 1172)
    # buttons
    btn(im, "green", 300, 1440, "", w=420)
    text(im, "Completed", 300, 1396, 36, stroke=4, sfill=(40, 104, 20))
    put(im, fit(L("icons", "coin"), w=72), 250, 1452); text(im, "10", 330, 1450, 58, stroke=5, sfill=(40, 104, 20))
    btn(im, "orange", 780, 1440, "", w=420)
    text(im, "Claim", 780, 1396, 36, stroke=4, sfill=(150, 66, 8))
    put(im, fit(L("icons", "coin"), w=72), 730, 1452); text(im, "50", 810, 1450, 58, stroke=5, sfill=(150, 66, 8))
    put(im, L("ui", "video_tag"), 600, 1370)
    banner(im)
    return im

def cast_sheet():
    names = ["rider", "idol", "ajumma", "office", "student", "grandpa", "critic", "builder", "taekwondo", "tourist", "firefighter", "jogger", "gamer", "chef"]
    per_row = 7; cw, ch = 300, 520
    im = Image.new("RGBA", (cw * per_row + 40, ch * 2 + 150), (255, 244, 226, 255))
    text(im, "Customer cast v2 (14): 2D painted, waist-up, own pose + prop, one main colour each", im.width / 2, 50, 40, fill=(140, 70, 30))
    for i, n in enumerate(names):
        x = 20 + (i % per_row) * cw + cw / 2; y = 110 + (i // per_row) * ch
        p = person(n, 0.5)
        put(im, p, x, y + 470 - p.height / 2)
        text(im, n, x, y + 500, 32, fill=(120, 60, 30))
    return im

def main():
    os.makedirs(OUT, exist_ok=True)
    for name, fn in (("V2-Level.png", level_screen), ("V2-WinScreen.png", win_screen), ("V2-Popups.png", popups_screen), ("V2-Customers.png", cast_sheet)):
        img = fn().convert("RGB")
        img.save(os.path.join(OUT, name), optimize=True)
        print("  ", name, img.size)

if __name__ == "__main__":
    main()
