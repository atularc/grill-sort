"""Loading screen = Z5 street BBQ cart (user pick 2026-12-14: "I'll go with the final version, make it more interactive
like steam etc"). The two tree crowns on the left / right edge and the vendor become their own sprites (trees sway, she
breathes); the plate under them is painted back in by a Qwen edit used ONLY inside their masks. The json also lists
the string-light bulbs (twinkle glows), the steam spots (pot + grill) and the grill line (sparks), all in art px.
  python -I Tools/ArtPipeline/make_street_layers.py mask   -> work/mask_preview.png
  python -I Tools/ArtPipeline/make_street_layers.py plate  -> work/plate_raw.png (local ComfyUI)
  python -I Tools/ArtPipeline/make_street_layers.py build  -> Art/V2/Loading/street_z5_plate.png, street_z5_*.png, street_z5_layers.json
"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage as ndi

sys.path.insert(0, str(Path(__file__).resolve().parent))
import gen_local_mockups as g1
ms = g1.ms

ROOT = g1.ROOT
SRC = ROOT / 'ArtSource/V2/loading_street/Z5_trim.png'     # Z5_crop_sharp.png minus its blue bottom strip (rows >= 1372)
WORK = ROOT / 'ArtSource/V2/loading_street/z5_layers'
OUT = ROOT / 'Assets/GrillSort/Art/V2/Loading'
WORK.mkdir(parents=True, exist_ok=True)
VENDOR_BOX = (252, 532, 474, 838)      # her head + body above the grill (x0, y0, x1, y1)
PLATE = ('Edit image 1: remove the woman standing behind the food cart completely; where she was, show the blurred sunny '
         'street, trees and shop fronts behind the cart continuing naturally. Also remove the two big round tree crowns '
         'touching the left edge and the right edge of the picture; there the blue sky with soft clouds and the blurred '
         'street continue naturally. Keep EVERYTHING else exactly the same: the cart, the yellow-and-white awning, the '
         'grill and skewers, the pot, the menu board, the string lights, the flowers, the chairs, the pavement, the '
         'colours, the light and the framing.')


def hsv(a):
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    mx, mn = a.max(-1), a.min(-1); d = np.maximum(mx - mn, 1e-6); s = (mx - mn) / np.maximum(mx, 1e-6)
    hue = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    return hue, s, mx


def tree_mask(a):
    h, w = a.shape[:2]
    hue, s, v = hsv(a)
    green = (hue > 45) & (hue < 140) & (s > .3) & (v > .15)
    green[int(h * .42):] = False
    green = ndi.binary_closing(green, iterations=3)
    lab, n = ndi.label(green)
    out = {}
    for i in range(1, n + 1):
        ys, xs = np.where(lab == i)
        if len(ys) < 2500: continue
        if xs.min() <= 6:
            # the left crown touches the round tree behind it: keep only the crown (left of its rim, x < 76)
            m = lab == i; m[:, 76:] = False; m[478:] = False
            out['l'] = out.get('l', np.zeros_like(green)) | m
        elif xs.max() >= w - 7: out['r'] = out.get('r', np.zeros_like(green)) | (lab == i)
    res = {}
    for k, m in out.items():
        m = ndi.binary_fill_holes(m)
        # the closing above eats the outer 3-6 columns: the crown must run solid to the screen edge (user 2026-12-14:
        # "still seeing at the edges"), so copy the first full column out to the border
        if k == 'l':
            c = 8; m[:, :c] = m[:, c:c + 1]
        else:
            c = w - 9; m[:, c + 1:] = m[:, c:c + 1]
        res[k] = m
    return res


def vendor_mask(im):
    from rembg import new_session, remove
    x0, y0, x1, y1 = VENDOR_BOX
    crop = im.crop(VENDOR_BOX)
    cut = remove(crop, session=new_session('isnet-general-use'))
    m = np.zeros((im.height, im.width), bool)
    m[y0:y1, x0:x1] = np.asarray(cut.getchannel('A')) > 128
    lab, n = ndi.label(m)          # keep the biggest piece (her), drop stray bits of the cart
    if n > 1:
        sizes = ndi.sum(m, lab, range(1, n + 1)); m = lab == (1 + int(np.argmax(sizes)))
    return ndi.binary_fill_holes(m)


def masks():
    im = Image.open(SRC).convert('RGB')
    a = np.asarray(im).astype(float) / 255
    t = tree_mask(a); v = vendor_mask(im)
    return im, t, v


def mask():
    im, t, v = masks()
    allm = v.copy()
    for m in t.values(): allm |= m
    prev = Image.new('RGB', im.size, (255, 0, 255)); prev.paste(im, (0, 0), Image.fromarray((allm * 255).astype(np.uint8)))
    prev.save(WORK / 'mask_preview.png'); print('preview', WORK / 'mask_preview.png', list(t))


def plate():
    ms.NEG = ''
    r = ms.upload(SRC)
    g1.run(ms.edit_graph(PLATE, [r], 7171, 752, 1372, 4, True), WORK / 'plate_raw.png')


def bulbs(a):
    """warm bright little blobs = the string-light / cart bulbs (centres + radius, art px)."""
    hue, s, v = hsv(a)
    hot = (v > .93) & (hue > 30) & (hue < 62) & (s > .25)
    hot[:500] = False; hot[960:] = False            # the bulbs hang under the awning and on the cart front
    lab, n = ndi.label(hot)
    out = []
    for i in range(1, n + 1):
        ys, xs = np.where(lab == i)
        if not 6 <= len(ys) <= 400: continue
        if ys.max() - ys.min() > 30 or xs.max() - xs.min() > 30: continue
        out.append({'x': float(xs.mean()), 'y': float(ys.mean()), 's': float(max(np.ptp(xs), np.ptp(ys)) + 1)})
    return out


def build():
    im, t, v = masks()
    rgba_src = im.convert('RGBA')
    w, h = im.size
    raw = Image.open(WORK / 'plate_raw.png').convert('RGBA').resize(im.size, Image.LANCZOS)
    allm = v.copy()
    for m in t.values(): allm |= m
    area = ndi.gaussian_filter(ndi.binary_dilation(allm, iterations=10).astype(float), 4)[..., None]
    pl = np.asarray(rgba_src).astype(float) * (1 - area) + np.asarray(raw).astype(float) * area
    Image.fromarray(pl.astype(np.uint8), 'RGBA').convert('RGB').save(OUT / 'street_z5_plate.png')
    layers = {'w': w, 'h': h, 'leaves': [], 'hero': None}

    def cut(m, name, px, py):
        soft = ndi.gaussian_filter(m.astype(float), 1.0)
        if '_tree_' in name:   # no soft fade where the crown meets the screen edge
            side = slice(0, 4) if name.endswith('_l') else slice(w - 4, w)
            soft[:, side] = m[:, side]
        rgba = np.asarray(rgba_src).copy(); rgba[..., 3] = (soft * 255).astype(np.uint8)
        sp = Image.fromarray(rgba, 'RGBA'); bb = sp.getchannel('A').point(lambda q: 255 if q > 6 else 0).getbbox()
        sp.crop(bb).save(OUT / f'{name}.png')
        print(name, bb)
        return {'name': name, 'x': bb[0], 'y': bb[1], 'w': bb[2] - bb[0], 'h': bb[3] - bb[1], 'px': px, 'py': py}

    for side, m in t.items():
        # crowns sway from their trunk side: pivot at the outer edge, low
        layers['leaves'].append(cut(m, f'street_z5_tree_{side}', 0.0 if side == 'l' else 1.0, 0.0))
    layers['hero'] = cut(v, 'street_z5_vendor', .5, 0.0)          # breathes from the grill line
    a = np.asarray(im).astype(float) / 255
    # hand-placed (the colour search also caught the glazed food): string-light bulbs under the awning + cart front
    layers['lights'] = [{'x': x, 'y': y, 's': sz} for x, y, sz in
                        [(85, 562, 26), (117, 570, 26), (572, 570, 28), (603, 575, 26), (656, 586, 26), (735, 585, 26),
                         (345, 910, 24), (418, 910, 24), (555, 910, 24)]]
    layers['steam'] = [{'x': 540, 'y': 805}, {'x': 525, 'y': 800}, {'x': 252, 'y': 840}, {'x': 488, 'y': 838}]   # pot + the grill ends (not over her face)
    layers['grill'] = {'x0': 240, 'x1': 495, 'y': 845}
    json.dump(layers, open(OUT / 'street_z5_layers.json', 'w'), indent=1)
    print('lights', len(layers['lights']), 'wrote', OUT / 'street_z5_plate.png')


if __name__ == '__main__':
    {'mask': mask, 'plate': plate, 'build': build}[sys.argv[1]]()
