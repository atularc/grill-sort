"""
Cut the S08 teal Settings mockup (our own local-AI render, ArtSource/V2/settings_final/S_teal_raw.png) into game
sprites, so the in-game popup is the mockup pixel for pixel (user 2026-12-13: "pixel by pixel exact same").

The mockup sheet showed this render scaled x1.147 and moved (-49, +303) on a 1080x1920 screen (found by image
registration). Every layer is rebuilt in the render's own pixels, then mapped to screen pixels with that same
transform and cut on whole screen pixels: each sprite is drawn 1:1 in game at the rect printed in layout.json.

Layers (each over the one under it, alpha found by un-blending against what is under it, so it recomposites to the
render's exact colours):
  panel     the empty window: the top band (hidden under the pin / cloth / plaque) is rebuilt from the window's own
            rim profile on the mirrored bottom outline; the inside is the flat face colour.
  well      the cream box with the tiles and labels painted out (column-wise interpolation of the cream).
  tile_*    the three toggle tiles with their icons, rims and shadows; tile_*_off = the same, greyed.
  btn_*     Restart (green) / Continue (orange) pills with their recess halo, the baked label painted out row by row.
  header    the red plaque: right half real, the middle refilled row by row, the left half its mirror (the pin covered
            the real left end). close = the red round close button.
Text is not baked: the game writes it with TextMeshPro at the render's text positions.

    python -I Tools/ArtPipeline/cut_ui_s08.py
"""
import json
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage as ndi

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / 'ArtSource/V2/settings_final/S_teal_raw.png'
OUT = ROOT / 'Assets/GrillSort/Art/V2/UI_S08'
K, OX, OY = 1.147, -49.0, 303.0          # render -> screen
SW, SH = 1080, 1920
BG = np.array([63., 62., 62.])
OUTLINE_GREY = 40.                       # the render's outline ink

P = np.asarray(Image.open(SRC).convert('RGB')).astype(np.float64)
H, W = P.shape[:2]


# ---------------------------------------------------------------- helpers
def unblend(fg, bg, interior=None, floor=.07, reach=12., fade=5.):
    """Minimal alpha so that fg = a*C + (1-a)*bg with C in [0,255]; inside `interior` alpha is 1 (C = fg). Only the
    element and a band `reach` px around it (its shadow / halo) keep alpha, fading out over `fade` px: no box edges."""
    d = fg - bg
    d = np.where((np.abs(d).max(2) < 7)[..., None], 0., d)    # render noise: same colour
    up = np.where(d > 0, d / np.maximum(255. - bg, 1e-3), 0.)
    dn = np.where(d < 0, -d / np.maximum(bg, 1e-3), 0.)
    a = np.clip(np.maximum(up, dn).max(2), 0, 1)
    # the render's outlines are OPAQUE dark grey (~38) drawn on the grey backdrop (63): there, alpha comes from how far
    # toward that grey the pixel is, so outlines stay solid on any background (min-alpha would make them see-through)
    on_grey = (np.abs(bg - BG).max(2) < 4) & (fg.max(2) < 62) & ((fg.max(2) - fg.min(2)) < 12)
    a = np.where(on_grey, np.maximum(a, np.clip((BG.mean() - fg.mean(2)) / (BG.mean() - OUTLINE_GREY), 0, 1)), a)
    a[a < floor] = 0
    if interior is not None:
        far = ndi.distance_transform_edt(~interior)
        a *= np.clip(1 - (far - reach) / fade, 0, 1)
        a[interior] = 1.
    c = np.where(a[..., None] > 0, bg + d / np.maximum(a[..., None], 1e-6), 0)
    return np.dstack([np.clip(c, 0, 255), a * 255.])


def solid(region_a, seed, thr=.45):
    """The element's solid inside: the connected region of strong alpha around `seed`, holes filled, eroded 1 px."""
    m = region_a > thr
    lab, n = ndi.label(m)
    k = lab[seed[1], seed[0]]
    if k == 0:                            # the seed fell on a pale spot (an icon, a highlight): take the biggest piece
        k = 1 + int(np.argmax(ndi.sum(m, lab, range(1, n + 1))))
    m = lab == k
    m = ndi.binary_fill_holes(m)
    return ndi.binary_erosion(m, iterations=1)


def min_alpha(fg, bg):
    d = fg - bg
    d = np.where((np.abs(d).max(2) < 7)[..., None], 0., d)    # render noise: same colour
    up = np.where(d > 0, d / np.maximum(255. - bg, 1e-3), 0.)
    dn = np.where(d < 0, -d / np.maximum(bg, 1e-3), 0.)
    return np.clip(np.maximum(up, dn).max(2), 0, 1)


def to_screen(rgba):
    """Render-space RGBA (H x W) -> screen-space RGBA (SH x SW), premultiplied bicubic."""
    pm = rgba.copy()
    pm[..., :3] *= pm[..., 3:4] / 255.
    chans = []
    for i in range(4):
        im = Image.fromarray(pm[..., i].astype(np.float32), 'F')
        # screen (x,y) samples render ((x-OX)/K, (y-OY)/K)
        t = im.transform((SW, SH), Image.AFFINE, (1 / K, 0, -OX / K, 0, 1 / K, -OY / K), resample=Image.BICUBIC)
        chans.append(np.asarray(t))
    s = np.dstack(chans)
    s = np.clip(s, 0, 255)
    a = s[..., 3:4]
    s[..., :3] = np.where(a > 0, s[..., :3] * 255. / np.maximum(a, 1e-3), 0)
    return np.clip(s, 0, 255)


LAYOUT = {}


def save(name, rgba_render, pad=2, box=None):
    """box = a fixed screen rect (x0, y0, x1, y1) instead of the trimmed one (keeps a sprite's rect, and the
    builder's numbers, stable when its edge pixels change)."""
    s = to_screen(rgba_render)
    ys, xs = np.nonzero(s[..., 3] > 2)
    x0, x1, y0, y1 = xs.min() - pad, xs.max() + 1 + pad, ys.min() - pad, ys.max() + 1 + pad
    if box is not None:
        x0, y0, x1, y1 = box
    x0, y0 = max(x0, 0), max(y0, 0)
    crop = s[y0:y1, x0:x1].round().astype(np.uint8)
    Image.fromarray(crop, 'RGBA').save(OUT / f'{name}.png')
    LAYOUT[name] = [int(x0), int(y0), int(x1 - x0), int(y1 - y0)]   # screen px: left, top, width, height
    print(f'{name:16s} screen rect x {x0} y {y0} w {x1 - x0} h {y1 - y0}')


def coons(img, box):
    """Fill the inside of `box` (x0, y0, x1, y1) from its four edge lines (Coons patch): meets the real pixels around it
    exactly, so no seam where a removed thing was."""
    x0, y0, x1, y1 = box
    T = img[y0, x0:x1].copy(); B = img[y1 - 1, x0:x1].copy(); Lc = img[y0:y1, x0].copy(); Rc = img[y0:y1, x1 - 1].copy()
    u = np.linspace(0, 1, x1 - x0)[None, :, None]; v = np.linspace(0, 1, y1 - y0)[:, None, None]
    c00, c10, c01, c11 = img[y0, x0], img[y0, x1 - 1], img[y1 - 1, x0], img[y1 - 1, x1 - 1]
    f = (1 - v) * T[None] + v * B[None] + (1 - u) * Lc[:, None] + u * Rc[:, None] \
        - ((1 - u) * (1 - v) * c00 + u * (1 - v) * c10 + (1 - u) * v * c01 + u * v * c11)
    img[y0:y1, x0:x1] = f


def paint_out(img, box, side=(6, 3)):
    """Erase baked text: inside `box` (x0, y0, x1, y1, render px, already padded past the text's outline), each row takes
    the colours just left and right of the box, blended across. The face is flat across a row there."""
    out = img.copy()
    x0, y0, x1, y1 = box
    w, g = side
    for y in range(y0, y1):
        lc = img[y, x0 - g - w:x0 - g].mean(0); rc = img[y, x1 + g:x1 + g + w].mean(0)
        t = np.linspace(0, 1, x1 - x0)[:, None]
        out[y, x0:x1] = lc * (1 - t) + rc * t
    return out


def text_box(img, region, face_v, dark_only=False):
    """Bounding box of the baked text in `region`: white letters and their dark outline on a coloured face."""
    x0, y0, x1, y1 = region
    sub = img[y0:y1, x0:x1]
    v = sub.max(2); sat = (sub.max(2) - sub.min(2)) / np.maximum(v, 1)
    txt = (v < face_v) if dark_only else ((sat < .25) | (v < face_v))
    ys, xs = np.nonzero(txt)
    return x0 + xs.min() - 3, y0 + ys.min() - 3, x0 + xs.max() + 4, y0 + ys.max() + 4


def feather_fill(img, box, elem, grow=8., fade=8.):
    """Paint `elem` (bool mask, render-sized) out of `img` inside `box`: each row is interpolated between the box's left
    and right edge pixels (the surfaces here are flat across a row), and blended in only near the element, fading back
    to the real pixels: no hard patch edge."""
    x0, y0, x1, y1 = box
    lc = img[y0:y1, x0][:, None]; rc = img[y0:y1, x1 - 1][:, None]
    t = np.linspace(0, 1, x1 - x0)[None, :, None]
    fill = lc * (1 - t) + rc * t
    d = ndi.distance_transform_edt(~elem[y0:y1, x0:x1])
    m = np.clip(1 - (d - grow) / fade, 0, 1)[..., None]
    img[y0:y1, x0:x1] = img[y0:y1, x0:x1] * (1 - m) + fill * m


def layer(box, rgba_small):
    """Place a box-sized RGBA into an empty render-sized layer."""
    L = np.zeros((H, W, 4))
    x0, y0, x1, y1 = box
    L[y0:y1, x0:x1] = rgba_small
    return L


# ---------------------------------------------------------------- 1. panel
fgmask = np.abs(P - BG).sum(2) > 12
TOP, BOT = 172, 1044                      # window outline: straight top edge (seen beside the plaque) and bottom edge
C2 = TOP + BOT
SPLIT = 330                               # rows above: rebuilt from the mirrored bottom; rows below: real outline
LUM = P.mean(2)
OUTLINE = np.array([37., 36., 36.])
fgmask[1050:] = False                     # the render's last rows carry a stray line
dark = fgmask & (LUM < 60) & (np.abs(P[..., 0] - P[..., 2]) < 10)
real_a = np.where(dark, np.clip((BG.mean() - LUM) / (BG.mean() - OUTLINE_GREY), 0, 1), fgmask * 1.)
real_dark = dark.copy()
shape = real_a.copy(); is_dark = real_dark.copy()
for y in range(0, SPLIT):                 # top half := the mirrored bottom outline (pin / cloth / plaque covered it)
    ym = C2 - y
    shape[y] = real_a[ym] if 0 <= ym < 1050 else 0
    is_dark[y] = real_dark[ym] if 0 <= ym < 1050 else False
# the top corners are tighter than the bottom ones: the render's top-left corner (seen below the pin) is a circle,
# fitted to its outer edge (rows 186-298, error < 1 px); the window is mirror-symmetric about x 510.5 (left + right
# edge = 1021 on every row), so the right corner is the same circle mirrored. Rows 300+ are the real outline.
MID, CCX, CCY, CR = 510.5, 278.5, 323.5, 158.6
yy, xx = np.mgrid[0:H, 0:W].astype(float)
xm = np.where(xx > MID, 2 * MID - xx, xx)
sd = np.where(xm < CCX, CR - np.hypot(xm - CCX, yy - CCY), yy - (CCY - CR))   # signed distance inside the edge
x0_450 = np.argmax(np.abs(P[450, :300] - BG).sum(1) > 30)
n_dark = int((P[450, x0_450:x0_450 + 20].mean(1) < 60).sum())          # outline thickness on the side
print('outline px', n_dark)
shape[:300] = np.clip(sd[:300] + .5, 0, 1)
is_dark[:300] = (sd[:300] > -.5) & (sd[:300] < n_dark - .5)
edge = xm < 150                                                          # rows 300+: the real side edges
shape[300:SPLIT] = np.where(edge[300:SPLIT], real_a[300:SPLIT], 1.)
is_dark[300:SPLIT] = real_dark[300:SPLIT] & edge[300:SPLIT]
solid_shape = ndi.binary_fill_holes(shape > .5)
dist = ndi.distance_transform_edt(solid_shape)
# rim profile, outside -> in, from the window's left side at y 450 (distance 1 = first solid pixel)
row = P[450]
x_first = np.nonzero(solid_shape[450])[0].min()
prof = np.array([row[x_first + i] for i in range(0, 56)])      # outline, cream rim, inner shade, face (the well starts at 72)
face = P[672:700, 260:760].reshape(-1, 3).mean(0)               # flat face between the well and the pills


def prof_at(d):
    d = np.clip(d - 1, 0, len(prof) - 1)
    i0 = np.floor(d).astype(int); i1 = np.minimum(i0 + 1, len(prof) - 1); t = (d - i0)[..., None]
    return prof[i0] * (1 - t) + prof[i1] * t


rebuilt = prof_at(dist)
rebuilt = np.where((dist > 50)[..., None], face, rebuilt)
# the window keeps the render's own pixels, except where something sat on it: the top band (pin, cloth, plaque, close)
# and the boxes of the well and the two pills, which get the rim profile / flat face
CONTENT = [(170, 300, 856, 668), (157, 704, 864, 924)]
fill = np.zeros((H, W), bool); fill[:SPLIT] = True
for x0, y0, x1, y1 in CONTENT:
    fill[y0:y1, x0:x1] = True
panel_rgb = P.copy()
panel_rgb[:SPLIT] = np.where(solid_shape[:SPLIT, :, None], rebuilt[:SPLIT], panel_rgb[:SPLIT])
# things on the face: pixels clearly off the face colour (well, pills, their shadows / halos)
off_face = (np.abs(P - face).max(2) > 16) & (dist > 48)       # not the rim's own inner shade
for b in CONTENT:
    m = np.zeros((H, W), bool); x0, y0, x1, y1 = b; m[y0:y1, x0:x1] = off_face[y0:y1, x0:x1]
    feather_fill(panel_rgb, b, m, grow=10., fade=10.)
# the dark outline ring: its own colour, alpha from how much of the grey shows through
is_dark &= dist <= n_dark + 3            # the window's own outline ring only (not the pills' / labels' outlines)
panel_rgb = np.where(is_dark[..., None], OUTLINE, panel_rgb)
panel_a = np.where(is_dark, shape, solid_shape * 1.)
# the rim between the plaque and the close button is the rebuilt rim too (the real strip there carried the close
# button's red edge, which shows on popups without a close button)
BASE0 = panel_rgb * panel_a[..., None] + BG * (1 - panel_a[..., None])   # before the strip (for the plaque's mirror)
CLX, CLY, CLR = 856.7, 212.5, 59.9         # the close button's red circle (fitted)
# the rim of the two top corners is seen in the render too (left of the pin, right of / below the close button):
# use it, so the rebuilt band never meets the real outline in a visible step
REAL = np.zeros((H, W)); xs = np.arange(W)
REAL[:SPLIT + 12, :200] = np.clip((200 - xs[:200]) / 14., 0, 1)        # left corner, 14 px blend into the rebuilt top
red = (P[..., 0] - P[..., 1] > 60) & (P[..., 0] > 140)
for x in range(803, W):                                                 # right corner: from below the close button and
    rr = np.nonzero(red[100:SPLIT, max(803, x - 24):x + 1].any(1))[0]   # its shadow (it falls down-right of the red)
    if not len(rr):
        continue
    y0 = 100 + rr.max() + 2                                            # ramp in under the button's edge + shadow
    REAL[y0:SPLIT + 12, x] = np.minimum(1, np.arange(SPLIT + 12 - y0) / 12.)
REAL[SPLIT:SPLIT + 12] *= np.linspace(1, 0, 12)[:, None]               # rows below SPLIT are real anyway
REAL *= (dist <= 48)                                                    # only the rim; the face stays flat
cloth = ndi.binary_dilation(((P[..., 0] - P[..., 1] > 90) | (P.min(2) > 225)) & (dist > 30), iterations=6)   # not the rim's warm shade
REAL *= ~cloth                                                          # the cloth's tip reaches the left rim's inner shade
rgb_real = np.where(real_dark[..., None], OUTLINE, P)
panel_rgb = panel_rgb * (1 - REAL[..., None]) + rgb_real * REAL[..., None]
panel_a = panel_a * (1 - REAL) + real_a * REAL
PANEL = np.dstack([panel_rgb, panel_a * 255.])
# what the window looks like composited on the mockup's grey: the background for every layer above it
BASE = panel_rgb * panel_a[..., None] + BG * (1 - panel_a[..., None])

# ---------------------------------------------------------------- 2. well (cream box)
WB = (176, 306, 848, 660)                 # box incl. its shadow
wx0, wy0, wx1, wy1 = WB
Q = P.copy()                              # render with tiles + labels painted out of the cream
for x in range(170, 300):                 # the cloth's tip lay on the box's top-left corner: mirror the top-right one
    Q[296:332, x] = P[296:332, 2 * 510 - x]
TILES = {'sound': (209, 346, 395, 537), 'music': (418, 346, 604, 537), 'vibrate': (627, 346, 812, 537)}
cream = P[548:552, 380:440].reshape(-1, 3).mean(0)                # cream between the labels
on_cream = np.abs(P - cream).max(2) > 14                          # tiles (+ rims, shadows) and the label letters
for b in TILES.values():                                          # each tile: its own box, edges on clean cream
    m = np.zeros((H, W), bool); x0, y0, x1, y1 = b; m[y0 + 8:y1 - 8, x0 + 8:x1 - 8] = on_cream[y0 + 8:y1 - 8, x0 + 8:x1 - 8]
    feather_fill(Q, b, m, grow=4., fade=6.)
for lx0, lx1 in ((226, 380), (440, 590), (612, 818)):            # each label: a box just past its letters
    tb = text_box(P, (lx0, 548, lx1, 602), 170, dark_only=True)
    b = (tb[0] - 8, tb[1] - 4, tb[2] + 8, tb[3] + 4)
    m = np.zeros((H, W), bool); m[tb[1]:tb[3], tb[0]:tb[2]] = on_cream[tb[1]:tb[3], tb[0]:tb[2]]
    feather_fill(Q, b, m, grow=2., fade=4.)
well_fg = Q[wy0:wy1, wx0:wx1]
well_bg = BASE[wy0:wy1, wx0:wx1]
wa = min_alpha(well_fg, well_bg)
WELL = layer(WB, unblend(well_fg, well_bg, solid(wa, (336, 170))))
WELL_RGB = BASE.copy()
WELL_RGB[wy0:wy1, wx0:wx1] = well_fg      # = BASE with the cream box on it (well is opaque inside)

# ---------------------------------------------------------------- 3. tiles
for n, b in TILES.items():
    x0, y0, x1, y1 = b
    fg = P[y0:y1, x0:x1]; bg = Q[y0:y1, x0:x1]
    a = min_alpha(fg, bg)
    rgba = unblend(fg, bg, solid(a, ((x1 - x0) // 2, (y1 - y0) // 2)), reach=9.)
    save('tile_' + n, layer(b, rgba))
    off = rgba.copy()
    g = off[..., :3] @ np.array([.30, .59, .11])
    off[..., :3] = np.dstack([g * .92 + 14, g * .92 + 14, g * .92 + 18]).clip(0, 255)
    save('tile_' + n + '_off', layer(b, off))

# ---------------------------------------------------------------- 4. buttons (label painted out row by row)
BTNS = {'btn_green': ((160, 706, 508, 928), (226, 770, 448, 842), (150, 100)),
        'btn_orange': ((508, 706, 860, 928), (556, 770, 808, 842), (70, 100))}
for n, (b, search, seed) in BTNS.items():
    x0, y0, x1, y1 = b
    tb = text_box(P, search, 120)
    print(n, 'text box', tb)
    R = paint_out(P, tb)
    fg = R[y0:y1, x0:x1]; bg = BASE[y0:y1, x0:x1]
    a = min_alpha(fg, bg)
    save(n, layer(b, unblend(fg, bg, solid(a, seed), reach=13.)))

# ---------------------------------------------------------------- 5. plaque (mirror the right end over the pin)
PB = (256, 98, 780, 300)                  # incl. outline + its teal shadow
px0, py0, px1, py1 = PB
PCX = 517                                 # plaque centre column (outline 262 .. 772)
tb = text_box(P, (318, 140, 712, 262), 120)
print('header text box', tb)
R = paint_out(P, tb)
fg = R[py0:py1, px0:px1]
bg = BASE[py0:py1, px0:px1]
rgba = unblend(fg, bg)
# its shape: the red body (seen whole on the right end) mirrored about PCX; it keeps alpha only on that body, the
# dark outline where the body stands over the grey (above the window), and its drop shadow on the window below.
# Nothing else around it, so no rim / pin / outline bits ride along.
cols = np.arange(px0, px1)
mir = np.clip(2 * PCX - cols, px0, px1 - 1) - px0                      # local column of each column's mirror
redm = (fg[..., 0] > fg[..., 1] + 40) & (fg[..., 0] > 120)
redm[:, :PCX - px0] = False
lab, n = ndi.label(redm)
body = ndi.binary_fill_holes(lab == 1 + int(np.argmax(ndi.sum(redm, lab, range(1, n + 1)))))
body |= body[:, mir]
dB = ndi.distance_transform_edt(~body)
dS = ndi.distance_transform_edt(~np.roll(body, 7, axis=0))
above = sd[py0:py1, px0:px1] < 1                                          # outside the window (grey behind)
support = np.maximum.reduce([np.clip(2.5 - dB, 0, 1), np.clip(8.5 - dB, 0, 1) * above, np.clip(2.5 - dS, 0, 1)])
rgba[..., 3] *= support
inner = ndi.binary_erosion(body, iterations=2)
rgba[inner, :3] = fg[inner]; rgba[inner, 3] = 255.
rgba[:, :PCX - px0] = rgba[:, mir[:PCX - px0]]                           # the left end := the right end, mirrored
save('header_tab', layer(PB, rgba))

# ---------------------------------------------------------------- 6. close
CB = (786, 140, 934, 290)
x0, y0, x1, y1 = CB
fg = P[y0:y1, x0:x1]; bg = BASE[y0:y1, x0:x1]
# a round button (circle fitted to its red: centre CLX, CLY, radius CLR, error < 1.3 px) plus its crisp dark shadow,
# the same circle offset 3 px right / 4 px down. Only that shape keeps alpha: no rim or outline bits around it.
ly, lx = np.mgrid[y0:y1, x0:x1].astype(float)
d0 = np.hypot(lx - CLX, ly - CLY); d1 = np.hypot(lx - CLX - 3, ly - CLY - 4)
support = np.maximum(np.clip(CLR + 1.5 - d0 + .5, 0, 1), np.clip(CLR + 1.5 - d1 + .5, 0, 1))
rgba = unblend(fg, bg)
rgba[..., 3] *= support
inside = d0 < CLR - 1
rgba[inside, :3] = fg[inside]; rgba[inside, 3] = 255.
save('close_red', layer(CB, rgba))

# ---------------------------------------------------------------- panel + well last (needs the rects too)
save('panel', PANEL, box=(67, 460, 1005, 1504))   # the Settings window rect the builder is laid out on
save('well', WELL)

# text anchors from the render (centre of each label), in screen px
def scr(x, y):
    return [round(x * K + OX, 1), round(y * K + OY, 1)]


LAYOUT['text'] = {
    'title': scr(512, 199), 'sound': scr(300, 573), 'music': scr(513, 573), 'vibration': scr(716, 573),
    'restart': scr(337, 803), 'continue': scr(683, 803),
}
(OUT / 'layout.json').write_text(json.dumps(LAYOUT, indent=1))
# 9-slice borders (left, bottom, right, top) for the other popups, which stretch these to their own sizes
bj = OUT / 'borders.json'
borders = json.loads(bj.read_text())
borders.update({'panel.png': [300, 300, 300, 330],   # left, bottom, right, top: only the straight-sided middle stretches 'header_tab.png': [110, 70, 110, 70], 'well.png': [80, 80, 80, 80],
                'btn_green.png': [105, 80, 105, 80], 'btn_orange.png': [105, 80, 105, 80]})
bj.write_text(json.dumps(borders, indent=1))
print('wrote', OUT)
