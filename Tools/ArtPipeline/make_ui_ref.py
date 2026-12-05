"""Popup kit in the user's reference style, palette 1 "Reference Blue" (user 2026-12-05: "implement 1 for all popups").
Same file names and sizes as the v2 kit (make_ui_v2.py), so the scene builder only has to look here first.
Drawn with the mockup helpers of make_popup_mockups_v2.py at K x and scaled down.
Out: Assets/GrillSort/Art/V2/UI_Ref/*.png + borders.json (left, bottom, right, top)."""
import os, sys, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import make_popup_mockups_v2 as m
import toggle_icons
from PIL import Image, ImageDraw, ImageFilter, ImageChops

K, S, hx = m.K, m.S, m.hx
OUT = os.path.join(m.ROOT, "Assets", "GrillSort", "Art", "V2", "UI_Ref")
P = m.PALETTES["Reference Blue"]
BORDERS = {}

def canvas(w, h): return Image.new("RGBA", (w * K, h * K), (0, 0, 0, 0))

def save(im, name, w, h, borders=None):
    im = im.resize((w, h), Image.LANCZOS); im.save(os.path.join(OUT, name), optimize=True)
    if borders: BORDERS[name] = list(borders)
    print(name, im.size)

def soft_ring(im, box, r, col, alpha, width, blur):
    """A soft inner ring in one colour: only its alpha is blurred (blurring RGBA would pull in black)."""
    a = Image.new("L", im.size, 0)
    ImageDraw.Draw(a).rounded_rectangle(S(*box), radius=r * K, outline=alpha, width=width * K)
    a = ImageChops.multiply(a.filter(ImageFilter.GaussianBlur(blur * K)), m.rr_mask(im.size, box, r))
    layer = Image.new("RGBA", im.size, col + (255,)); layer.putalpha(a); im.alpha_composite(layer)

def panel():
    """Reference panel: very round corners, a thick cream rim with a thin tan outline, a darker blue ring, blue face."""
    w, h = 960, 900; im = canvas(w, h); d = ImageDraw.Draw(im)
    d.rounded_rectangle(S(4, 4, w - 4, h - 4), radius=130 * K, fill=m.RIM_LINE)          # tan outline
    d.rounded_rectangle(S(9, 9, w - 9, h - 9), radius=125 * K, fill=m.RIM)              # cream rim
    ib = (38, 38, w - 38, h - 38)
    d.rounded_rectangle(S(*ib), radius=98 * K, fill=P["panelEdge"])                      # darker ring
    mk = m.rr_mask(im.size, (ib[0] + 8, ib[1] + 6, ib[2] - 8, ib[3] - 12), 92)
    m.put(im, m.vgrad(im.size, ib, tuple(min(255, c + 14) for c in P["panel"]), P["panel"]), mk)
    save(im, "panel.png", w, h, (150, 150, 150, 150))

def header_tab():
    w, h = 830, 190
    save(ref_shape(w, h, (14, 12, w - 14, 162), 36, REF["tab"]), "header_tab.png", w, h, (70, 50, 70, 50))

def clip():
    im = canvas(150, 175); m.clip(im, 20, 10)
    im = im.crop(im.getbbox()); w, h = im.width // K, im.height // K
    save(im, "clip.png", w, h)

def close_red():
    """Red round close like the reference: same gradient recipe, a cream X with a dark red outline."""
    im = ref_shape(124, 124, (14, 10, 110, 106), 48, REF["close"], ellipse=True)
    d = ImageDraw.Draw(im); cx, cy = 62, 57
    for w, col in ((26, hx("88453D")), (16, hx("FFF8E6"))):
        for a, b in (((-17, -17), (17, 17)), ((17, -17), (-17, 17))):
            d.line(S(cx + a[0], cy + a[1], cx + b[0], cy + b[1]), fill=col, width=w * K)
        for q in ((-17, -17), (17, 17), (17, -17), (-17, 17)):
            d.ellipse(S(cx + q[0] - w / 2, cy + q[1] - w / 2, cx + q[0] + w / 2, cy + q[1] + w / 2), fill=col)
    save(im, "close_red.png", 124, 124)

def well():
    """Reference well: flat cream with a thin tan edge and a faint soft ring inside; no dark band on top."""
    w, h = 820, 220; im = canvas(w, h); x0, y0, x1, y1 = 8, 8, w - 8, h - 8; r = 42
    d = ImageDraw.Draw(im)
    d.rounded_rectangle(S(x0 - 4, y0 - 4, x1 + 4, y1 + 4), radius=(r + 4) * K, fill=hx("E2D1B6"))
    d.rounded_rectangle(S(x0, y0, x1, y1), radius=r * K, fill=hx("F8F1E2"))
    soft_ring(im, (x0, y0, x1, y1), r, hx("EADCC2"), 220, 7, 4)
    save(im, "well.png", w, h, (56, 56, 56, 56))


# ---- 2026-12-05 (user: "why do the buttons have weird effects ... just copy the reference"). Measured on the reference
# screenshot: NO white gloss blob. One smooth vertical gradient (light top -> darker bottom), a thin brighter line just
# inside the top edge, softly darker sides, a darker band along the bottom edge, a thin dark outline, a faint shadow.
# Colours sampled from the reference (green Home, yellow Retry, orange tab, red close); the others follow the same recipe.
REF = {  # top, bottom, top line, bottom band, outline
    "green": (hx("7EF410"), hx("22B300"), hx("9AF83A"), hx("018A02"), hx("0E6A22")),
    "gold": (hx("FFE52A"), hx("EE9204"), hx("FFF07A"), hx("D07400"), hx("8E5A1E")),
    "red": (hx("FF6E62"), hx("D2261C"), hx("FF9A92"), hx("A40E08"), hx("6E1410")),
    "orange": (hx("FFC64C"), hx("F07C12"), hx("FFDC8E"), hx("C85C08"), hx("84400E")),
    "blue": (hx("5ADAFF"), hx("0A7CF2"), hx("A0ECFF"), hx("0558C8"), hx("1A4C8A")),
    "grey": (hx("E6EAF0"), hx("A8B0BC"), hx("FFFFFF"), hx("858E9A"), hx("5A626E")),
    "slate": (hx("A4B2C6"), hx("66748A"), hx("C6D2E2"), hx("4C586C"), hx("343C48")),
    "tab": (hx("FFE45A"), hx("FCA832"), hx("FFEE8E"), hx("E27A24"), hx("B0581A")),
    "close": (hx("FF706A"), hx("BC1E16"), hx("FF9C94"), hx("A00C06"), hx("5E1210")),
}

def ref_shape(w, h, box, r, cols, ellipse=False, shadow=.22):
    """One reference-style shape on a w x h canvas (1x units), returned at K x."""
    top, bot, line, band, outl = cols
    im = canvas(w, h); x0, y0, x1, y1 = box
    def mask(b, rr):
        mk = Image.new("L", im.size, 0); d = ImageDraw.Draw(mk)
        (d.ellipse if ellipse else (lambda bb, fill: d.rounded_rectangle(bb, radius=rr * K, fill=fill)))(S(*b), fill=255)
        return mk
    if shadow:
        sh = mask((x0, y0 + 7, x1, y1 + 7), r).filter(ImageFilter.GaussianBlur(4 * K)).point(lambda v: v * shadow)
        im.alpha_composite(Image.merge("RGBA", [Image.new("L", im.size, 0)] * 3 + [sh]))
    o = Image.new("RGBA", im.size, outl + (255,)); o.putalpha(mask((x0 - 3, y0 - 3, x1 + 3, y1 + 3), r + 3)); im.alpha_composite(o)
    mk = mask(box, r)
    face = m.vgrad(im.size, box, top, bot)                                         # smooth light -> dark
    face.putalpha(mk); im.alpha_composite(face)
    # softly darker toward the sides / edges (an inner shade that follows the shape)
    inner = mk.filter(ImageFilter.GaussianBlur(5 * K))
    edge = ImageChops.subtract(mk, inner).point(lambda v: min(255, v * 2))
    lay = Image.new("RGBA", im.size, band + (255,)); lay.putalpha(edge.point(lambda v: v * .55)); im.alpha_composite(lay)
    # darker band along the bottom edge
    up = mask((x0, y0, x1, y1 - 7), r)
    bb = ImageChops.subtract(mk, up).filter(ImageFilter.GaussianBlur(1.5 * K))
    lay = Image.new("RGBA", im.size, band + (255,)); lay.putalpha(ImageChops.multiply(bb, mk)); im.alpha_composite(lay)
    # thin brighter line just inside the top edge
    dn = mask((x0, y0 + 5, x1, y1), r)
    tl = ImageChops.subtract(mask((x0 + 2, y0 + 2, x1 - 2, y1), r - 2), dn).filter(ImageFilter.GaussianBlur(1.2 * K))
    lay = Image.new("RGBA", im.size, line + (255,)); lay.putalpha(ImageChops.multiply(tl, mk).point(lambda v: v * .9)); im.alpha_composite(lay)
    return im

GREY = (hx("E4E8EE"), hx("B4BCC7"), hx("848D99"), hx("5E6670"))

def toggles():
    for name, cols in (("toggle_on.png", P["tile"]), ("toggle_off.png", GREY)):
        im = canvas(150, 150); m.ref_tile(im, (12, 10, 138, 136), 44, cols); save(im, name, 150, 150)
    for g in ("sound", "music", "vibrate"):
        icon = toggle_icons.render(g, 80 * K, P["tile"][3])
        im = canvas(110, 110); im.alpha_composite(icon, S(15, 15)); save(im, f"glyph_{g}.png", 110, 110)

BUTTONS = {
    "green": m.BTN_GREEN, "red": m.BTN_RED, "gold": m.BTN_YELLOW,
    "orange": (hx("FFC550"), hx("FF9326"), hx("D9650E"), hx("9E4508")),
    "blue": (hx("6FDCFF"), hx("1E9BFB"), hx("0A62D8"), hx("0A469E")),
    "grey": GREY, "slate": (hx("9AA8BC"), hx("6E7C92"), hx("4E5A6E"), hx("39424F")),
}

def buttons():
    for c in ("green", "red", "gold", "orange", "blue", "grey", "slate"):
        for suffix, w in (("", 420), ("_small", 270)):
            h = 160
            save(ref_shape(w, h, (10, 10, w - 10, 140), 50, REF[c]), f"btn_{c}{suffix}.png", w, h, (64, 50, 64, 50))

def main():
    os.makedirs(OUT, exist_ok=True)
    panel(); header_tab(); clip(); close_red(); well(); toggles(); buttons()
    with open(os.path.join(OUT, "borders.json"), "w") as f: json.dump(BORDERS, f, indent=1)

if __name__ == "__main__":
    main()
