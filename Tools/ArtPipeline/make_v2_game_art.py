# Art direction v2 (2026-12-04): turns the cut Figma art (ArtSource/V2/cut/) and the code-drawn UI kit
# (ArtSource/V2/ui/) into game-ready sprites in Assets/GrillSort/Art/V2/, at the smallest sizes that stay crisp
# (build size matters). New files only; the old art folders are untouched.
#   Board/      tray_grill.png (+ _lit), tray_helper.png  360x1540 = 2x GrillView 180x770, frame ends kept, middle stretched
#   Food/       the 8 Korean foods, 256x256, centred with ~3.5% padding (same framing as FoodFinal_v3)
#   Shadows/    their v3 "deep shadow" (cut_cartoon.bake_shadows recipe), 256x256 = ShadowRatio 712/512
#   Customers/  14 people, 512x512, ONE scale for all (mockup scale), bottom-aligned (cut at the hips, behind the counter)
#   UI/         the UI kit sprites (designed at 1080 sizes) + icons + cook props
#   Backgrounds/Korean/  background.png + layer_front.png (transparent above the counter top, row 452 of 1536)
# Usage (repo root):  python -I Tools/ArtPipeline/make_v2_game_art.py
import os, shutil, json
from PIL import Image, ImageFilter, ImageEnhance

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
CUT = os.path.join(ROOT, "ArtSource", "V2", "cut")
UI = os.path.join(ROOT, "ArtSource", "V2", "ui")
OUT = os.path.join(ROOT, "Assets", "GrillSort", "Art", "V2")
COUNTER_TOP_SRC = 452          # counter top in px of the 1024x1536 Korean stall (mockup 565 at 1920 / 1.25)
PEOPLE_SCALE = 0.526           # (old, one scale for all) mockup scale .37 * 512/360
# v2.1 even cast: face width at eye level (source px of the cropped cut) and the eye line (fraction of cropped height),
# measured on a contact sheet (Build/Shots/faces_sheet.png); the face is drawn FACE_OUT px wide, eyes at EYE_Y.
FACE_PX = {"ajumma": 191, "builder": 174, "chef": 183, "critic": 161, "firefighter": 170, "gamer": 153, "grandpa": 188,
           "idol": 180, "jogger": 156, "office": 187, "rider": 216, "student": 187, "taekwondo": 181, "tourist": 168}
EYE = {"ajumma": .27, "builder": .25, "chef": .31, "critic": .33, "firefighter": .29, "gamer": .30, "grandpa": .25,
       "idol": .24, "jogger": .24, "office": .23, "rider": .20, "student": .24, "taekwondo": .24, "tourist": .25}
FACE_OUT, EYE_Y = 92, 160
EYE_DROP = {"taekwondo": 22}   # the kid stands a little lower

def d(*p):
    path = os.path.join(OUT, *p); os.makedirs(os.path.dirname(path), exist_ok=True); return path

def fit(im, w=None, h=None):
    s = (w / im.width) if w else (h / im.height)
    return im.resize((max(1, round(im.width * s)), max(1, round(im.height * s))), Image.LANCZOS)

def vstretch(im, w, h, cap=0.16):
    im = fit(im, w=w)
    c = round(im.height * cap)
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    out.alpha_composite(im.crop((0, 0, w, c)), (0, 0))
    out.alpha_composite(im.crop((0, c, w, im.height - c)).resize((w, h - 2 * c), Image.LANCZOS), (0, c))
    out.alpha_composite(im.crop((0, im.height - c, w, im.height)), (0, h - c))
    return out

def square(im, size, pad=0.035):
    inner = round(size * (1 - 2 * pad))
    im = fit(im, w=inner) if im.width >= im.height else fit(im, h=inner)
    out = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    out.alpha_composite(im, ((size - im.width) // 2, (size - im.height) // 2))
    return out

def shadow(food512):
    pad = 100
    base = Image.new("RGBA", (712, 712), (0, 0, 0, 0)); base.alpha_composite(food512, (pad, pad))
    a = base.getchannel("A").filter(ImageFilter.MaxFilter(27)).filter(ImageFilter.GaussianBlur(30))
    sh = Image.merge("RGBA", (Image.new("L", base.size, 12), Image.new("L", base.size, 5), Image.new("L", base.size, 0),
                              a.point(lambda v: int(v * 0.95))))
    return sh.resize((256, 256), Image.LANCZOS)

def keyart_sj4(sheets):
    """User 2026-12-04, on sj2 next to Skewer Jam's loading screen: "the grill is too big, the items too glossy ...
    the proportion of each element should be the same ... the loading bar sits on the edge of the table". sj4 (Figma,
    864x1536) has Skewer Jam's layout: soft blurred park, a modest round grill centred at 46-70% of the height, simple
    matte food. Its table top ends at 80.5% (Skewer Jam: ~88%), so the part above is stretched 1.05x (the table front
    edge lands at 84.5%) and the apron + bench below are squeezed into what is left. GrillSortSetup.BuildLoading anchors
    the logo and the bar to this image (LoadingArt* constants), so the bar sits on the table edge on every screen."""
    im = Image.open(os.path.join(sheets, "loading_keyart_korean_sj4.png")).convert("RGB")
    W, H = im.size
    edge = round(H * .805)                       # last row of the plank top
    new_edge = round(H * .845)
    top = im.crop((0, 0, W, edge)).resize((W, new_edge), Image.LANCZOS)
    low = im.crop((0, edge, W, H)).resize((W, H - new_edge), Image.LANCZOS)
    out = Image.new("RGB", (W, H)); out.paste(top, (0, 0)); out.paste(low, (0, new_edge))
    out.save(d("Loading", "keyart_korean_sj4.png"), optimize=True)

def main():
    # trays
    for src, dst in (("tray_grill", "tray_grill"), ("tray_helper", "tray_helper")):
        t = vstretch(Image.open(os.path.join(CUT, "board", src + ".png")).convert("RGBA"), 360, 1540)
        t.save(d("Board", dst + ".png"), optimize=True)
        if src == "tray_grill":
            lit = ImageEnhance.Brightness(t).enhance(1.12); lit = ImageEnhance.Color(lit).enhance(1.15)
            lit.save(d("Board", "tray_grill_lit.png"), optimize=True)
    # food + shadows
    for f in sorted(os.listdir(os.path.join(CUT, "food"))):
        im = Image.open(os.path.join(CUT, "food", f)).convert("RGBA")
        big = square(im, 512)
        big.resize((256, 256), Image.LANCZOS).save(d("Food", f), optimize=True)
        shadow(big).save(d("Shadows", f), optimize=True)
    # customers v2.1 (user 2026-12-04, as Aaron flagged before: "some characters feel too big ... they need to be almost
    # even"): ONE face width and ONE eye line for everyone (kid a little lower), measured per person (FACE_PX = face width
    # in source px at eye level, EYE = eye line as a fraction of the cropped height). Bodies that end above the box bottom
    # are extended by stretching their last rows, so nobody floats above the counter.
    for f in sorted(os.listdir(os.path.join(CUT, "people2"))):
        n = f[:-4]
        im = Image.open(os.path.join(CUT, "people2", f)).convert("RGBA")
        im = im.crop(im.getbbox())
        k = FACE_OUT / FACE_PX[n]
        im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
        eye = round(EYE[n] * im.height)
        top = EYE_Y + EYE_DROP.get(n, 0) - eye
        out = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
        out.alpha_composite(im, ((512 - im.width) // 2, top)) if top >= 0 else out.alpha_composite(im.crop((0, -top, im.width, im.height)), ((512 - im.width) // 2, 0))
        bottom = top + im.height
        if bottom < 512:                                   # extend the clothes down to the box bottom
            strip = im.crop((0, im.height - 14, im.width, im.height - 4)).resize((im.width, 512 - bottom + 10), Image.LANCZOS)
            out.alpha_composite(strip, ((512 - im.width) // 2, bottom - 10))
        out.save(d("Customers", f), optimize=True)
    # UI kit, icons, props
    for f in os.listdir(UI):
        if f.endswith(".png"): shutil.copy(os.path.join(UI, f), d("UI", f))
    shutil.copy(os.path.join(UI, "borders.json"), d("UI", "borders.json"))
    for f in os.listdir(os.path.join(CUT, "icons")):
        square(Image.open(os.path.join(CUT, "icons", f)).convert("RGBA"), 192, 0.02).save(d("UI", "icon_" + f), optimize=True)
    for f, w in (("fan", 192), ("sauce_bottle", 192), ("flame_strip", 320), ("brush", 192)):
        im = Image.open(os.path.join(CUT, "props", f + ".png")).convert("RGBA")
        fit(im, w=w).save(d("UI", "prop_" + f + ".png"), optimize=True)
    # background + counter front
    bg = Image.open(os.path.join(ROOT, "ArtSource", "V2", "sheets", "bg_korean_stall.png")).convert("RGBA")
    bg.save(d("Backgrounds", "Korean", "background.png"), optimize=True)
    front = bg.copy(); px = front.load()
    a = front.getchannel("A").load()
    mask = Image.new("L", bg.size, 0); mask.paste(255, (0, COUNTER_TOP_SRC, bg.width, bg.height))
    front.putalpha(mask)
    front.save(d("Backgrounds", "Korean", "layer_front.png"), optimize=True)
    # loading key art (Figma, 2026-12-04) and the app icon: 1024 icon + Android adaptive background (icon at 70% on a
    # blurred, enlarged copy, like compose_icon.py; the adaptive foreground stays the transparent app_icon_adaptive_fg.png)
    sheets = os.path.join(ROOT, "ArtSource", "V2", "sheets")
    Image.open(os.path.join(sheets, "loading_keyart_korean.png")).convert("RGB").save(d("Loading", "keyart_korean.png"), optimize=True)
    # user 2026-12-04: the busy stall was "too overwhelming": calm Skewer Jam-style version (blurred street, one round grill)
    Image.open(os.path.join(sheets, "loading_keyart_korean_calm.png")).convert("RGB").save(d("Loading", "keyart_korean_calm.png"), optimize=True)
    # user 2026-12-04: "match Skewer Jam very close": crisp park picnic, big Korean grill loaded with skewers
    Image.open(os.path.join(sheets, "loading_keyart_korean_sj2.png")).convert("RGB").save(d("Loading", "keyart_korean_sj.png"), optimize=True)
    keyart_sj4(sheets)
    icon = Image.open(os.path.join(sheets, "app_icon_korean.png")).convert("RGB")
    icon_dir = os.path.join(ROOT, "Assets", "GrillSort", "Icon")
    icon.save(os.path.join(icon_dir, "app_icon_v2.png"), optimize=True)
    bgi = icon.resize((1400, 1400), Image.LANCZOS).crop((188, 188, 1212, 1212)).filter(ImageFilter.GaussianBlur(24))
    small = icon.resize((717, 717), Image.LANCZOS)
    bgi.paste(small, ((1024 - 717) // 2, (1024 - 717) // 2))
    bgi.save(os.path.join(icon_dir, "app_icon_v2_adaptive_bg.png"), optimize=True)
    print("v2 game art ->", os.path.relpath(OUT, ROOT))

if __name__ == "__main__":
    main()
