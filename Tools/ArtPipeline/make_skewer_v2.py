# Skewer v2 (user 2026-12-04: "this stick can also be better"). Same size and ring position as Board/skewer_cartoon.png
# (97x1869, ring on top, stick ~43 wide) so it drops into GrillView and the order bubbles unchanged.
# Look: round bamboo (cylinder shading, light centre highlight, soft grain), bamboo nodes, a sharpened darker tip,
# a glossy steel ring with a small wooden collar. Drawn in code at 4x, downsampled. New file:
# Assets/GrillSort/Art/V2/Board/skewer_v2.png.  Usage: python -I Tools/ArtPipeline/make_skewer_v2.py
import os, random
from PIL import Image, ImageDraw, ImageFilter
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "GrillSort", "Art", "V2", "Board", "skewer_v2.png")
W, H, S = 97, 1869, 4
SW = 40                      # stick width
RING_BOT = 150               # stick starts under the ring
TIP = 150                    # sharpened length

def cyl(x, c0, c1, c2):
    """Cylinder shading across the stick: dark edge -> light centre-left highlight -> dark edge."""
    t = x  # 0..1
    if t < .38: k = t / .38; return tuple(round(c0[i] + (c1[i] - c0[i]) * k) for i in range(3))
    k = (t - .38) / .62; return tuple(round(c1[i] + (c2[i] - c1[i]) * k) for i in range(3))

def main():
    big = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0))
    sw, cx = SW * S, W * S / 2
    x0 = cx - sw / 2
    y0, y1 = RING_BOT * S, H * S
    # stick body, column by column (cylinder), with a tapered tip
    body = Image.new("RGBA", big.size, (0, 0, 0, 0)); px = body.load()
    rnd = random.Random(7)
    grain = [rnd.uniform(-1, 1) for _ in range(sw)]
    for y in range(y0, y1):
        tipk = max(0.0, (y - (y1 - TIP * S)) / (TIP * S))          # 0 above the tip, 1 at the point
        half = sw / 2 * (1 - tipk ** 1.2) + S * .6 * (1 - tipk)
        if half < .5: continue
        for x in range(int(cx - half), int(cx + half) + 1):
            u = (x - (cx - half)) / max(1, 2 * half)
            c = cyl(u, (168, 108, 46), (250, 214, 140), (150, 94, 40))
            g = grain[min(sw - 1, int(u * (sw - 1)))]
            c = tuple(max(0, min(255, round(v + g * 10))) for v in c)
            if tipk > 0: c = tuple(round(v * (1 - .32 * tipk)) for v in c)   # the cut point is darker
            px[x, y] = c + (255,)
    big.alpha_composite(body)
    d = ImageDraw.Draw(big)
    # outline
    ol = Image.new("L", big.size, 0); ol.paste(body.getchannel("A").filter(ImageFilter.MaxFilter(9)), (0, 0))
    outline = Image.new("RGBA", big.size, (112, 64, 24, 255)); outline.putalpha(ol)
    out = Image.new("RGBA", big.size, (0, 0, 0, 0)); out.alpha_composite(outline); out.alpha_composite(big)
    big = out; d = ImageDraw.Draw(big)
    # bamboo nodes
    for ny in (520, 1040):
        y = ny * S
        d.rounded_rectangle([x0 - 3 * S, y - 7 * S, x0 + sw + 3 * S, y + 7 * S], radius=6 * S, fill=(196, 140, 66, 255), outline=(112, 64, 24, 255), width=3 * S)
        d.line([(x0 + 2 * S, y - 1 * S), (x0 + sw - 2 * S, y - 1 * S)], fill=(126, 78, 30, 255), width=3 * S)
        d.line([(x0 + 6 * S, y - 5 * S), (x0 + sw * .45, y - 5 * S)], fill=(248, 214, 150, 255), width=2 * S)
    # long soft highlight down the stick
    hl = Image.new("RGBA", big.size, (0, 0, 0, 0)); hd = ImageDraw.Draw(hl)
    hd.rounded_rectangle([cx - sw * .22, y0 + 30 * S, cx - sw * .08, y1 - (TIP + 40) * S], radius=3 * S, fill=(255, 246, 214, 120))
    big.alpha_composite(hl.filter(ImageFilter.GaussianBlur(2 * S)))
    # wooden collar under the ring
    d.rounded_rectangle([x0 - 6 * S, (RING_BOT - 14) * S, x0 + sw + 6 * S, (RING_BOT + 16) * S], radius=10 * S,
                        fill=(150, 92, 40, 255), outline=(96, 54, 20, 255), width=3 * S)
    d.rounded_rectangle([x0 - 2 * S, (RING_BOT - 10) * S, x0 + sw + 2 * S, (RING_BOT + 2) * S], radius=6 * S, fill=(196, 132, 64, 255))
    # glossy steel ring
    r_out, r_in, rc = 44 * S, 26 * S, (cx, 64 * S)
    d.ellipse([rc[0] - r_out - 4 * S, rc[1] - r_out - 4 * S, rc[0] + r_out + 4 * S, rc[1] + r_out + 4 * S], fill=(70, 78, 92, 255))
    ring = Image.new("RGBA", big.size, (0, 0, 0, 0)); rd = ImageDraw.Draw(ring)
    for i in range(r_out - r_in):
        t = i / (r_out - r_in)
        c = tuple(round(a + (b - a) * t) for a, b in zip((150, 160, 176), (236, 242, 250)))
        rd.ellipse([rc[0] - r_out + i, rc[1] - r_out + i, rc[0] + r_out - i, rc[1] + r_out - i], outline=c + (255,), width=2)
    big.alpha_composite(ring)
    d = ImageDraw.Draw(big)
    d.ellipse([rc[0] - r_in, rc[1] - r_in, rc[0] + r_in, rc[1] + r_in], fill=(70, 78, 92, 255))
    d.ellipse([rc[0] - r_in + 4 * S, rc[1] - r_in + 4 * S, rc[0] + r_in - 4 * S, rc[1] + r_in - 4 * S], fill=(0, 0, 0, 0))
    d.arc([rc[0] - r_out + 8 * S, rc[1] - r_out + 8 * S, rc[0] + r_out - 8 * S, rc[1] + r_out - 8 * S], 200, 290, fill=(255, 255, 255, 230), width=5 * S)
    # ring stem into the collar
    d.rounded_rectangle([cx - 9 * S, rc[1] + r_out - 2 * S, cx + 9 * S, (RING_BOT - 12) * S], radius=4 * S, fill=(150, 160, 176, 255), outline=(70, 78, 92, 255), width=3 * S)
    big.resize((W, H), Image.LANCZOS).save(OUT, optimize=True)
    prev = big.resize((W, H), Image.LANCZOS).crop((0, 0, W, 700)).resize((W * 2, 1400))
    tip = big.resize((W, H), Image.LANCZOS).crop((0, H - 300, W, H)).resize((W * 2, 600))
    p = Image.new("RGBA", (W * 4 + 40, 1400), (238, 222, 200, 255)); p.alpha_composite(prev, (0, 0)); p.alpha_composite(tip, (W * 2 + 40, 0))
    p.save(os.path.join(ROOT, "Build", "Shots", "skewer_v2_preview.png"))
    print("ok")

main()
