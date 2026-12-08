"""Cook-show art, Satay Grill style (user 2026-12-07: the old fire "looks really odd"; reference = the client's Satay
Grill video, WhatsApp Video 2026-12-04 at 00.00.19.mp4, 3.4-5.9 s).

What the reference does, and what this script draws for it (all in code, crisp, supersampled 4x):
  flame_spike_a/b.png   single sharp flame tongues (red-orange rim, orange body, yellow core); many of them, at
                        different heights, burst up in time with the fan strokes
  spark_dot.png         the tiny golden sparks that drift up over the grill
  sizzle_ring.png       the thin white ring that pops on a piece while it sizzles
  sear/<food>.png       the browned sear the fire leaves: soft diagonal grill bands + a caramelised rim
  sauce/<food>.png      the dark glossy sauce blobs and a drip the bottle leaves
The sear / sauce layers are cut from each food sprite's OWN alpha (eroded a little), on the same canvas framing (256 px
copy of the 512 sprite), so they sit exactly on the piece and never spill past its edge.

Writes NEW files to Assets/GrillSort/Art/V2/CookFx/ (OVERWRITE=1 to replace).
Usage (repo root): python -I Tools/ArtPipeline/make_cook_fx.py
"""
import math
import os
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ART = os.path.join(ROOT, "Assets", "GrillSort", "Art")
OUT = os.path.join(ART, "V2", "CookFx")
OVER = os.environ.get("OVERWRITE") == "1"
SS = 4

# the food sprites the game uses (GameArt.foods, 2026-12-07): output name = the sprite file's stem
FOODS = [
    "V2/Food/samgyeopsal.png", "V2/Food/galbi.png", "FoodFinal_v3/Grilled/broccoli.png", "V2/Food/dakkochi.png",
    "FoodFinal_v3/Grilled/corn.png", "V2/Food/eomuk.png", "FoodFinal_v3/Grilled/meatball.png", "V2/Food/king_oyster.png",
    "FoodFinal_v3/Grilled/onion.png", "V2/Food/green_chili.png", "FoodFinal_v3/Grilled/pineapple.png",
    "FoodFinal_v3/Grilled/potato.png", "FoodFinal_v3/Grilled/salmon.png", "V2/Food/sotteok.png",
    "FoodFinal_v3/Grilled/shrimp.png", "FoodFinal_v5/Grilled/squid.png", "V2/Food/tteok.png",
    "FoodFinal_v3/Grilled/zucchini.png",
]


def save(im, rel):
    p = os.path.join(OUT, rel)
    os.makedirs(os.path.dirname(p), exist_ok=True)
    if os.path.exists(p) and not OVER:
        print("skip (exists)", rel)
        return
    im.save(p)
    print("wrote", rel)


def flame(w, h, lean, seed):
    """One flame tongue, base at the bottom, sharp tip at the top, leaning a little. Colour layers are filled over a
    canvas that is orange everywhere, so blurring / downscaling never pulls in dark fringes."""
    W, H = w * SS, h * SS

    def tongue(scale_w, scale_h):
        im = Image.new("L", (W, H), 0)
        d = ImageDraw.Draw(im)
        n = 60
        base_y = H * .98
        top_y = H * (1 - scale_h) + H * .02
        right, left = [], []
        for i in range(n + 1):
            u = i / n
            y = base_y + (top_y - base_y) * u
            half = W * .5 * scale_w * min(1, u * 5) ** .5 * (1 - u) ** .85 * 1.15   # round base, taper to the tip
            cx = W * .5 + lean * W * .25 * u * u
            right.append((cx + half, y)); left.append((cx - half, y))
        tip = (W * .5 + lean * W * .25, top_y)
        d.polygon(right + [tip] + left[::-1], fill=255)
        return np.asarray(im).astype(float) / 255

    outer, mid, inner = tongue(.98, .98), tongue(.72, .80), tongue(.40, .52)
    c_out, c_mid, c_in = np.array((244, 74, 16.)), np.array((255, 138, 22.)), np.array((255, 212, 84.))   # soft, no red rim
    rgb = c_out[None, None, :] * np.ones((H, W, 1))
    rgb = rgb * (1 - mid[..., None]) + c_mid * mid[..., None]
    rgb = rgb * (1 - inner[..., None]) + c_in * inner[..., None]
    a = outer * np.clip((H * .985 - np.arange(H)) / (H * .2), 0, 1)[:, None]
    im = Image.fromarray(np.dstack([rgb, a * 255]).astype(np.uint8), "RGBA")
    r, g, b, al = im.split()
    al = al.filter(ImageFilter.GaussianBlur(SS * .6))
    im = Image.merge("RGBA", (r, g, b, al))
    return im.resize((w, h), Image.LANCZOS)


def spark(size):
    S = size * SS
    y, x = np.mgrid[0:S, 0:S]
    r = np.hypot(x - S / 2, y - S / 2) / (S / 2)
    a = np.clip(1 - r, 0, 1) ** 1.6
    core = np.clip(1 - r * 2.2, 0, 1)
    rgb = np.stack([255 + 0 * r, 196 + 58 * core, 70 + 170 * core], -1)
    im = np.dstack([rgb, a * 255]).astype(np.uint8)
    return Image.fromarray(im, "RGBA").resize((size, size), Image.LANCZOS)


def ring(size, thick):
    S = size * SS
    y, x = np.mgrid[0:S, 0:S]
    r = np.hypot(x - S / 2, y - S / 2)
    R = S / 2 - thick * SS
    a = np.clip(1 - np.abs(r - R) / (thick * SS * .5), 0, 1)
    im = np.dstack([np.full((S, S, 3), 255), a * 230]).astype(np.uint8)
    return Image.fromarray(im, "RGBA").filter(ImageFilter.GaussianBlur(SS * .4)).resize((size, size), Image.LANCZOS)


def inner_mask(alpha, erode):
    m = Image.fromarray((alpha > 128).astype(np.uint8) * 255, "L")
    m = m.filter(ImageFilter.MinFilter(erode * 2 + 1))
    return np.asarray(m.filter(ImageFilter.GaussianBlur(2))).astype(float) / 255


def sear(alpha, seed):
    """What the fire leaves (reference: the shrimp gets short dark bands): a warm caramel over the whole piece, darker at
    the rim, and 2-3 short rounded char marks across the middle, each with a lighter juicy lip under it."""
    h, w = alpha.shape
    ys, xs = np.nonzero(alpha > 128)
    if len(xs) == 0:
        return np.zeros((h, w, 4), np.uint8)
    size = max(xs.max() - xs.min(), ys.max() - ys.min())
    cx, cy = (xs.min() + xs.max()) / 2, (ys.min() + ys.max()) / 2
    m = inner_mask(alpha, 8)
    S = SS
    marks = Image.new("L", (w * S, h * S), 0)
    lips = Image.new("L", (w * S, h * S), 0)
    dm, dl = ImageDraw.Draw(marks), ImageDraw.Draw(lips)
    ang = math.radians(-28)
    gap = size * .2
    th = size * .065
    L = size * .42
    for k in (-1, 0, 1):
        ox, oy = cx + k * gap * math.sin(-ang), cy + k * gap * math.cos(ang)
        dx, dy = math.cos(ang) * L / 2, math.sin(ang) * L / 2
        for img, off, t in ((dl, th * .9, th * .7), (dm, 0, th)):
            x0, y0, x1, y1 = (ox - dx) * S, (oy - dy + off) * S, (ox + dx) * S, (oy + dy + off) * S
            img.line([(x0, y0), (x1, y1)], fill=255, width=int(t * S))
            for (px, py) in ((x0, y0), (x1, y1)):
                img.ellipse([px - t * S / 2, py - t * S / 2, px + t * S / 2, py + t * S / 2], fill=255)
    marks = np.asarray(marks.resize((w, h), Image.LANCZOS).filter(ImageFilter.GaussianBlur(2.6))).astype(float) / 255
    lips = np.asarray(lips.resize((w, h), Image.LANCZOS).filter(ImageFilter.GaussianBlur(2))).astype(float) / 255
    lips = lips * (1 - marks)
    rim = 1 - inner_mask(alpha, 20)
    caramel = .16 + rim * .26
    a_mark, a_car, a_lip = marks * .64, caramel * (1 - marks), lips * .16
    a = np.clip(a_mark + a_car + a_lip, 0, 1)
    c_mark, c_car, c_lip = np.array((88, 32, 10.)), np.array((150, 62, 14.)), np.array((255, 204, 140.))
    rgb = (c_mark * a_mark[..., None] + c_car * a_car[..., None] + c_lip * a_lip[..., None]) / np.maximum(a, 1e-3)[..., None]
    a = a * m
    return np.dstack([rgb, a * 255]).astype(np.uint8)


def sauce(alpha, seed):
    """The sauce the bottle leaves (reference: dark glossy blobs and drips): 4 irregular smears (2-3 overlapping
    circles each), one short drip, a white gloss spot on each, inside the food."""
    h, w = alpha.shape
    rnd = random.Random(seed)
    m = inner_mask(alpha, 16)
    ys, xs = np.nonzero(m > .5)
    if len(xs) == 0:
        return np.zeros((h, w, 4), np.uint8)
    size = max(xs.max() - xs.min(), ys.max() - ys.min())
    S = SS
    blob = Image.new("L", (w * S, h * S), 0)
    gloss = Image.new("L", (w * S, h * S), 0)
    d, g = ImageDraw.Draw(blob), ImageDraw.Draw(gloss)
    for k in range(4):
        i = rnd.randrange(len(xs))
        cx, cy = xs[i] * S, ys[i] * S
        r = size * rnd.uniform(.06, .095) * S
        for j in range(3):
            ox, oy = rnd.uniform(-1, 1) * r * .7, rnd.uniform(-.5, .5) * r * .6
            rr = r * rnd.uniform(.6, 1.0)
            d.ellipse([cx + ox - rr, cy + oy - rr * .8, cx + ox + rr, cy + oy + rr * .8], fill=255)
        if k == 0:
            Ld = size * .13 * S
            d.rounded_rectangle([cx - r * .38, cy, cx + r * .38, cy + Ld], radius=r * .38, fill=255)
            d.ellipse([cx - r * .5, cy + Ld - r * .5, cx + r * .5, cy + Ld + r * .5], fill=255)
        g.ellipse([cx - r * .6, cy - r * .55, cx - r * .05, cy - r * .2], fill=255)
    blob = np.asarray(blob.resize((w, h), Image.LANCZOS).filter(ImageFilter.GaussianBlur(.8))).astype(float) / 255
    gloss = np.asarray(gloss.resize((w, h), Image.LANCZOS).filter(ImageFilter.GaussianBlur(1.4))).astype(float) / 255
    gloss = gloss * blob
    # thicker in the middle of a smear (darker), thinner at its edge (more see-through, redder)
    core = np.asarray(Image.fromarray((blob * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(4))).astype(float) / 255
    base = np.array((128, 44, 14.)) * (1 - core[..., None]) + np.array((78, 24, 8.)) * core[..., None]
    rgb = base * (1 - gloss[..., None] * .8) + np.array((255, 238, 224.)) * gloss[..., None] * .8
    a = np.clip(blob * (.72 + core * .25), 0, 1) * np.clip(m * 1.4, 0, 1)
    return np.dstack([rgb, a * 255]).astype(np.uint8)


def main():
    save(flame(80, 220, -.25, 1), "flame_spike_a.png")
    save(flame(80, 220, .3, 2), "flame_spike_b.png")
    save(spark(32), "spark_dot.png")
    save(ring(128, 5), "sizzle_ring.png")
    for k, rel in enumerate(FOODS):
        src = Image.open(os.path.join(ART, rel)).convert("RGBA")
        a = np.asarray(src)[..., 3]
        stem = os.path.splitext(os.path.basename(rel))[0]
        s = Image.fromarray(sear(a, k), "RGBA").resize((256, 256), Image.LANCZOS)
        c = Image.fromarray(sauce(a, 100 + k), "RGBA").resize((256, 256), Image.LANCZOS)
        save(s, f"sear/{stem}.png")
        save(c, f"sauce/{stem}.png")
        # preview: food, seared, seared + sauced
        prev = []
        for layers in ((), (s,), (s, c)):
            im = src.resize((256, 256), Image.LANCZOS).copy()
            for L in layers:
                im.alpha_composite(L)
            prev.append(im)
        sheet = Image.new("RGBA", (768, 256), (40, 36, 34, 255))
        for i, im in enumerate(prev):
            sheet.alpha_composite(im, (i * 256, 0))
        os.makedirs(os.path.join(ROOT, "Screenshots", "aaron", "cookfx"), exist_ok=True)
        sheet.save(os.path.join(ROOT, "Screenshots", "aaron", "cookfx", f"{stem}.png"))


if __name__ == "__main__":
    main()
