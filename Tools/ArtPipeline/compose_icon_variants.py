"""App icon colour variants (user 2026-12-13: the icon "feels too basic", wants different colours + variation within
the same design). Same wordmark (the current logo or its recolours from recolor_logo.py) on a richer backing:
radial glow, sun rays, sparkles and a soft vignette, in colours that suit each logo.
Out: ArtSource/V2/icons/IC<n>_<name>.png (1024) + Screenshots/s03/icon_options_IC.png (big + phone-size row).
Run (repo root): python -I Tools/ArtPipeline/compose_icon_variants.py"""
import math
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[2]
S = 1024
OUT = ROOT / "ArtSource/V2/icons"
CUR = ROOT / "Assets/GrillSort/Icon/logo_07_v2_final.png"
RC = ROOT / "ArtSource/V2/logos/recolor"


def hx(h):
    h = h.lstrip("#"); return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], np.float32)


def backing(inner, outer, ray, rays=16, ray_a=.22, cy=.46):
    y, x = np.mgrid[0:S, 0:S].astype(np.float32)
    dx, dy = x - S * .5, y - S * cy
    d = np.clip(np.sqrt(dx ** 2 + dy ** 2) / (S * .78), 0, 1)
    t = (d ** 1.2)[..., None]
    rgb = hx(inner) * (1 - t) + hx(outer) * t
    ang = (np.arctan2(dy, dx) + math.pi) / (2 * math.pi) * rays
    w = (np.sin(ang * 2 * math.pi) > 0).astype(np.float32)
    w = Image.fromarray((w * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2))
    w = np.asarray(w, np.float32)[..., None] / 255
    fade = (np.clip(d * 2.2, 0, 1) * np.clip(1.25 - d, 0, 1))[..., None]   # rays start off the centre, fade at the edge
    rgb = rgb * (1 - w * fade * ray_a) + hx(ray) * (w * fade * ray_a)
    vig = np.clip((d - .55) / .45, 0, 1)[..., None] ** 2 * .35
    rgb = rgb * (1 - vig)
    im = Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8), "RGB").convert("RGBA")
    return im


def sparkles(im, seed, col=(255, 255, 255), n=9):
    rng = np.random.default_rng(seed)
    lay = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    pts = [(.12, .12), (.88, .14), (.08, .86), (.9, .84), (.5, .06), (.2, .5), (.82, .5), (.35, .93), (.66, .94)]
    for i, (px, py) in enumerate(pts[:n]):
        r = S * rng.uniform(.018, .032); cx, cy = px * S + rng.uniform(-20, 20), py * S + rng.uniform(-20, 20)
        k = r * .28
        d.polygon([(cx, cy - r), (cx + k, cy - k), (cx + r, cy), (cx + k, cy + k), (cx, cy + r), (cx - k, cy + k),
                   (cx - r, cy), (cx - k, cy - k)], fill=col + (235,))
    glow = lay.filter(ImageFilter.GaussianBlur(6))
    im.alpha_composite(glow); im.alpha_composite(lay)
    return im


def logo(path, width):
    im = Image.open(path).convert("RGBA")
    im = im.crop(im.getchannel("A").point(lambda v: 255 if v > 10 else 0).getbbox())
    return im.resize((width, round(im.height * width / im.width)), Image.LANCZOS)


def place(canvas, lg, shadow=(40, 12, 0), cy=.5):
    sh = Image.new("RGBA", lg.size, shadow + (0,))
    sh.putalpha(lg.getchannel("A").point(lambda a: a * .55))
    sh = sh.filter(ImageFilter.GaussianBlur(S * .014))
    x = (S - lg.width) // 2; y = round(S * cy - lg.height / 2)
    canvas.alpha_composite(sh, (x, y + round(S * .016)))
    canvas.alpha_composite(lg, (x, y))
    return canvas


# name, logo file, inner, outer, ray colour, shadow
ICONS = [
    ("IC1_current_sunburst", CUR, "ffd65c", "e2501c", "fff3b0", (70, 20, 0)),
    ("IC2_current_sky", CUR, "8fe0ff", "1c74d6", "ffffff", (10, 30, 80)),
    ("IC3_ocean_yellow", RC / "RC2_ocean.png", "fff07a", "ff9a1a", "ffffff", (10, 30, 80)),
    ("IC4_fire_gold", RC / "RC1_fire.png", "ffe27a", "ff7a1a", "fff8d0", (80, 10, 0)),
    ("IC5_berry_pink", RC / "RC3_berry.png", "ffc2e2", "c2348c", "ffffff", (60, 0, 50)),
    ("IC6_mint_sky", RC / "RC4_mint.png", "b8f5ff", "2ba0c8", "ffffff", (0, 40, 40)),
    ("IC7_red_yellow", RC / "RC6_red_badge.png", "fff27a", "ffb21c", "ffffff", (90, 10, 0)),
    ("IC8_lime_sky", RC / "RC7_lime.png", "c8f5ff", "3a9ae0", "ffffff", (10, 40, 10)),
    ("IC9_sunset_purple", RC / "RC8_sunset.png", "ffb36a", "7a2a8a", "ffe0b0", (50, 0, 40)),
]


def build():
    OUT.mkdir(parents=True, exist_ok=True)
    res = []
    for i, (name, path, inner, outer, ray, shc) in enumerate(ICONS):
        bg = backing(inner, outer, ray)
        bg = sparkles(bg, i)
        ic = place(bg, logo(path, round(S * .92)), shc)
        ic.convert("RGB").save(OUT / f"{name}.png", optimize=True)
        res.append((name, ic)); print(name)
    return res


def rounded(im, size):
    im = im.resize((size, size), Image.LANCZOS)
    m = Image.new("L", (size * 4, size * 4), 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, size * 4 - 1, size * 4 - 1), size * 4 * .22, fill=255)
    out = Image.new("RGBA", (size, size), (0, 0, 0, 0)); out.paste(im, (0, 0), m.resize((size, size), Image.LANCZOS))
    return out


def sheet(res):
    items = [("Current icon", Image.open(ROOT / "Assets/GrillSort/Icon/app_icon_v4.png").convert("RGBA"))] + res
    cell, small = 380, 120
    cols = 5; rows = math.ceil(len(items) / cols)
    W = cols * (cell + 20) + 20; H = rows * (cell + small + 90) + 20
    sh = Image.new("RGB", (W, H), (34, 36, 44))
    d = ImageDraw.Draw(sh); f = ImageFont.truetype(str(ROOT / "Assets/GrillSort/Fonts/MPLUSRounded1c-Black.ttf"), 24)
    for k, (name, im) in enumerate(items):
        x = 20 + (k % cols) * (cell + 20); y = 20 + (k // cols) * (cell + small + 90)
        d.text((x + cell / 2, y + 14), name.replace("_", " "), font=f, fill=(255, 255, 255), anchor="mm")
        big = rounded(im, cell); sh.paste(big, (x, y + 34), big)
        sm = rounded(im, small); sh.paste(sm, (x + (cell - small) // 2, y + 34 + cell + 16), sm)
    p = ROOT / "Screenshots/s03/icon_options_IC.png"; sh.save(p); print("wrote", p)


def final(name):
    """Write the picked icon as the game's app icon set (user 2026-12-13 picked IC2): Assets/GrillSort/Icon/app_icon_v5*.png."""
    k = [i for i, v in enumerate(ICONS) if v[0].startswith(name)][0]
    _, path, inner, outer, ray, shc = ICONS[k]
    d = ROOT / "Assets/GrillSort/Icon"
    bg = sparkles(backing(inner, outer, ray), k)
    bg.convert("RGB").save(d / "app_icon_v5_adaptive_bg.png")
    place(bg.copy(), logo(path, round(S * .92)), shc).convert("RGB").save(d / "app_icon_v5.png")
    place(bg.copy(), logo(path, round(S * .80)), shc).convert("RGB").save(d / "app_icon_v5_round.png")
    place(Image.new("RGBA", (S, S), (0, 0, 0, 0)), logo(path, round(S * .60)), shc).save(d / "app_icon_v5_adaptive_fg.png")
    print("app_icon_v5 from", ICONS[k][0])


if __name__ == "__main__":
    import sys
    if len(sys.argv) > 2 and sys.argv[1] == "final": final(sys.argv[2])
    else: sheet(build())
