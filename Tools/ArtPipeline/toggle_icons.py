"""Chunky toggle icons (sound / music / vibrate) drawn in code: white face, thick dark outline, drop shadow,
a soft cool shade on the lower part. Works at any size; draw big, scale down."""
from PIL import Image, ImageDraw, ImageFilter, ImageChops

N = 1024  # working canvas

def _arc(d, box, a0, a1, w):
    d.arc(box, a0, a1, fill=255, width=w)
    import math
    cx, cy = (box[0] + box[2]) / 2, (box[1] + box[3]) / 2; r = (box[2] - box[0]) / 2 - w / 2
    for a in (a0, a1):
        x, y = cx + r * math.cos(math.radians(a)), cy + r * math.sin(math.radians(a))
        d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), fill=255)

def shape(name):
    m = Image.new("L", (N, N), 0); d = ImageDraw.Draw(m)
    if name == "sound":
        d.rounded_rectangle((90, 380, 300, 644), radius=40, fill=255)
        d.polygon([(240, 400), (480, 190), (480, 834), (240, 624)], fill=255)
        d.rounded_rectangle((420, 170, 520, 854), radius=50, fill=255)
        _arc(d, (380, 292, 800, 732), -46, 46, 92)
        _arc(d, (400, 160, 1010, 864), -50, 50, 92)
    elif name == "music":
        for cx, cy in ((330, 760), (740, 680)):
            e = Image.new("L", (N, N), 0); ImageDraw.Draw(e).ellipse((cx - 150, cy - 112, cx + 150, cy + 112), fill=255)
            e = e.rotate(22, center=(cx, cy), resample=Image.BICUBIC); m = ImageChops.lighter(m, e)
        d = ImageDraw.Draw(m)
        d.rounded_rectangle((394, 250, 482, 740), radius=40, fill=255)
        d.rounded_rectangle((804, 170, 892, 660), radius=40, fill=255)
        d.polygon([(394, 300), (892, 196), (892, 360), (394, 464)], fill=255)
        d.ellipse((394, 250 - 50, 482, 330), fill=255); d.ellipse((804, 140, 892, 230), fill=255)
    elif name == "vibrate":
        d.rounded_rectangle((330, 130, 694, 894), radius=90, fill=255)
        for s in (-1, 1):
            x0 = 512 + s * 270
            pts = [(x0, 300), (x0 + s * 70, 400), (x0, 512), (x0 + s * 70, 624), (x0, 724)]
            d.line(pts, fill=255, width=92, joint="curve")
            for p in (pts[0], pts[-1]): d.ellipse((p[0] - 46, p[1] - 46, p[0] + 46, p[1] + 46), fill=255)
    return m

def _grow(m, px):
    return m.filter(ImageFilter.GaussianBlur(px / 2)).point(lambda v: 255 if v > 20 else 0).filter(ImageFilter.GaussianBlur(1.5))

def render(name, size, line, shade=(214, 230, 250), face=(255, 255, 255)):
    m = shape(name)
    if name == "vibrate":  # screen cut-out so the phone reads as a phone
        hole = Image.new("L", (N, N), 0); ImageDraw.Draw(hole).rounded_rectangle((392, 230, 632, 740), radius=30, fill=255)
        screen = hole
    out = _grow(m, 64)
    im = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    sh = Image.new("RGBA", (N, N), (0, 0, 0, 255)); sh.putalpha(out.point(lambda v: v * .35))
    im.alpha_composite(sh, (0, 26))
    o = Image.new("RGBA", (N, N), line + (255,)); o.putalpha(out); im.alpha_composite(o)
    # face: white top, cool shade bottom
    g = Image.new("RGBA", (N, N)); gd = ImageDraw.Draw(g)
    for y in range(N):
        t = min(1, max(0, (y - 520) / 300)); c = tuple(round(face[i] + (shade[i] - face[i]) * t) for i in range(3))
        gd.line((0, y, N, y), fill=c + (255,))
    g.putalpha(m); im.alpha_composite(g)
    if name == "vibrate":
        s = Image.new("RGBA", (N, N), tuple(round(c * .45 + 255 * .55) for c in line) + (255,)); s.putalpha(screen); im.alpha_composite(s)
        hl = Image.new("L", (N, N), 0); ImageDraw.Draw(hl).rounded_rectangle((420, 258, 604, 470), radius=22, fill=255)
        s2 = Image.new("RGBA", (N, N), (255, 255, 255, 255)); s2.putalpha(hl.point(lambda v: v * 0)); im.alpha_composite(s2)
    bb = im.getbbox(); im = im.crop(bb)
    w, h = im.size; k = size / max(w, h)
    im = im.resize((max(1, round(w * k)), max(1, round(h * k))), Image.LANCZOS)
    c = Image.new("RGBA", (size, size), (0, 0, 0, 0)); c.alpha_composite(im, ((size - im.width) // 2, (size - im.height) // 2))
    return c
