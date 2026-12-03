# Customer stage concepts (user 2026-12-04: "this part I really don't like at all", "I need better options ... better
# way to show things"; ref: a cooking game with big close-up customers, a visible queue and the order on the counter).
# Two options on the real level capture, both keep ONE order per tray, lined up with it:
#   A "Counter orders": big chest-up customers shoulder to shoulder; the ORDER sits on the plate in front of each one as
#     a faded skewer in a dashed ring (the plate fills in when served); queue + "people waiting" pill on the left.
#   B "Side bubbles" (dropped from the sheet: with big customers the bubbles cover the faces): same big customers; each order in a round speech bubble beside the head, alternating sides,
#     so faces stay clear; plates stay empty until served.
# Output: Docs/Mockups/V2-Customers-Concepts.png.  Usage: python -I Tools/ArtPipeline/compose_v2_customer_concepts.py
import os
from PIL import Image, ImageDraw, ImageFilter, ImageEnhance, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
P = lambda *a: os.path.join(ROOT, *a)
FONT = P("Assets", "GrillSort", "Fonts", "Fredoka-Bold.ttf")
CAP = Image.open(P("Build", "Shots", "v21_theme.png")).convert("RGBA")
COUNTER = 566
XS = (340, 540, 740)
ORDERS = ("eomuk", "tteok", "samgyeopsal")
UI = lambda n: Image.open(P("ArtSource", "V2", "ui", n)).convert("RGBA")

def person(who, sc):
    im = Image.open(P("ArtSource", "V2", "cut", "people2", who + ".png")).convert("RGBA")
    im = im.crop(im.getbbox()); return im.resize((round(im.width * sc), round(im.height * sc)), Image.LANCZOS)

def rim(im, rad=9, alpha=120):
    a = im.getchannel("A").filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.GaussianBlur(rad))
    g = Image.new("RGBA", im.size, (255, 240, 200, 0)); g.putalpha(a.point(lambda v: v * alpha // 255))
    o = Image.new("RGBA", im.size); o.alpha_composite(g); o.alpha_composite(im); return o

def skewer(food, length=190):
    """Horizontal order skewer: bamboo stick + 4 pieces."""
    st = Image.open(P("Assets", "GrillSort", "Art", "V2", "Board", "skewer_v2.png")).convert("RGBA").rotate(90, expand=True)
    st = st.resize((length, max(8, round(st.height * length / st.width))), Image.LANCZOS)
    piece = Image.open(P("Assets", "GrillSort", "Art", "V2", "Food", food + ".png")).convert("RGBA").resize((62, 62), Image.LANCZOS)
    out = Image.new("RGBA", (length, 70)); out.alpha_composite(st, (0, 35 - st.height // 2))
    for i in range(4): out.alpha_composite(piece, (round(length * .22) + i * 32, 4))
    return out

def backdrop():
    bg = Image.open(P("Assets", "GrillSort", "Art", "V2", "Backgrounds", "Korean", "background_v2.png")).convert("RGBA")
    return bg.resize((1280, 1920), Image.LANCZOS).crop((100, 0, 1180, COUNTER))

def hud(out):
    top = CAP.crop((0, 40, 1080, 135)); m = Image.new("L", top.size, 0); md = ImageDraw.Draw(m)
    md.rounded_rectangle([14, 6, 292, 90], 40, fill=255); md.rounded_rectangle([780, 6, 1052, 90], 40, fill=255)
    out.paste(top, (0, 40), m)
    d = ImageDraw.Draw(out)
    d.text((540, 78), "Level 7", font=ImageFont.truetype(FONT, 58), fill="white", anchor="mm", stroke_width=6, stroke_fill=(28, 12, 6))
    out.alpha_composite(UI("bar_combo_track.png").resize((260, 30)), (410, 112))

def queue(out, with_bubbles=True):
    d = ImageDraw.Draw(out)
    for who, cx, sc, food in (("rider", 70, .27, "galbi"), ("idol", 150, .3, "king_oyster")):
        q = ImageEnhance.Brightness(rim(person(who, sc), 6, 90)).enhance(.95)
        y = COUNTER + 40 - q.height; out.alpha_composite(q, (cx - q.width // 2, y))
        if with_bubbles:
            b = UI("card_order.png").resize((84, 60)); out.alpha_composite(b, (cx - 42, y - 58))
            out.alpha_composite(Image.open(P("Assets", "GrillSort", "Art", "V2", "Food", food + ".png")).convert("RGBA").resize((40, 40)), (cx - 20, y - 54))
    pill = UI("pill_hud.png").resize((140, 58)); out.alpha_composite(pill, (24, 146))
    for dx in (0, 22):
        d.ellipse([48 + dx, 156, 66 + dx, 174], fill="white"); d.pieslice([42 + dx, 172, 72 + dx, 200], 180, 360, fill="white")
    d.text((108, 175), "4", font=ImageFont.truetype(FONT, 38), fill="white", anchor="lm", stroke_width=4, stroke_fill=(28, 12, 6))

def crowd(out, sink=150):
    for who, cx, sc in (("builder", 330, .6), ("tourist", 752, .6), ("taekwondo", 540, .52)):
        im = rim(person(who, sc)); out.alpha_composite(im, (cx - im.width // 2, COUNTER + sink - im.height))

def option_a():
    out = CAP.copy(); out.paste(backdrop(), (0, 0))
    queue(out); crowd(out)
    out.alpha_composite(CAP.crop((0, COUNTER, 1080, 1920)), (0, COUNTER))
    d = ImageDraw.Draw(out)
    for x, f in zip(XS, ORDERS):          # order = ghost skewer on the plate + dashed ring
        for a in range(0, 360, 18):
            d.arc([x - 92, 566, x + 92, 630], a, a + 10, fill=(255, 255, 255), width=5)
        g = skewer(f, 176); g.putalpha(g.getchannel("A").point(lambda v: v * 150 // 255))
        out.alpha_composite(g, (x - 88, 562))
    # one served example: plate filled in colour, check + praise
    hud(out); return out

def option_b():
    out = CAP.copy(); out.paste(backdrop(), (0, 0))
    queue(out); crowd(out)
    out.alpha_composite(CAP.crop((0, COUNTER, 1080, 1920)), (0, COUNTER))
    for x, f, side in zip(XS, ORDERS, (-1, 1, 1)):
        b = UI("card_order.png").resize((170, 122))
        if side < 0: b = b.transpose(Image.FLIP_LEFT_RIGHT)
        bx, by = x + side * 72 - 85, 196
        out.alpha_composite(b, (bx, by))
        s = skewer(f, 150).rotate(18, expand=True, resample=Image.BICUBIC)
        out.alpha_composite(s, (bx + 85 - s.width // 2, by + 52 - s.height // 2))
    hud(out); return out

def main():
    now = CAP
    a, b = option_a(), option_b()
    W = 2 * 1080 + 60
    sheet = Image.new("RGBA", (W, 900), (40, 22, 14, 255))
    f = ImageFont.truetype(FONT, 56)
    sd = ImageDraw.Draw(sheet)
    for i, (im, t) in enumerate(((now, "Now"), (a, "New: big cast, queue, order on the plate"))):
        sheet.alpha_composite(im.crop((0, 0, 1080, 760)), (i * 1140, 120))
        sd.text((i * 1140 + 540, 60), t, font=f, fill=(255, 214, 90) if i else "white", anchor="mm")
    sheet.convert("RGB").save(P("Docs", "Mockups", "V2-Customers-Concepts.png"), optimize=True)
    a.crop((0, 0, 1080, 760)).save(P("Build", "Shots", "concept_a.png")); b.crop((0, 0, 1080, 760)).save(P("Build", "Shots", "concept_b.png"))
    print("ok")

main()
