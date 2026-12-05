"""Settings toggle icons (sound / music / vibrate) matched to the user's reference popup: soft cream-white shapes,
a thin dark slate-blue outline and a short blue drop shadow under them. Drawn big, scaled down."""
import math
from PIL import Image, ImageDraw, ImageFilter, ImageChops

N = 1024
FACE = (253, 250, 244)      # sampled from the reference (top)
LINE = (30, 86, 146)        # navy-blue outline (sampled)
FACE_BOT = (242, 234, 208)  # the white warms toward the bottom

def _round(m, r):
    """Round every corner of a mask by blur + threshold."""
    return m.filter(ImageFilter.GaussianBlur(r)).point(lambda v: 255 if v > 128 else 0)

def _arc(d, cx, cy, r, a0, a1, w):
    d.arc((cx - r - w / 2, cy - r - w / 2, cx + r + w / 2, cy + r + w / 2), a0, a1, fill=255, width=w)
    for a in (a0, a1):
        x, y = cx + r * math.cos(math.radians(a)), cy + r * math.sin(math.radians(a))
        d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), fill=255)

def shape(name):
    m = Image.new("L", (N, N), 0); d = ImageDraw.Draw(m)
    if name == "sound":
        d.rounded_rectangle((110, 370, 330, 654), radius=70, fill=255)
        d.polygon([(250, 380), (540, 170), (580, 230), (580, 794), (540, 854), (250, 644)], fill=255)
        m = _round(m, 22); d = ImageDraw.Draw(m)
        _arc(d, 600, 512, 110, -55, 55, 84)
        _arc(d, 600, 512, 265, -48, 48, 88)
    elif name == "music":
        for cx, cy in ((300, 770), (730, 690)):
            e = Image.new("L", (N, N), 0); ImageDraw.Draw(e).ellipse((cx - 135, cy - 100, cx + 135, cy + 100), fill=255)
            e = e.rotate(18, center=(cx, cy), resample=Image.BICUBIC); m = ImageChops.lighter(m, e)
        d = ImageDraw.Draw(m)
        d.rectangle((362, 260, 438, 760), fill=255)
        d.rectangle((792, 180, 868, 680), fill=255)
        d.polygon([(362, 240), (868, 150), (868, 320), (362, 410)], fill=255)
        m = _round(m, 12)
    elif name == "vibrate":
        d.rounded_rectangle((290, 190, 734, 834), radius=120, fill=255)
        for s in (-1, 1):
            x = 512 + s * 300; d.rounded_rectangle((x - 38, 300, x + 38, 724), radius=38, fill=255)
            x = 512 + s * 412; d.rounded_rectangle((x - 32, 390, x + 32, 634), radius=32, fill=255)
    return m

def _grow(m, px):
    return m.filter(ImageFilter.GaussianBlur(px / 2)).point(lambda v: 255 if v > 30 else 0)

def render(name, size, shadow_col, face=FACE, line=LINE):
    m = shape(name)
    out = _grow(m, 34).filter(ImageFilter.GaussianBlur(1.5))
    im = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    sh = Image.new("RGBA", (N, N), tuple(shadow_col) + (255,))
    sh.putalpha(out.filter(ImageFilter.GaussianBlur(6)).point(lambda v: v * .75)); im.alpha_composite(sh, (0, 40))
    o = Image.new("RGBA", (N, N), line + (255,)); o.putalpha(out); im.alpha_composite(o)
    f = Image.new("RGBA", (N, N)); fd = ImageDraw.Draw(f)
    for y in range(N):
        t = min(1, max(0, (y - 300) / 600)); fd.line((0, y, N, y), fill=tuple(round(face[i] + (FACE_BOT[i] - face[i]) * t) for i in range(3)) + (255,))
    f.putalpha(m.filter(ImageFilter.GaussianBlur(1.5))); im.alpha_composite(f)
    im = im.crop(im.getbbox()); w, h = im.size; k = size / max(w, h)
    im = im.resize((max(1, round(w * k)), max(1, round(h * k))), Image.LANCZOS)
    c = Image.new("RGBA", (size, size), (0, 0, 0, 0)); c.alpha_composite(im, ((size - im.width) // 2, (size - im.height) // 2))
    return c
