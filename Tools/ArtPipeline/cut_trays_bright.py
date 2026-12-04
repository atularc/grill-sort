# Bright trays (user 2026-12-04: "grills can be better ... look for app references"). Cuts the Figma sheet
# ArtSource/V2/sheets/trays_bright_v1.png (wood | red | mint frames) into game trays at 360x1540 (2x GrillView):
#   tray_wood.png      honey-wood frame, coal bed MUTED so red/orange food stays readable (normal tray)
#   tray_wood_lit.png  same frame, full glowing bed (a finished tray "heats up")
#   tray_mint.png      mint frame, muted + cooler bed (helper / Extra tray: clearly different)
# New files only. Usage: python -I Tools/ArtPipeline/cut_trays_bright.py
import os
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter, ImageChops
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "ArtSource", "V2", "sheets", "trays_bright_v1.png")
OUT = os.path.join(ROOT, "Assets", "GrillSort", "Art", "V2", "Board")
CUT = os.path.join(ROOT, "ArtSource", "V2", "cut", "board")

def cutout(im):
    """Flood the white background from the border into a mask (keeps white highlights inside the tray)."""
    rgb = im.convert("RGB"); w, h = rgb.size
    m = Image.new("L", (w + 2, h + 2), 0)
    big = Image.new("RGB", (w + 2, h + 2), (255, 255, 255)); big.paste(rgb, (1, 1))
    ImageDraw.floodfill(big, (0, 0), (255, 0, 255), thresh=28)
    px = big.load(); mp = m.load()
    for y in range(h + 2):
        for x in range(w + 2):
            if px[x, y] != (255, 0, 255): mp[x, y] = 255
    a = m.crop((1, 1, w + 1, h + 1)).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(.8))
    out = im.convert("RGBA"); out.putalpha(a); return out

SAT_MIN, HUE_MAX = 120, 30

def bed_mask(t):
    """The inner coal bed: strongly orange/red and saturated pixels inside the frame."""
    hsv = t.convert("RGB").convert("HSV"); H, S, V = hsv.split()
    hot = Image.merge("RGB", (H, S, V)).load()
    m = Image.new("L", t.size, 0); mp = m.load(); w, h = t.size
    ins = (round(w * .2), round(h * .06), round(w * .8), round(h * .94))
    for y in range(ins[1], ins[3]):
        for x in range(ins[0], ins[2]):
            hh, ss, vv = hot[x, y]
            if ss > SAT_MIN and (hh < HUE_MAX or hh > 240): mp[x, y] = 255
    return m.filter(ImageFilter.GaussianBlur(2))

def mute(t, mask, sat, bri, tint=None):
    m = ImageEnhance.Brightness(ImageEnhance.Color(t).enhance(sat)).enhance(bri)
    if tint: m = Image.blend(m, Image.new("RGBA", t.size, tint + (255,)), .18)
    m.putalpha(t.getchannel("A"))
    return Image.composite(m, t, mask)

def vstretch(im, w, h, cap=0.12):
    im = im.resize((w, round(im.height * w / im.width)), Image.LANCZOS)
    c = round(im.height * cap); out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    out.alpha_composite(im.crop((0, 0, w, c)), (0, 0))
    out.alpha_composite(im.crop((0, c, w, im.height - c)).resize((w, h - 2 * c), Image.LANCZOS), (0, c))
    out.alpha_composite(im.crop((0, im.height - c, w, im.height)), (0, h - c)); return out

def main():
    sheet = cutout(Image.open(SRC))
    a = sheet.getchannel("A").point(lambda v: 255 if v > 40 else 0)
    cols = [x for x in range(sheet.width) if a.crop((x, 0, x + 1, sheet.height)).getbbox()]
    runs, s = [], cols[0]
    for p, q in zip(cols, cols[1:] + [None]):
        if q != p + 1: runs.append((s, p + 1)); s = q
    trays = []
    for x0, x1 in runs:
        t = sheet.crop((x0, 0, x1, sheet.height)); t = t.crop(t.getbbox()); trays.append(t)
    print("trays", [t.size for t in trays])
    os.makedirs(CUT, exist_ok=True)
    for t, n in zip(trays, ("wood", "red", "mint")): t.save(os.path.join(CUT, f"tray_bright_{n}.png"))
    wood, red, mint = trays
    mw, mm = bed_mask(wood), bed_mask(mint)
    vstretch(wood, 360, 1540).save(os.path.join(OUT, "tray_wood_lit.png"), optimize=True)
    vstretch(mute(wood, mw, .45, .62), 360, 1540).save(os.path.join(OUT, "tray_wood.png"), optimize=True)
    vstretch(mute(mint, mm, .25, .7, (90, 110, 130)), 360, 1540).save(os.path.join(OUT, "tray_mint.png"), optimize=True)
    # theme kit rule (user 2026-12-04: "themes everything should be identical according to the theme not random"):
    # the Korean helper tray is the SAME wooden grill, unlit (cold grey ash, no embers), not a mint one
    global SAT_MIN, HUE_MAX
    SAT_MIN, HUE_MAX = 70, 50
    vstretch(mute(wood, bed_mask(wood), 0.0, .62), 360, 1540).save(os.path.join(OUT, "tray_wood_helper.png"), optimize=True)
    prev = Image.new("RGBA", (360 * 3 + 80, 1540), (238, 222, 200, 255))
    for i, n in enumerate(("tray_wood", "tray_wood_lit", "tray_wood_helper")):
        prev.alpha_composite(Image.open(os.path.join(OUT, n + ".png")), (i * 400, 0))
    prev.resize((prev.width // 2, prev.height // 2)).save(os.path.join(ROOT, "Build", "Shots", "trays_bright_preview.png"))

if __name__ == "__main__":
    main()
