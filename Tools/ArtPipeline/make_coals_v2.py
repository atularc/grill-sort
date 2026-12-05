"""Coals v2 (user 2026-12-05: "the coals can be better, check all references").
References (Research/ArtRef): Satay Grill and Skewer Jam both use clean, matte charcoal briquettes in a tidy diagonal
lattice, almost black, with a few glowing ember gaps between them; nothing busy, so the food stays the hero.
Drawn in code at 4x inside the wood tray frame, split in layers like the old grill (Aaron: the glow on its own layer,
gentle flicker + ember shimmer, always visible):
  Generated/tray_coal_bed.png       glowing bed under the briquettes (breathes)
  Generated/tray_coal_dim_bed.png   the same, a little darker (unfinished trays)
  Generated/tray_coal_hot_a/b.png   brighter ember patches, pulsed out of step
  Generated/tray_coal_helper.png    helper tray: same briquettes on a cold ash bed (one picture)
  Generated/tray_coal_front.png     wood frame + briquettes + thin steel bars, gaps cut out so the glow shows
All 360x1540 (2x of GrillView 180x770). NEW files.
"""
import math
import os
import random
from PIL import Image, ImageDraw, ImageFilter, ImageChops

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
GEN = os.path.join(ROOT, "Assets", "GrillSort", "Art", "Generated")
WOOD = os.path.join(ROOT, "Assets", "GrillSort", "Art", "V2", "Board", "tray_wood.png")
SIZE = (360, 1540)
K = 3
WOOD_IN = (50, 73, 309, 1418)      # opening of the wood tray
RADIUS = 12
PAD = 10


def opening(scale=1, grow=0):
    m = Image.new("L", (SIZE[0] * scale, SIZE[1] * scale), 0)
    x0, y0, x1, y1 = [v * scale for v in WOOD_IN]
    g = grow * scale
    ImageDraw.Draw(m).rounded_rectangle((x0 - g, y0 - g, x1 + g, y1 + g), radius=(RADIUS + grow) * scale, fill=255)
    return m


def briquettes(rng):
    """Diagonal lattice of pillow briquettes. Returns (rgba layer, gap mask) at K x."""
    W, H = SIZE[0] * K, SIZE[1] * K
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    cell = 66 * K                 # lattice pitch (2x px): ~5 briquettes across, reads as coals, not a mesh
    s = 52 * K                    # briquette size (gap = cell - s: wide enough to glow at game size)
    half = s / 2
    pts = []
    rows = int(H / (cell * .5)) + 4
    cols = int(W / cell) + 4
    for r in range(-2, rows):
        for c in range(-2, cols):
            cx = c * cell + (cell / 2 if r % 2 else 0)
            cy = r * cell * .5
            pts.append((cx, cy))
    for cx, cy in pts:
        jx, jy = rng.uniform(-2, 2) * K, rng.uniform(-2, 2) * K
        sc = rng.uniform(.93, 1.04)
        hs = half * sc
        tile = Image.new("RGBA", (int(s * 1.6), int(s * 1.6)), (0, 0, 0, 0))
        tc = tile.size[0] / 2
        # pillow = rounded square seen as a diamond
        m = Image.new("L", tile.size, 0)
        ImageDraw.Draw(m).rounded_rectangle((tc - hs * .74, tc - hs * .74, tc + hs * .74, tc + hs * .74), radius=hs * .34, fill=255)
        m = m.rotate(45, resample=Image.BICUBIC)
        base = rng.randint(34, 46)
        # radial pillow shading: lighter centre-top, dark rim
        sh = Image.new("RGBA", tile.size, (0, 0, 0, 0))
        sd = ImageDraw.Draw(sh)
        steps = 18
        for i in range(steps):
            t = i / (steps - 1)
            rr = hs * (1.05 - .8 * t)
            v = int(base * .55 + (base * 1.55 - base * .55) * t)
            sd.ellipse((tc - rr, tc - rr - hs * .18 * t, tc + rr, tc + rr - hs * .18 * t), fill=(v, v, v + 6, 255))
        sh = sh.filter(ImageFilter.GaussianBlur(2 * K))
        body = Image.new("RGBA", tile.size, (0, 0, 0, 0))
        body.paste(sh, (0, 0), m)
        # thin cool highlight on the upper edge, soft dark ring at the bottom
        hl = Image.new("L", tile.size, 0)
        ImageDraw.Draw(hl).rounded_rectangle((tc - hs * .62, tc - hs * .74, tc + hs * .5, tc - hs * .5), radius=hs * .2, fill=90)
        hl = hl.rotate(45, resample=Image.BICUBIC).filter(ImageFilter.GaussianBlur(1.5 * K))
        hl = ImageChops.multiply(hl, m)
        body.paste(Image.new("RGBA", tile.size, (128, 128, 140, 255)), (0, 0), hl)
        # outline
        edge = m.filter(ImageFilter.MaxFilter(5)).point(lambda v: 255 if v > 0 else 0)
        ol = Image.new("RGBA", tile.size, (14, 11, 14, 255))
        ol.putalpha(ImageChops.subtract(edge, m))
        body = Image.alpha_composite(ol, body)
        layer.alpha_composite(body, (int(cx + jx - tc), int(cy + jy - tc)))
    return layer


def glow_bed(rng, dim):
    W, H = SIZE[0] * K, SIZE[1] * K
    bed = Image.new("RGBA", (W, H), (96, 22, 6, 255))
    gl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(gl)
    for _ in range(70):           # warm patches, uneven so the bed never looks like a flat orange sheet
        x, y = rng.uniform(0, W), rng.uniform(0, H)
        r = rng.uniform(40, 110) * K
        gd.ellipse((x - r, y - r * .8, x + r, y + r * .8), fill=(246, 96, 18, rng.randint(150, 230)))
    gl = gl.filter(ImageFilter.GaussianBlur(26 * K))
    bed.alpha_composite(gl)
    core = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    cd = ImageDraw.Draw(core)
    for _ in range(140):          # hot spots
        x, y = rng.uniform(0, W), rng.uniform(0, H)
        r = rng.uniform(10, 26) * K
        cd.ellipse((x - r, y - r, x + r, y + r), fill=(255, 184, 56, rng.randint(150, 235)))
    core = core.filter(ImageFilter.GaussianBlur(9 * K))
    bed.alpha_composite(core)
    if dim:
        bed = Image.blend(bed, Image.new("RGBA", bed.size, (20, 6, 4, 255)), .22)
    return bed


def hot_layer(rng):
    W, H = SIZE[0] * K, SIZE[1] * K
    lay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    for _ in range(40):
        x, y = rng.uniform(0, W), rng.uniform(0, H)
        r = rng.uniform(16, 40) * K
        d.ellipse((x - r, y - r, x + r, y + r), fill=(255, 196, 70, rng.randint(150, 235)))
    return lay.filter(ImageFilter.GaussianBlur(11 * K))


def bars():
    """Thin, low-contrast steel bars (the references show a fine grate, never a busy one)."""
    W, H = SIZE[0] * K, SIZE[1] * K
    lay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    x0, y0, x1, y1 = [v * K for v in WOOD_IN]
    step, th = 62 * K, 7 * K
    y = y0 + step * .6
    while y < y1 - step * .3:
        d.rounded_rectangle((x0 - 4 * K, y - th / 2 - 2 * K, x1 + 4 * K, y + th / 2 + 2 * K), radius=th, fill=(20, 16, 20, 200))
        d.rounded_rectangle((x0 - 4 * K, y - th / 2, x1 + 4 * K, y + th / 2), radius=th / 2, fill=(150, 154, 166, 255))
        d.rounded_rectangle((x0, y - th / 2 + 1 * K, x1, y - th / 2 + 3 * K), radius=K, fill=(222, 226, 236, 255))
        y += step
    return lay


def down(img):
    return img.resize(SIZE, Image.LANCZOS)


def main():
    rng = random.Random(7)
    W, H = SIZE[0] * K, SIZE[1] * K
    hole = opening(K, PAD)
    # front: briquettes (gaps transparent) + inner shadow + bars, clipped to the opening, then the wood frame
    br = briquettes(rng)
    shade = Image.new("L", (W, H), 0)     # inner shadow along the frame edge
    x0, y0, x1, y1 = [v * K for v in WOOD_IN]
    ImageDraw.Draw(shade).rounded_rectangle((x0, y0, x1, y1), radius=RADIUS * K, outline=200, width=22 * K)
    shade = shade.filter(ImageFilter.GaussianBlur(14 * K))
    front = br.copy()
    front.alpha_composite(bars())
    front.putalpha(ImageChops.multiply(front.split()[3], hole))
    sh = Image.new("RGBA", (W, H), (8, 4, 4, 255))
    sh.putalpha(ImageChops.multiply(shade, hole))
    wood = Image.open(WOOD).convert("RGBA")
    frame = wood.copy()
    frame.putalpha(Image.composite(Image.new("L", SIZE, 0), wood.split()[3], opening()))
    out = down(front)
    out.alpha_composite(down(sh))
    out.alpha_composite(frame)
    out.save(os.path.join(GEN, "tray_coal_front.png")); print("wrote tray_coal_front.png")
    # helper tray (no customer, never cooks): the same briquettes, cold grey ash bed, no glow
    cold = Image.new("RGBA", SIZE, (0, 0, 0, 0))
    cb = Image.new("RGBA", SIZE, (30, 29, 33, 255))
    cb.putalpha(opening(1, PAD))
    cold.alpha_composite(cb)
    cold.alpha_composite(out)
    cold.save(os.path.join(GEN, "tray_coal_helper.png")); print("wrote tray_coal_helper.png")
    for dim in (False, True):
        b = glow_bed(random.Random(11), dim)
        b.putalpha(hole)
        name = "tray_coal_dim_bed.png" if dim else "tray_coal_bed.png"
        down(b).save(os.path.join(GEN, name)); print("wrote", name)
    for i, n in enumerate(("a", "b")):
        h = hot_layer(random.Random(100 + i))
        h.putalpha(ImageChops.multiply(h.split()[3], hole))
        down(h).save(os.path.join(GEN, f"tray_coal_hot_{n}.png")); print(f"wrote tray_coal_hot_{n}.png")


if __name__ == "__main__":
    main()
