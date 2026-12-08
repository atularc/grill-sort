"""Google Play listing graphics for Sizzle Streak Sort.

Run from the project root:  python -I Tools/ArtPipeline/make_store_assets.py
Writes Store/GooglePlay/: icon_512.png, feature_graphic_1024x500.png, screenshots/01..06.png (1080x1920).
Gameplay frames are real Editor captures; the placeholder "Ad" banner at the bottom is cropped off.
"""
import os
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.getcwd()
OUT = os.path.join(ROOT, "Store", "GooglePlay")
SHOTS = os.path.join(OUT, "screenshots")
FONT = os.path.join(ROOT, "Assets/GrillSort/Fonts/Fredoka-Bold.ttf")
LOGO = os.path.join(ROOT, "Assets/GrillSort/Art/Loading/logo_sss.png")
KEYART = os.path.join(ROOT, "Assets/GrillSort/Art/Loading/keyart_default.png")
ICON = os.path.join(ROOT, "Assets/GrillSort/Icon/app_icon.png")
NAVY = (27, 37, 89)
W, H = 1080, 1920
GAME_CROP_BOTTOM = 1695          # everything below is the placeholder ad banner

# (source frame, caption line 1, caption line 2)
SCREENS = [
    ("Screenshots/aaron/full/L14.png", "Sort the skewers,", "serve the orders!"),
    ("Screenshots/aaron/cook9/f12.png", "Watch every skewer", "sizzle and shine!"),
    ("Screenshots/aaron/full/L3.png", "Just drag and drop:", "easy to learn!"),
    ("Screenshots/aaron/full/L42.png", "Unwrap mystery food,", "melt frozen trays!"),
    ("Screenshots/aaron/full/L40.png", "Make every", "customer smile!"),
    (None, "A cozy BBQ puzzle", "to relax with"),
]


def font(size):
    return ImageFont.truetype(FONT, size)


def gradient(w, h, top, bottom):
    g = Image.new("RGB", (1, h))
    for y in range(h):
        t = y / max(1, h - 1)
        g.putpixel((0, y), tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3)))
    return g.resize((w, h))


def glow(size, center, radius, color, alpha):
    m = Image.new("L", size, 0)
    d = ImageDraw.Draw(m)
    cx, cy = center
    d.ellipse((cx - radius, cy - radius, cx + radius, cy + radius), fill=alpha)
    m = m.filter(ImageFilter.GaussianBlur(radius * 0.45))
    layer = Image.new("RGBA", size, color + (0,))
    layer.putalpha(m)
    return layer


def caption(img, lines, top, size):
    d = ImageDraw.Draw(img)
    f = font(size)
    y = top
    for line in lines:
        w = d.textlength(line, font=f)
        x = (img.width - w) / 2
        # soft drop shadow, then navy stroke + white fill
        sh = Image.new("RGBA", img.size, (0, 0, 0, 0))
        ImageDraw.Draw(sh).text((x, y + 10), line, font=f, fill=(60, 15, 0, 150),
                                stroke_width=12, stroke_fill=(60, 15, 0, 150))
        img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(6)))
        d.text((x, y), line, font=f, fill="white", stroke_width=12, stroke_fill=NAVY)
        y += int(size * 1.12)
    return y


def rounded(im, r):
    m = Image.new("L", im.size, 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, im.width - 1, im.height - 1), r, fill=255)
    out = im.convert("RGBA")
    out.putalpha(m)
    return out


def framed_shot(src, l1, l2):
    bg = gradient(W, H, (255, 179, 71), (232, 84, 42)).convert("RGBA")
    bg.alpha_composite(glow((W, H), (W // 2, 230), 520, (255, 236, 170), 170))
    caption(bg, [l1, l2], 60, 104)
    game = Image.open(os.path.join(ROOT, src)).convert("RGB").resize((W, H), Image.LANCZOS)
    game = game.crop((0, 0, W, GAME_CROP_BOTTOM))
    gw = 900
    gh = int(game.height * gw / game.width)
    game = game.resize((gw, gh), Image.LANCZOS)
    x, y = (W - gw) // 2, H - gh - 70
    border = 12
    # shadow + white border + shot
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(sh).rounded_rectangle((x - border, y - border + 18, x + gw + border, y + gh + border + 18),
                                         56, fill=(80, 20, 0, 140))
    bg.alpha_composite(sh.filter(ImageFilter.GaussianBlur(18)))
    ImageDraw.Draw(bg).rounded_rectangle((x - border, y - border, x + gw + border, y + gh + border),
                                         56, fill="white")
    bg.alpha_composite(rounded(game, 46), (x, y))
    return bg.convert("RGB")


def cover(im, w, h, cx=0.5, cy=0.5):
    s = max(w / im.width, h / im.height)
    im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)
    left = int((im.width - w) * cx)
    top = int((im.height - h) * cy)
    return im.crop((left, top, left + w, top + h))


def title_shot(l1, l2):
    bg = cover(Image.open(KEYART).convert("RGB"), W, H).convert("RGBA")
    logo = Image.open(LOGO).convert("RGBA")
    lw = 940
    logo = logo.resize((lw, int(logo.height * lw / logo.width)), Image.LANCZOS)
    bg.alpha_composite(logo, ((W - lw) // 2, 120))
    caption(bg, [l1, l2], 1640, 92)
    return bg.convert("RGB")


def feature_graphic():
    w, h = 1024, 500
    art = Image.open(KEYART).convert("RGB")
    s = 0.8
    art = art.resize((int(art.width * s), int(art.height * s)), Image.LANCZOS)
    band = art.crop((0, 330, art.width, 330 + h)).convert("RGBA")   # sky, sea, whole grill
    shift = 350                                                       # grill centre -> x ~760
    bg = Image.new("RGBA", (w, h))
    # left side: one clean sky/sea/sand column (right of the grill) stretched across, softly blurred
    col = band.crop((700, 0, 701, h)).resize((shift + 160, h)).filter(ImageFilter.GaussianBlur(3))
    bg.paste(col, (0, 0))
    main = band.crop((0, 0, min(band.width, w - shift), h))
    m = Image.new("L", main.size, 255)
    for x in range(140):
        ImageDraw.Draw(m).line((x, 0, x, h), fill=int(255 * x / 140))
    main.putalpha(m)
    bg.alpha_composite(main, (shift, 0))
    bg.alpha_composite(glow((w, h), (280, 250), 260, (255, 255, 255), 110))
    logo = Image.open(LOGO).convert("RGBA")
    lh = 350
    logo = logo.resize((int(logo.width * lh / logo.height), lh), Image.LANCZOS)
    bg.alpha_composite(logo, (24, (h - lh) // 2))
    return bg.convert("RGB")


def main():
    os.makedirs(SHOTS, exist_ok=True)
    Image.open(ICON).convert("RGBA").resize((512, 512), Image.LANCZOS).save(os.path.join(OUT, "icon_512.png"))
    feature_graphic().save(os.path.join(OUT, "feature_graphic_1024x500.png"))
    for i, (src, l1, l2) in enumerate(SCREENS, 1):
        im = framed_shot(src, l1, l2) if src else title_shot(l1, l2)
        im.save(os.path.join(SHOTS, f"{i:02d}.png"))
    print("done ->", OUT)


if __name__ == "__main__":
    main()
