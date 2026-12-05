"""Pause button v2 (user 2026-12-05: the cream square "looks too formal").
Same cream disc as the booster buttons (Skewer Jam uses one disc style for boosters and pause) with a chunky glossy
orange pause glyph in the booster icons' colours. NEW file: Assets/GrillSort/Art/V2/UI/btn_pause_disc.png.
"""
import os
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
UI = os.path.join(ROOT, "Assets", "GrillSort", "Art", "V2", "UI")
K = 4
SIZE = 156                       # same as disc_booster.png
OUT = os.path.join(UI, "btn_pause_disc.png")

LIGHT, DARK = (255, 206, 92), (247, 136, 8)       # icon_undo face top -> bottom
LINE = (122, 50, 12)                              # dark brown outline
HI = (255, 240, 190)


def bar(w, h):
    """One rounded bar: outline, vertical gradient face, soft top highlight."""
    W, H = w * K, h * K
    o = 7 * K
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    m = Image.new("L", (W, H), 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, W - 1, H - 1), radius=W // 2, fill=255)
    im.paste(Image.new("RGBA", (W, H), LINE + (255,)), (0, 0), m)
    face = Image.new("RGBA", (W, H))
    fd = ImageDraw.Draw(face)
    for y in range(H):
        t = y / (H - 1)
        fd.line((0, y, W, y), fill=tuple(int(LIGHT[i] + (DARK[i] - LIGHT[i]) * t) for i in range(3)) + (255,))
    fm = Image.new("L", (W, H), 0)
    ImageDraw.Draw(fm).rounded_rectangle((o, o, W - 1 - o, H - 1 - o), radius=(W - 2 * o) // 2, fill=255)
    im.paste(face, (0, 0), fm)
    # glossy streak on the upper left of the bar
    hm = Image.new("L", (W, H), 0)
    hw = (W - 2 * o) * .34
    ImageDraw.Draw(hm).rounded_rectangle((o + 5 * K, o + 6 * K, o + 5 * K + hw, H * .55), radius=int(hw / 2), fill=200)
    hm = hm.filter(ImageFilter.GaussianBlur(1.5 * K))
    im.paste(Image.new("RGBA", (W, H), HI + (255,)), (0, 0), hm)
    return im


def main():
    disc = Image.open(os.path.join(UI, "disc_booster.png")).convert("RGBA").resize((SIZE * K, SIZE * K), Image.LANCZOS)
    bw, bh, gap = 34, 76, 16
    b = bar(bw, bh)
    cx, cy = SIZE * K // 2, int(SIZE * K * .47)        # the disc face sits a little above its lip
    # soft drop shadow under the glyph
    sh = Image.new("RGBA", disc.size, (0, 0, 0, 0))
    for sx in (-1, 1):
        x = cx + sx * (gap + bw) * K // 2 - bw * K // 2
        sh.alpha_composite(Image.new("RGBA", b.size, (90, 45, 10, 110)), (x, cy - bh * K // 2 + 5 * K))
    sm = Image.new("L", disc.size, 0)
    for sx in (-1, 1):
        x = cx + sx * (gap + bw) * K // 2 - bw * K // 2
        ImageDraw.Draw(sm).rounded_rectangle((x, cy - bh * K // 2 + 5 * K, x + bw * K, cy + bh * K // 2 + 5 * K), radius=bw * K // 2, fill=110)
    sm = sm.filter(ImageFilter.GaussianBlur(3 * K))
    disc.paste(Image.new("RGBA", disc.size, (90, 45, 10, 255)), (0, 0), Image.composite(sm, Image.new("L", disc.size, 0), sm))
    disc = Image.alpha_composite(disc, Image.new("RGBA", disc.size, (0, 0, 0, 0)))
    for sx in (-1, 1):
        x = cx + sx * (gap + bw) * K // 2 - bw * K // 2
        disc.alpha_composite(b, (x, cy - bh * K // 2))
    disc.resize((SIZE, SIZE), Image.LANCZOS).save(OUT)
    print("wrote", OUT)


if __name__ == "__main__":
    main()
