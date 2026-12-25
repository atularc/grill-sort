"""Bottom-bar buttons for a build without boosters (user 2026-12-25: "same icons we are using in settings").

The Settings tiles (Art/V2/UI_S08/tile_*.png) were cut from the cream popup, so a light, jagged rim of it is still on
them: invisible in Settings, ugly on the wooden bar. This writes clean copies as NEW files (the Settings art is not
touched) and a Restart tile in the same style, built from the sound tile's own face:
  Art/V2/UI/bar_<sound|music|vibrate>.png, bar_<...>_off.png, bar_restart.png
Run from the repo root: python -I Tools/ArtPipeline/make_bar_tiles.py
"""
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SRC, OUT = 'Assets/GrillSort/Art/V2/UI_S08/', 'Assets/GrillSort/Art/V2/UI/'
W, H = 208, 212          # one canvas for all, so every button is the same size


def solid(a):
    """The tile's face: its largest opaque area (the rim leftovers are see-through)."""
    m = a[..., 3] > 200
    ys, xs = np.where(m)
    return m, xs.min(), xs.max(), ys.min(), ys.max()


def clean(im):
    a = np.array(im.convert('RGBA')).astype(np.float32)
    m, x0, x1, y0, y1 = solid(a)
    # keep the face, plus one soft pixel of its own colour; a fresh even dark rim goes around it
    face = Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.MedianFilter(5))
    rgb = a[..., :3].copy()
    fm = np.array(face) > 127
    for _ in range(4):                                   # spread the face colour outward under the soft edge
        grow = np.zeros_like(rgb); cnt = np.zeros(fm.shape, np.float32)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            s = np.roll(fm, (dy, dx), (0, 1)); cnt += s
            grow += np.roll(rgb * fm[..., None], (dy, dx), (0, 1))
        new = (~fm) & (cnt > 0)
        rgb[new] = grow[new] / cnt[new][:, None]
        fm |= new
    base = np.array(face).astype(np.float32) / 255
    soft = np.array(face.resize((face.width * 4, face.height * 4), Image.LANCZOS).filter(ImageFilter.GaussianBlur(3))
                    .resize(face.size, Image.LANCZOS)).astype(np.float32) / 255
    rim = np.array(face.resize((face.width * 4, face.height * 4), Image.LANCZOS)
                   .filter(ImageFilter.MaxFilter(25)).filter(ImageFilter.GaussianBlur(3))
                   .resize(face.size, Image.LANCZOS)).astype(np.float32) / 255
    out = np.zeros((*face.size[::-1], 4), np.float32)
    dark = np.array([62, 30, 12], np.float32)            # the brown the other bar buttons are outlined with
    ra = rim * .9
    al = soft + ra * (1 - soft)
    out[..., :3] = (rgb * soft[..., None] + dark * (ra * (1 - soft))[..., None]) / np.maximum(al, 1e-4)[..., None]
    out[..., 3] = al * 255
    t = Image.fromarray(out.clip(0, 255).astype(np.uint8))
    c = Image.new('RGBA', (W, H))
    c.paste(t, (round((W - (x0 + x1 + 1)) / 2), round((H - (y0 + y1 + 1)) / 2)))
    return c


def blank(t):
    """The sound tile without its symbol: each row's face colour carried across from both sides of the symbol."""
    a = np.array(t).astype(np.float32); L, R = 50, 160
    k = np.linspace(0, 1, R - L)[None, :, None]
    left = a[42:172, L - 6:L, :3].mean(1, keepdims=True); right = a[42:172, R:R + 6, :3].mean(1, keepdims=True)
    a[42:172, L:R, :3] = left * (1 - k) + right * k
    return Image.fromarray(a.clip(0, 255).astype(np.uint8))


def restart(t):
    """The sound tile with a round "restart" arrow, drawn like the other symbols: cream, dark outline, grey lower lip."""
    K = 4; im = blank(t).resize((W * K, H * K), Image.LANCZOS)
    cx, cy, r, w = W / 2, 97, 33, 17                     # ring centre, radius and stroke
    m = Image.new('L', im.size); d = ImageDraw.Draw(m)
    a0, a1 = -20, 275                                    # degrees, clockwise from 3 o'clock; the arrow head sits at a1
    d.arc([(cx - r - w / 2) * K, (cy - r - w / 2) * K, (cx + r + w / 2) * K, (cy + r + w / 2) * K], a0, a1, 255, round(w * K))
    e = np.radians(a0); ex, ey = cx + r * np.cos(e), cy + r * np.sin(e)
    d.ellipse([(ex - w / 2) * K, (ey - w / 2) * K, (ex + w / 2) * K, (ey + w / 2) * K], fill=255)
    hx, hy = cx + r * np.cos(np.radians(a1)), cy + r * np.sin(np.radians(a1))
    d.polygon([((hx - 3) * K, (hy - 23) * K), ((hx - 3) * K, (hy + 23) * K), ((hx + 27) * K, (hy + 1) * K)], fill=255)
    m = m.filter(ImageFilter.GaussianBlur(2.2 * K)).point(lambda v: max(0, min(255, (v - 118) * 12)))   # round the corners
    grow = lambda px: m.filter(ImageFilter.GaussianBlur(px * K * .6)).point(lambda v: max(0, min(255, (v - 22) * 9)))
    def down(x, px): o = Image.new('L', x.size); o.paste(x, (0, round(px * K))); return o
    im.paste((8, 62, 122, 255), mask=down(grow(2.6), 3.5).filter(ImageFilter.GaussianBlur(K)).point(lambda v: int(v * .55)))
    im.paste((10, 48, 88, 255), mask=grow(2.4))
    im.paste((190, 184, 170, 255), mask=m)
    g = np.zeros((H * K, W * K, 4), np.uint8); y = np.linspace(0, 1, H * K)[:, None]
    for i, (p, q) in enumerate(((255, 240), (255, 235), (255, 218))): g[..., i] = p + (q - p) * np.clip((y - .28) / .4, 0, 1)
    g[..., 3] = 255
    im.paste(Image.fromarray(g), mask=Image.fromarray(np.minimum(np.array(m), np.array(down(m, -5)))))
    return im.resize((W, H), Image.LANCZOS)


for n in ('sound', 'music', 'vibrate'):
    for s in ('', '_off'):
        clean(Image.open(f'{SRC}tile_{n}{s}.png')).save(f'{OUT}bar_{n}{s}.png')
restart(clean(Image.open(SRC + 'tile_sound.png'))).save(OUT + 'bar_restart.png')
