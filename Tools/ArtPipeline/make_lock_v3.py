"""Locked tray v3 (user 2026-12-05: "keep these items but the assets can be better ... too low quality, visibility is
confusing"). Same pieces as before (cover, chains, padlock + the food that opens it), redrawn crisp at 4x:
  Generated/lock_glass_v3.png    360x1540 smoked-glass cover for the tray (2x of GrillView 180x770)
  Generated/lock_chains_v3.png   360x1540 three bands of small steel chain links
  Generated/lock_padlock_v3.png  428x468  gold padlock with a white window on a dark backing; the food (or the countdown) sits in it
NEW files; lock_chains_v2.png is kept.
"""
import math
import os
from PIL import Image, ImageDraw, ImageFilter, ImageChops

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
GEN = os.path.join(ROOT, "Assets", "GrillSort", "Art", "Generated")
K = 4
OUTLINE = (38, 42, 60, 255)


def save(img, name, size):
    img.resize(size, Image.LANCZOS).save(os.path.join(GEN, name))
    print("wrote", name)


def vgrad(w, h, top, bot):
    g = Image.new("RGBA", (w, h))
    d = ImageDraw.Draw(g)
    for y in range(h):
        t = y / max(1, h - 1)
        d.line((0, y, w, y), fill=tuple(int(top[i] + (bot[i] - top[i]) * t) for i in range(len(top))))
    return g


# ---------------------------------------------------------------------------------------------------- glass cover
def glass():
    W, H = 360 * K, 1540 * K
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    inset, r = 30 * K, 34 * K
    m = Image.new("L", (W, H), 0)
    ImageDraw.Draw(m).rounded_rectangle((inset, inset, W - inset, H - inset), radius=r, fill=255)
    body = vgrad(W, H, (40, 32, 54, 200), (24, 18, 34, 215))     # smoked plum glass, food still faintly visible
    img.paste(body, (0, 0), m)
    # two soft diagonal glare streaks
    gl = Image.new("L", (W, H), 0)
    gd = ImageDraw.Draw(gl)
    for x0, wd, a in ((-.1, .16, 46), (.22, .06, 34)):
        for y0 in (0.0, .5):
            pts = [(W * x0, H * y0 + W * .9), (W * (x0 + wd), H * y0 + W * .9), (W * (x0 + wd + .9), H * y0), (W * (x0 + .9), H * y0)]
            gd.polygon(pts, fill=a)
    gl = gl.filter(ImageFilter.GaussianBlur(3 * K))
    gl = Image.composite(gl, Image.new("L", (W, H), 0), m)
    img.paste(Image.new("RGBA", (W, H), (255, 255, 255, 255)), (0, 0), Image.eval(gl, lambda v: v))
    img.alpha_composite(Image.new("RGBA", (W, H), (0, 0, 0, 0)))
    # light inner rim
    rim = Image.new("L", (W, H), 0)
    rd = ImageDraw.Draw(rim)
    rd.rounded_rectangle((inset, inset, W - inset, H - inset), radius=r, outline=110, width=4 * K)
    img.paste(Image.new("RGBA", (W, H), (200, 190, 230, 255)), (0, 0), rim)
    save(img, "lock_glass_v3.png", (360, 1540))


# ------------------------------------------------------------------------------------------------------- chains
def link(img, cx, cy, ang, L, T, face):
    """One steel link centred at (cx, cy) along angle ang. face: seen flat (an oval ring), else edge-on (a bar)."""
    S = int(L * 1.6)
    tile = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(tile)
    c = S / 2
    o = 3.2 * K                                     # outline width
    if face:
        a, b = L / 2, T / 2
        d.ellipse((c - a - o, c - b - o, c + a + o, c + b + o), fill=OUTLINE)
        steel = vgrad(S, S, (236, 241, 250, 255), (112, 122, 146, 255))
        mk = Image.new("L", (S, S), 0)
        ImageDraw.Draw(mk).ellipse((c - a, c - b, c + a, c + b), fill=255)
        tile.paste(steel, (0, 0), mk)
        # top highlight
        hk = Image.new("L", (S, S), 0)
        ImageDraw.Draw(hk).ellipse((c - a * .7, c - b * .82, c + a * .5, c - b * .3), fill=170)
        tile.paste(Image.new("RGBA", (S, S), (255, 255, 255, 255)), (0, 0), hk.filter(ImageFilter.GaussianBlur(K)))
        # hole
        ha, hb = a - T * .42, b - T * .40
        d = ImageDraw.Draw(tile)
        d.ellipse((c - ha - o, c - hb - o, c + ha + o, c + hb + o), fill=OUTLINE)
        d.ellipse((c - ha, c - hb, c + ha, c + hb), fill=(0, 0, 0, 0))
    else:
        a, b = L / 2, T * .2
        d.rounded_rectangle((c - a - o, c - b - o, c + a + o, c + b + o), radius=b + o, fill=OUTLINE)
        steel = vgrad(S, S, (214, 222, 236, 255), (96, 106, 130, 255))
        mk = Image.new("L", (S, S), 0)
        ImageDraw.Draw(mk).rounded_rectangle((c - a, c - b, c + a, c + b), radius=b, fill=255)
        bar = vgrad(S, S, (0, 0, 0, 0), (0, 0, 0, 0))
        # gradient across the bar's thickness
        g = Image.new("RGBA", (S, S))
        gd = ImageDraw.Draw(g)
        for y in range(int(c - b), int(c + b) + 1):
            t = (y - (c - b)) / max(1, 2 * b)
            v = (int(240 - 150 * t), int(245 - 145 * t), int(252 - 128 * t), 255)
            gd.line((0, y, S, y), fill=v)
        tile.paste(g, (0, 0), mk)
    tile = tile.rotate(-ang, resample=Image.BICUBIC, expand=False)
    img.alpha_composite(tile, (int(cx - S / 2), int(cy - S / 2)))


def chains():
    W, H = 360 * K, 1540 * K
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    # small shadow layer first so the chain sits on the glass
    L, T, step = 84 * K, 54 * K, 60 * K
    bands = [(.20, -22), (.485, 22), (.80, -22)]
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for fy, ang in bands:
        a = math.radians(ang)
        dx, dy = math.cos(a), math.sin(a)
        span = (W + 140 * K) / math.cos(a)
        n = int(span / step) + 1
        cx0, cy0 = W / 2, H * fy
        links = []
        for i in range(n):
            s = (i - (n - 1) / 2) * step
            links.append((cx0 + dx * s, cy0 + dy * s, i % 2 == 0))
        for x, y, face in links:          # edge-on links under, flat links on top (they read as interlocked)
            if not face: link(layer, x, y, ang, L, T, False)
        for x, y, face in links:
            if face: link(layer, x, y, ang, L, T, True)
    shadow = Image.new("RGBA", (W, H), (10, 6, 18, 0))
    sa = layer.split()[3].filter(ImageFilter.GaussianBlur(5 * K)).point(lambda v: int(v * .55))
    shadow.putalpha(sa)
    img.alpha_composite(shadow, (0, 8 * K))
    img.alpha_composite(layer)
    save(img, "lock_chains_v3.png", (360, 1540))


# ------------------------------------------------------------------------------------------------------ padlock
def padlock():
    w, h = 170 * K, 190 * K
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    o = 6 * K
    # shackle: a thick steel U
    cx, top, sw, th = w / 2, 8 * K, 54 * K, 20 * K
    box = (cx - sw - th / 2, top, cx + sw + th / 2, top + 2 * sw + th)
    d.arc((box[0] - o, box[1] - o, box[2] + o, box[3] + o), 180, 360, fill=OUTLINE, width=int(th + 2 * o))
    for x in (cx - sw, cx + sw):
        d.rectangle((x - th / 2 - o, top + sw + th / 2, x + th / 2 + o, 100 * K), fill=OUTLINE)
    sh = Image.new("L", (w, h), 0)
    sd = ImageDraw.Draw(sh)
    sd.arc(box, 180, 360, fill=255, width=int(th))
    for x in (cx - sw, cx + sw):
        sd.rectangle((x - th / 2, top + sw + th / 2, x + th / 2, 100 * K), fill=255)
    img.paste(vgrad(w, h, (240, 244, 252, 255), (120, 128, 150, 255)), (0, 0), sh)
    hl = Image.new("L", (w, h), 0)
    ImageDraw.Draw(hl).arc((box[0] + th * .3, box[1] + th * .3, box[2] - th * .3, box[3] - th * .3), 200, 300, fill=200, width=int(th * .3))
    img.paste(Image.new("RGBA", (w, h), (255, 255, 255, 255)), (0, 0), hl.filter(ImageFilter.GaussianBlur(K)))
    # body
    bx0, by0, bx1, by1, r = 6 * K, 70 * K, w - 6 * K, h - 4 * K, 34 * K
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((bx0 - o + 6 * K, by0 - o, bx1 + o - 6 * K, by1 + 0), radius=r + o, fill=OUTLINE)
    d.rounded_rectangle((bx0, by0, bx1, by1), radius=r, fill=OUTLINE)
    m = Image.new("L", (w, h), 0)
    ImageDraw.Draw(m).rounded_rectangle((bx0 + o, by0 + o, bx1 - o, by1 - o), radius=r - o, fill=255)
    img.paste(vgrad(w, h, (186, 92, 18, 255), (186, 92, 18, 255)), (0, 0), m)           # dark lip
    m2 = Image.new("L", (w, h), 0)
    ImageDraw.Draw(m2).rounded_rectangle((bx0 + o, by0 + o, bx1 - o, by1 - o - 12 * K), radius=r - o, fill=255)
    face = Image.new("RGBA", (w, h))
    face.paste(vgrad(w, int(by1 - by0), (255, 222, 92, 255), (247, 152, 22, 255)), (0, int(by0)))
    img.paste(face, (0, 0), m2)
    # soft top gloss band
    g = Image.new("L", (w, h), 0)
    ImageDraw.Draw(g).rounded_rectangle((bx0 + o + 10 * K, by0 + o + 6 * K, bx1 - o - 10 * K, by0 + o + 22 * K), radius=8 * K, fill=120)
    img.paste(Image.new("RGBA", (w, h), (255, 246, 210, 255)), (0, 0), g.filter(ImageFilter.GaussianBlur(2 * K)))
    # rivets
    for x in (bx0 + 22 * K, bx1 - 22 * K):
        for y in (by0 + 22 * K,):
            d.ellipse((x - 6 * K, y - 6 * K, x + 6 * K, y + 6 * K), fill=(150, 72, 14, 255))
            d.ellipse((x - 4 * K, y - 5 * K, x + 3 * K, y + 1 * K), fill=(255, 232, 150, 255))
    # white window for the food / countdown (v3b, user 2026-12-05 "still confusing": the cream window made yellow food
    # vanish into the gold lock; pure white + a dark ring keeps every food readable)
    wx, wy, wr = cx, 128 * K, 52 * K
    d.ellipse((wx - wr - o, wy - wr - o, wx + wr + o, wy + wr + o), fill=(96, 42, 8, 255))
    d.ellipse((wx - wr, wy - wr, wx + wr, wy + wr), fill=(255, 255, 255, 255))
    sh = Image.new("L", (w, h), 0)      # soft inner shadow at the top of the window
    ImageDraw.Draw(sh).ellipse((wx - wr, wy - wr, wx + wr, wy + wr), fill=70)
    ImageDraw.Draw(sh).ellipse((wx - wr + 2 * K, wy - wr + 9 * K, wx + wr - 2 * K, wy + wr + 6 * K), fill=0)
    img.paste(Image.new("RGBA", (w, h), (150, 120, 90, 255)), (0, 0), sh.filter(ImageFilter.GaussianBlur(2 * K)))
    # dark backing behind the whole padlock (also fills the shackle hole), so no food behind it shows through
    P = 22 * K
    out = Image.new("RGBA", (w + 2 * P, h + 2 * P), (0, 0, 0, 0))
    bk = Image.new("L", out.size, 0)
    bd = ImageDraw.Draw(bk)
    bd.rounded_rectangle((P - 6 * K, P + 60 * K, P + w + 6 * K, P + h + 8 * K), radius=46 * K, fill=235)
    bd.ellipse((P + cx - sw - th - 8 * K, P - 4 * K, P + cx + sw + th + 8 * K, P + 2 * sw + 2 * th), fill=235)
    bk = bk.filter(ImageFilter.GaussianBlur(7 * K))
    back = Image.new("RGBA", out.size, (22, 16, 32, 255))
    back.putalpha(bk)
    out.alpha_composite(back)
    out.alpha_composite(img, (P, P))
    save(out, "lock_padlock_v3.png", (out.width // (K // 2), out.height // (K // 2)))


if __name__ == "__main__":
    glass()
    chains()
    padlock()


# ------------------------------------------------------------------------------------------------- padlock v4
def padlock_v4():
    """v4 (user 2026-12-05: "lock icon can be better"): Skewer Jam-style chunky padlock. Steel shackle with a round
    tube shading, a bevelled gold body (light top edge, darker bottom bevel, soft gloss), the white food window and a
    small keyhole under it, on a dark soft backing. Generated/lock_padlock_v4.png 428x488 (2x of 214x244); the window
    centre is 30 px below the sprite centre at 1x."""
    w, h = 170 * K, 200 * K
    P = 22 * K
    W, H = w + 2 * P, h + 2 * P
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    cx = W / 2
    o = 6 * K
    # dark soft backing (hides the food behind, fills the shackle hole)
    bk = Image.new("L", (W, H), 0)
    bd = ImageDraw.Draw(bk)
    bd.rounded_rectangle((P - 4 * K, P + 66 * K, W - P + 4 * K, H - P + 8 * K), radius=50 * K, fill=235)
    bd.ellipse((cx - 80 * K, P - 6 * K, cx + 80 * K, P + 150 * K), fill=235)
    back = Image.new("RGBA", (W, H), (22, 16, 32, 255))
    back.putalpha(bk.filter(ImageFilter.GaussianBlur(7 * K)))
    img.alpha_composite(back)
    # shackle: steel tube (outline, then bands light->dark across the tube)
    sw, th, top = 50 * K, 24 * K, P + 6 * K
    box = (cx - sw - th / 2, top, cx + sw + th / 2, top + 2 * sw + th)
    leg_end = P + 96 * K
    d = ImageDraw.Draw(img)
    d.arc((box[0] - o, box[1] - o, box[2] + o, box[3] + o), 180, 360, fill=OUTLINE, width=int(th + 2 * o))
    for x in (cx - sw, cx + sw):
        d.rectangle((x - th / 2 - o, top + sw + th / 2, x + th / 2 + o, leg_end), fill=OUTLINE)
    sh = Image.new("L", (W, H), 0)
    sd = ImageDraw.Draw(sh)
    sd.arc(box, 180, 360, fill=255, width=int(th))
    for x in (cx - sw, cx + sw):
        sd.rectangle((x - th / 2, top + sw + th / 2, x + th / 2, leg_end), fill=255)
    img.paste(vgrad(W, H, (244, 247, 252, 255), (118, 126, 150, 255)), (0, 0), sh)
    hl = Image.new("L", (W, H), 0)
    ImageDraw.Draw(hl).arc((box[0] + th * .28, box[1] + th * .28, box[2] - th * .28, box[3] - th * .28), 195, 300, fill=230, width=int(th * .26))
    img.paste(Image.new("RGBA", (W, H), (255, 255, 255, 255)), (0, 0), hl.filter(ImageFilter.GaussianBlur(1.2 * K)))
    d = ImageDraw.Draw(img)
    # body
    bx0, by0, bx1, by1, r = P + 4 * K, P + 74 * K, W - P - 4 * K, H - P - 2 * K, 36 * K
    d.rounded_rectangle((bx0 - o, by0 - o, bx1 + o, by1 + o), radius=r + o, fill=OUTLINE)
    body = Image.new("L", (W, H), 0)
    ImageDraw.Draw(body).rounded_rectangle((bx0, by0, bx1, by1), radius=r, fill=255)
    img.paste(Image.new("RGBA", (W, H), (196, 104, 14, 255)), (0, 0), body)             # bottom bevel colour
    face = Image.new("L", (W, H), 0)
    ImageDraw.Draw(face).rounded_rectangle((bx0 + 5 * K, by0 + 4 * K, bx1 - 5 * K, by1 - 14 * K), radius=r - 6 * K, fill=255)
    face = face.filter(ImageFilter.GaussianBlur(1.5 * K))
    img.paste(vgrad(W, H, (255, 226, 104, 255), (246, 160, 26, 255)), (0, 0), face)
    # upper edge light + soft gloss band
    lt = Image.new("L", (W, H), 0)
    ImageDraw.Draw(lt).rounded_rectangle((bx0 + 3 * K, by0 + 2 * K, bx1 - 3 * K, by0 + 16 * K), radius=10 * K, fill=170)
    img.paste(Image.new("RGBA", (W, H), (255, 246, 196, 255)), (0, 0), ImageChops.multiply(lt.filter(ImageFilter.GaussianBlur(2.5 * K)), face))
    # white window with a dark ring and a soft inner shadow
    wx, wy, wr = cx, by0 + 46 * K, 40 * K
    d = ImageDraw.Draw(img)
    d.ellipse((wx - wr - 7 * K, wy - wr - 7 * K, wx + wr + 7 * K, wy + wr + 7 * K), fill=(150, 72, 10, 255))
    d.ellipse((wx - wr - 3 * K, wy - wr - 3 * K, wx + wr + 3 * K, wy + wr + 3 * K), fill=(96, 42, 8, 255))
    d.ellipse((wx - wr, wy - wr, wx + wr, wy + wr), fill=(255, 255, 255, 255))
    ish = Image.new("L", (W, H), 0)
    ImageDraw.Draw(ish).ellipse((wx - wr, wy - wr, wx + wr, wy + wr), fill=80)
    ImageDraw.Draw(ish).ellipse((wx - wr + 2 * K, wy - wr + 9 * K, wx + wr - 2 * K, wy + wr + 6 * K), fill=0)
    img.paste(Image.new("RGBA", (W, H), (150, 120, 90, 255)), (0, 0), ish.filter(ImageFilter.GaussianBlur(2 * K)))
    # keyhole under the window
    ky = by1 - 21 * K
    d.ellipse((cx - 6 * K, ky - 9 * K, cx + 6 * K, ky + 3 * K), fill=(110, 48, 8, 255))
    d.polygon([(cx - 4 * K, ky), (cx + 4 * K, ky), (cx + 2.5 * K, ky + 9 * K), (cx - 2.5 * K, ky + 9 * K)], fill=(110, 48, 8, 255))
    img.resize((W // (K // 2), H // (K // 2)), Image.LANCZOS).save(os.path.join(GEN, "lock_padlock_v4.png"))
    print("wrote lock_padlock_v4.png", "window offset", (H / 2 - wy) / K)


if __name__ == "__main__":
    padlock_v4()
