# Mockup (2026-12-04, user: customers look "too basic" next to Cooking-game refs that "create excitement"):
# the same level with a livelier customer stage. Ideas (no copying, our own core kept: one customer per tray):
#   1. bright open sky + blurred Korean street behind the stall (reuses the calm loading key art, zero credits)
#   2. bigger customers (scale .37 -> .46), heads up to their order cards, a soft light rim so they pop off the scene
#   3. the order QUEUE made visible: the next customers wait at the side, smaller, with mini order bubbles,
#      and a "people waiting" pill (our Board already has the queue; today it is invisible)
# Output: Docs/Mockups/V2-Customers-Stage.png (before | after). Usage: python -I Tools/ArtPipeline/compose_v2_customer_stage.py
import os
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageEnhance

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
P = lambda *a: os.path.join(ROOT, *a)
FONT = P("Assets", "GrillSort", "Fonts", "Fredoka-Bold.ttf")
COUNTER = 566                      # counter top in the 1080x1920 capture
now = Image.open(P("Build", "Shots", "v21_level.png")).convert("RGBA")

def person(who, scale):
    im = Image.open(P("ArtSource", "V2", "cut", "people2", who + ".png")).convert("RGBA")
    im = im.crop(im.getbbox())
    return im.resize((round(im.width * scale), round(im.height * scale)), Image.LANCZOS)

def rim(im, rad=10, alpha=110):
    """Soft warm light around a figure so it separates from the busy street."""
    a = im.getchannel("A").filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(rad))
    g = Image.new("RGBA", im.size, (255, 244, 214, 0)); g.putalpha(a.point(lambda v: v * alpha // 255))
    pad = Image.new("RGBA", im.size, (0, 0, 0, 0)); pad.alpha_composite(g); pad.alpha_composite(im); return pad

CARD = Image.open(P("ArtSource", "V2", "ui", "card_order.png")).convert("RGBA")

def cut_card(cx):
    """The order card of the customer at x=cx in the capture, cut out with the card_order shape (no wall behind)."""
    reg = now.crop((cx - 120, 120, cx + 120, 320)).convert("RGB")
    px = reg.load(); xs, ys = [], []
    for y in range(reg.height):
        for x in range(reg.width):
            r, g, b = px[x, y]
            if r > 236 and g > 226 and b > 206: xs.append(x); ys.append(y)
    x0, x1, y0, y1 = min(xs), max(xs) + 1, min(ys), max(ys) + 1
    ch = round((x1 - x0) * CARD.height / CARD.width)          # card art incl. its tail, at the bubble's width
    c = now.crop((cx - 120 + x0, 120 + y0, cx - 120 + x1, 120 + y0 + ch))
    c.putalpha(CARD.getchannel("A").resize(c.size, Image.LANCZOS)); return c

def main():
    out = now.copy()
    # 1. backdrop: the calm key art (sky, lanterns, bunting, blurred stalls), cover-fit, a touch softer
    k = Image.open(P("ArtSource", "V2", "sheets", "loading_keyart_korean_calm.png")).convert("RGBA")
    k = k.resize((1080, round(k.height * 1080 / k.width)), Image.LANCZOS)
    back = k.crop((0, 470, 1080, 470 + COUNTER)).filter(ImageFilter.GaussianBlur(2.5))
    back = ImageEnhance.Brightness(back).enhance(1.04)
    out.paste(back, (0, 0))
    # stall frame: orange scalloped tarp on top + two wooden posts, so we are still IN the stall looking out
    d = ImageDraw.Draw(out)
    d.rectangle([0, 0, 1080, 46], fill=(232, 96, 34))
    for i in range(12):
        x = i * 96 - 6
        d.ellipse([x, 10, x + 96, 82], fill=(232, 96, 34))
        d.arc([x, 10, x + 96, 82], 0, 180, fill=(196, 70, 24), width=5)
    for x0 in (0, 1080 - 34):
        d.rectangle([x0, 40, x0 + 34, COUNTER], fill=(150, 84, 44)); d.rectangle([x0 + 4, 40, x0 + 10, COUNTER], fill=(184, 112, 64))
    # 3. queue at the side: next two customers, smaller and a step back, each with a mini order bubble
    card = now.crop((245, 150, 435, 290))                  # an order card from the capture (bubble + skewer)
    cards = [cut_card(340 + i * 200) for i in range(3)]
    for who, cx, sc, ci in (("rider", 86, .28, 1), ("idol", 168, .31, 2)):
        q = rim(person(who, sc), 6, 80)
        q = ImageEnhance.Brightness(q).enhance(.93)
        out.alpha_composite(q, (cx - q.width // 2, COUNTER + 30 - q.height))
        mini = cards[ci].resize((92, round(92 * cards[ci].height / cards[ci].width)), Image.LANCZOS)
        out.alpha_composite(mini, (cx - 46, COUNTER + 30 - q.height - 74))
    # 2. the row: bigger customers with a light rim, bottoms behind the counter
    for who, cx in (("builder", 340), ("taekwondo", 540), ("tourist", 740)):
        sc = .42 if who == "taekwondo" else .47
        im = rim(person(who, sc))
        out.alpha_composite(im, (cx - im.width // 2, COUNTER + 92 - im.height))
    # order cards back on top, a little higher; "people waiting" pill under the orders pill
    for i, c in enumerate(cards):
        c = c.resize((150, round(150 * c.height / c.width)), Image.LANCZOS)
        out.alpha_composite(c, (340 + i * 200 - 75, 136))
    out.alpha_composite(now.crop((0, 0, 1080, 140)), (0, 0)) if False else None
    hud = now.crop((0, 40, 1080, 140)); hud_a = hud.copy()
    # keep only the HUD pills/text (they sit on the tarp): paste the original top band rows 40..140 where they are dark/white
    out.alpha_composite(Image.open(P("ArtSource", "V2", "ui", "pill_hud.png")).convert("RGBA").resize((150, 60)), (30, 300 - 160))
    f = ImageFont.truetype(FONT, 36)
    d = ImageDraw.Draw(out)
    d.text((62, 146), "\u263A", font=f, fill=(255, 255, 255)) if False else None
    for dx in (0, 22):          # two little heads = "people waiting"
        d.ellipse([52 + dx, 152, 72 + dx, 172], fill=(255, 255, 255)); d.pieslice([46 + dx, 170, 78 + dx, 200], 180, 360, fill=(255, 255, 255))
    d.text((112, 147), "4", font=f, fill=(255, 255, 255), stroke_width=4, stroke_fill=(28, 12, 6))
    # counter and everything below it from the capture, on top (customers stand behind the counter)
    out.alpha_composite(now.crop((0, COUNTER, 1080, 1920)), (0, COUNTER))
    # HUD from the capture: pills + level text, over the new tarp
    top = now.crop((0, 40, 1080, 135))
    mask = Image.new("L", top.size, 0)
    md = ImageDraw.Draw(mask)
    md.rounded_rectangle([14, 6, 292, 90], 40, fill=255); md.rounded_rectangle([780, 6, 1052, 90], 40, fill=255)
    out.paste(top, (0, 40), mask)
    d = ImageDraw.Draw(out)
    d.text((540, 78), "Level 7", font=ImageFont.truetype(FONT, 58), fill=(255, 255, 255), anchor="mm", stroke_width=6, stroke_fill=(28, 12, 6))
    out.alpha_composite(Image.open(P("ArtSource", "V2", "ui", "bar_combo_track.png")).convert("RGBA").resize((260, 30)), (410, 112))
    # before | after
    W = 1080 * 2 + 60
    sheet = Image.new("RGBA", (W, 1920 + 130), (40, 22, 14, 255))
    sheet.alpha_composite(now, (0, 130)); sheet.alpha_composite(out, (1140, 130))
    sd = ImageDraw.Draw(sheet); f2 = ImageFont.truetype(FONT, 64)
    sd.text((540, 64), "Now", font=f2, fill=(255, 255, 255), anchor="mm")
    sd.text((1680, 64), "New: open street, bigger cast, visible queue", font=f2, fill=(255, 214, 90), anchor="mm")
    os.makedirs(P("Docs", "Mockups"), exist_ok=True)
    sheet.convert("RGB").save(P("Docs", "Mockups", "V2-Customers-Stage.png"), optimize=True)
    out.convert("RGB").save(P("Build", "Shots", "customers_stage_after.png"))
    print("ok")

main()
