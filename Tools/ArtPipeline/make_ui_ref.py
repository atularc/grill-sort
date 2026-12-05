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
    w, h = 960, 900; im = canvas(w, h); d = ImageDraw.Draw(im)
    d.rounded_rectangle(S(4, 4, w - 4, h - 4), radius=84 * K, fill=m.RIM_LINE)          # tan outline
    d.rounded_rectangle(S(10, 10, w - 10, h - 10), radius=78 * K, fill=m.RIM)           # cream rim
    ib = (30, 30, w - 30, h - 30)
    d.rounded_rectangle(S(*ib), radius=62 * K, fill=P["panelEdge"])                      # darker ring
    mk = m.rr_mask(im.size, (ib[0] + 8, ib[1] + 6, ib[2] - 8, ib[3] - 12), 56)
    m.put(im, m.vgrad(im.size, ib, tuple(min(255, c + 14) for c in P["panel"]), P["panel"]), mk)
    save(im, "panel.png", w, h, (110, 110, 110, 110))

def header_tab():
    """Reference tab (2026-12-05, user: "these lines feel too much"): one smooth yellow -> orange gradient, a thin
    orange-brown outline, a soft shadow; no white shine band, no hard lip line."""
    w, h = 830, 190; im = canvas(w, h); x0, y0, x1, y1 = 14, 12, w - 14, 162; r = 44
    sh = Image.new("RGBA", im.size, (0, 0, 0, 0))
    ImageDraw.Draw(sh).rounded_rectangle(S(x0, y0 + 8, x1, y1 + 10), radius=r * K, fill=(60, 30, 10, 90))
    im.alpha_composite(sh.filter(ImageFilter.GaussianBlur(6 * K)))
    ImageDraw.Draw(im).rounded_rectangle(S(x0 - 4, y0 - 4, x1 + 4, y1 + 4), radius=(r + 4) * K, fill=hx("D2771C"))
    mk = m.rr_mask(im.size, (x0, y0, x1, y1), r)
    top, mid = m.vgrad(im.size, (x0, y0, x1, (y0 + y1) // 2), hx("FFE24E"), hx("FFC63A")), m.vgrad(im.size, (x0, (y0 + y1) // 2, x1, y1), hx("FFC63A"), hx("FFA62A"))
    top.alpha_composite(mid); m.put(im, top, mk)
    soft_ring(im, (x0, y0, x1, y1), r, hx("F39020"), 150, 6, 3)                          # soft darker rim inside the outline
    save(im, "header_tab.png", w, h, (70, 50, 70, 50))

def clip():
    im = canvas(150, 175); m.clip(im, 20, 10)
    im = im.crop(im.getbbox()); w, h = im.width // K, im.height // K
    save(im, "clip.png", w, h)

def close_red():
    im = canvas(124, 124); m.close(im, 62, 58); save(im, "close_red.png", 124, 124)

def well():
    """Reference well: flat cream with a thin tan edge and a faint soft ring inside; no dark band on top."""
    w, h = 820, 220; im = canvas(w, h); x0, y0, x1, y1 = 8, 8, w - 8, h - 8; r = 42
    d = ImageDraw.Draw(im)
    d.rounded_rectangle(S(x0 - 4, y0 - 4, x1 + 4, y1 + 4), radius=(r + 4) * K, fill=hx("E2D1B6"))
    d.rounded_rectangle(S(x0, y0, x1, y1), radius=r * K, fill=hx("F8F1E2"))
    soft_ring(im, (x0, y0, x1, y1), r, hx("EADCC2"), 220, 7, 4)
    save(im, "well.png", w, h, (56, 56, 56, 56))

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
    for c, cols in BUTTONS.items():
        for suffix, w in (("", 420), ("_small", 270)):
            h = 160; im = canvas(w, h)
            m.pillow(im, (10, 8, w - 10, 140), 44, cols, lip=16, ow=5)
            save(im, f"btn_{c}{suffix}.png", w, h, (60, 44, 60, 50))

def main():
    os.makedirs(OUT, exist_ok=True)
    panel(); header_tab(); clip(); close_red(); well(); toggles(); buttons()
    with open(os.path.join(OUT, "borders.json"), "w") as f: json.dump(BORDERS, f, indent=1)

if __name__ == "__main__":
    main()
