"""Win-streak / Sizzle Rush art (2026-12-16), drawn in code like the cook flames the user picked.

Writes Assets/GrillSort/Art/V2/Streak/:
  flame.png      cartoon flame (dark outline, red -> orange -> yellow core, gloss), 256x256
  flame_out.png  the same flame burnt out (grey-blue), shown when a streak ends
Run: python -I Tools/ArtPipeline/make_streak_icons.py   (from the repo root)
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(sys.argv[0]))))
OUT = os.path.join(ROOT, "Assets", "GrillSort", "Art", "V2", "Streak")
S = 256
SS = 4  # supersampling
W = S * SS


def catmull(points, steps=24):
    """Closed Catmull-Rom spline through the points (normalised 0..1)."""
    out = []
    n = len(points)
    for i in range(n):
        p0, p1, p2, p3 = (points[(i - 1) % n], points[i], points[(i + 1) % n], points[(i + 2) % n])
        for s in range(steps):
            t = s / steps
            t2, t3 = t * t, t * t * t
            x = .5 * ((2 * p1[0]) + (-p0[0] + p2[0]) * t + (2 * p0[0] - 5 * p1[0] + 4 * p2[0] - p3[0]) * t2 + (-p0[0] + 3 * p1[0] - 3 * p2[0] + p3[0]) * t3)
            y = .5 * ((2 * p1[1]) + (-p0[1] + p2[1]) * t + (2 * p0[1] - 5 * p1[1] + 4 * p2[1] - p3[1]) * t2 + (-p0[1] + 3 * p1[1] - 3 * p2[1] + p3[1]) * t3)
            out.append((x * W, y * W))
    return out


# outer flame: round belly at the bottom, a tall main tip, two side tongues (x right, y down)
OUTER = [
    (.50, .95), (.30, .91), (.17, .78), (.14, .60), (.20, .44), (.24, .30),   # left belly, rising
    (.31, .43), (.36, .34), (.42, .18), (.50, .04),                           # left tongue dip, main tip
    (.60, .20), (.66, .32), (.71, .26), (.78, .16),                            # right tongue
    (.82, .34), (.86, .52), (.85, .70), (.75, .86), (.64, .93),
]
MID = [
    (.50, .90), (.34, .86), (.25, .74), (.25, .60), (.32, .50), (.38, .40),
    (.44, .30), (.50, .20), (.56, .32), (.62, .42), (.69, .40), (.74, .52),
    (.75, .68), (.68, .82),
]
CORE = [
    (.50, .88), (.40, .84), (.35, .74), (.37, .63), (.44, .53), (.50, .42),
    (.56, .53), (.63, .63), (.64, .74), (.59, .84),
]


def mask(points, grow=0):
    m = Image.new("L", (W, W), 0)
    ImageDraw.Draw(m).polygon(catmull(points), fill=255)
    if grow > 0:
        m = m.filter(ImageFilter.MaxFilter(grow * 2 + 1))
    return np.asarray(m, dtype=np.float32) / 255.0


def vgrad(top, bottom):
    y = np.linspace(0, 1, W, dtype=np.float32)[:, None, None]
    return np.asarray(top, np.float32) * (1 - y) + np.asarray(bottom, np.float32) * y * np.ones((1, W, 1), np.float32)


def flame(palette):
    outline, outer_t, outer_b, mid_t, mid_b, core_t, core_b = palette
    m_line = mask(OUTER, grow=6 * SS)
    m_out, m_mid, m_core = mask(OUTER), mask(MID), mask(CORE)
    rgb = np.zeros((W, W, 3), np.float32)
    a = m_line.copy()
    rgb[:] = outline
    for m, col in ((m_out, vgrad(outer_t, outer_b)), (m_mid, vgrad(mid_t, mid_b)), (m_core, vgrad(core_t, core_b))):
        rgb = rgb * (1 - m[..., None]) + col * m[..., None]
    # soft shade on the right edge of the outer flame (cel shading)
    xs = np.linspace(0, 1, W, dtype=np.float32)[None, :]
    shade = np.clip((xs - .62) * 3.2, 0, 1) * m_out * (1 - m_mid) * .28
    rgb *= (1 - shade[..., None])
    # gloss: a white comma on the upper left of the belly
    g = Image.new("L", (W, W), 0)
    ImageDraw.Draw(g).ellipse([W * .25, W * .55, W * .33, W * .75], fill=255)
    g = np.asarray(g.filter(ImageFilter.GaussianBlur(SS * 2)), np.float32) / 255.0 * m_out * .55
    rgb = rgb * (1 - g[..., None]) + 255 * g[..., None]
    img = np.dstack([np.clip(rgb, 0, 255), a * 255]).astype(np.uint8)
    return Image.fromarray(img, "RGBA").resize((S, S), Image.LANCZOS)


HOT = ((110, 24, 8), (236, 52, 24), (255, 104, 30), (255, 140, 34), (255, 178, 40), (255, 236, 120), (255, 214, 70))
COLD = ((52, 58, 74), (130, 140, 160), (150, 160, 178), (170, 178, 194), (186, 194, 208), (214, 220, 230), (200, 206, 218))

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for name, pal in (("flame.png", HOT), ("flame_out.png", COLD)):
        p = os.path.join(OUT, name)
        flame(pal).save(p)
        print("wrote", p)
