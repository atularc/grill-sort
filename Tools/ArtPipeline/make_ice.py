"""Ice art for the frozen tray (iKame Level Curve L30, 2026-12-01). New files only, nothing is overwritten.

  ice_sheet.png  a see-through frosty slab drawn over a frozen tray (same aspect as the grill, 180 x 770 design px)
  snowflake.png  white six-armed snowflake with a blue edge, for the ice sign

Run:  python -I Tools/ArtPipeline/make_ice.py   (from the project root)
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join("Assets", "GrillSort", "Art", "Generated")


def save(img, name):
    path = os.path.join(OUT, name)
    if os.path.exists(path) and os.environ.get("OVERWRITE") != "1":
        print("exists, skipped (OVERWRITE=1 to replace):", path)
        return
    img.save(path)
    print("wrote", path, img.size)


def ice_sheet(w=360, h=1540, r=56):
    # body: pale cyan, clearer in the middle, frostier toward the edges
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    dx = np.minimum(xx, w - 1 - xx) / (w * .5)
    dy = np.minimum(yy, h - 1 - yy) / (h * .5)
    edge = 1 - np.clip(np.minimum(dx * 1.6, dy * 6), 0, 1)          # 1 at the rim, 0 inside
    noise = np.array(Image.effect_noise((w // 8, h // 8), 40).resize((w, h), Image.BICUBIC), np.float32) / 255
    alpha = .42 + .38 * edge + .12 * (noise - .5)
    col = np.zeros((h, w, 4), np.float32)
    col[..., 0] = 205 + 40 * edge
    col[..., 1] = 236 + 19 * edge
    col[..., 2] = 255
    col[..., 3] = np.clip(alpha, 0, 1) * 255
    img = Image.fromarray(col.astype(np.uint8), "RGBA")

    # rounded-rect mask
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, w - 1, h - 1], r, fill=255)
    img.putalpha(Image.fromarray((np.array(img.getchannel("A"), np.float32) * (np.array(mask, np.float32) / 255)).astype(np.uint8)))

    # glossy diagonal streaks + a bright rim + a few cracks
    over = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(over)
    for y0, t in ((180, 34), (330, 14), (900, 26), (1080, 10)):
        d.polygon([(0, y0), (w, y0 - w * .55), (w, y0 - w * .55 + t), (0, y0 + t)], fill=(255, 255, 255, 120))
    d.rounded_rectangle([5, 5, w - 6, h - 6], r - 4, outline=(255, 255, 255, 220), width=7)
    d.rounded_rectangle([14, 14, w - 15, h - 15], r - 10, outline=(150, 205, 240, 150), width=3)
    rng = np.random.default_rng(7)
    for cx, cy in ((w * .7, h * .28), (w * .3, h * .62), (w * .62, h * .83)):
        for _ in range(4):
            ang = rng.uniform(0, math.tau)
            pts = [(cx, cy)]
            for _ in range(3):
                ang += rng.uniform(-.6, .6)
                ln = rng.uniform(28, 60)
                pts.append((pts[-1][0] + math.cos(ang) * ln, pts[-1][1] + math.sin(ang) * ln))
            d.line(pts, fill=(255, 255, 255, 190), width=3)
    over = over.filter(ImageFilter.GaussianBlur(1.2))
    out = Image.alpha_composite(img, over)
    out.putalpha(Image.fromarray(np.minimum(np.array(out.getchannel("A")), np.array(mask)).astype(np.uint8)))
    return out


def snowflake(size=256):
    s = size * 4   # draw big, scale down for smooth edges
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    c = s / 2
    def arms(draw, width, color):
        for k in range(6):
            a = math.radians(90 + k * 60)
            ex, ey = c + math.cos(a) * s * .42, c - math.sin(a) * s * .42
            draw.line([(c, c), (ex, ey)], fill=color, width=width)
            for f in (.45, .7):
                bx, by = c + math.cos(a) * s * .42 * f, c - math.sin(a) * s * .42 * f
                for side in (-1, 1):
                    b = a + side * math.radians(40)
                    draw.line([(bx, by), (bx + math.cos(b) * s * .13, by - math.sin(b) * s * .13)], fill=color, width=width)
        draw.ellipse([c - width, c - width, c + width, c + width], fill=color)
    d = ImageDraw.Draw(img)
    arms(d, 70, (40, 120, 200, 255))     # blue edge
    arms(d, 38, (255, 255, 255, 255))    # white flake
    return img.resize((size, size), Image.LANCZOS)


if __name__ == "__main__":
    if not os.path.isdir(OUT):
        sys.exit("run from the project root (no " + OUT + ")")
    save(ice_sheet(), "ice_sheet.png")
    save(snowflake(), "snowflake.png")
