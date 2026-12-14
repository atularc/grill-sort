"""Loading screen = N2 beach shack (user pick 2026-12-14: "I would like to use this, but I want the back leaves flowing a
bit like real"). The two palm-leaf clusters in the top corners become their own sprites so the game can sway them; the
picture under them gets the sky / shack painted back in (Qwen edit, used ONLY inside the leaf mask, the rest stays the
original pixels).
  python -I Tools/ArtPipeline/make_beach_layers.py mask    -> work/leaf_mask_preview.png (check the cut)
  python -I Tools/ArtPipeline/make_beach_layers.py plate   -> work/plate_raw.png (local ComfyUI)
  python -I Tools/ArtPipeline/make_beach_layers.py build   -> Art/V2/Loading/beach_n2_plate.png, beach_n2_leaf_l/_r.png,
                                                              beach_n2_layers.json (rects + pivots in art px)"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage as ndi

sys.path.insert(0, str(Path(__file__).resolve().parent))
import gen_local_mockups as g1
ms = g1.ms

ROOT = g1.ROOT
SRC = ROOT / 'ArtSource/V2/loading_v6/N2_beach_shack.png'
WORK = ROOT / 'ArtSource/V2/loading_v6/n2_layers'
OUT = ROOT / 'Assets/GrillSort/Art/V2/Loading'
WORK.mkdir(parents=True, exist_ok=True)
PLATE = ('Edit image 1: remove the two palm-tree leaf clusters in the top-left and top-right corners completely. Fill where '
         'they were with the clear bright blue sky continuing naturally, and on the right with the top of the beach shack '
         'and its red-and-white striped awning continuing naturally. Keep EVERYTHING else exactly the same: the woman, the '
         'grill, the food, the sea, the clouds, the sand, the shack, the wooden counter, the colours, the lighting, the '
         'framing. No leaves, no trees.')


def leaf_mask(im):
    a = np.asarray(im.convert('RGB')).astype(float) / 255
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    mx, mn = a.max(-1), a.min(-1); d = np.maximum(mx - mn, 1e-6); s = (mx - mn) / np.maximum(mx, 1e-6)
    hue = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    h, w = r.shape
    green = (hue > 38) & (hue < 130) & (s > .22) & (mx > .12)
    green[int(h * .46):] = False
    green = ndi.binary_closing(green, iterations=3)
    lab, n = ndi.label(green)
    keep = np.zeros_like(green)
    for i in range(1, n + 1):
        ys, xs = np.where(lab == i)
        if len(ys) < 1500: continue
        if ys.min() > h * .05 and xs.min() > w * .02 and xs.max() < w * .98: continue   # must touch the top or a side
        keep |= lab == i
    keep = ndi.binary_fill_holes(keep)
    soft = ndi.gaussian_filter(keep.astype(float), 1.2)
    return keep, soft


def mask():
    im = Image.open(SRC).convert('RGB')
    keep, soft = leaf_mask(im)
    prev = Image.new('RGB', im.size, (255, 0, 255)); prev.paste(im, (0, 0), Image.fromarray((soft * 255).astype(np.uint8)))
    prev.save(WORK / 'leaf_mask_preview.png'); print('preview', WORK / 'leaf_mask_preview.png')


def plate():
    ms.NEG = ''
    r = ms.upload(SRC)
    g1.run(ms.edit_graph(PLATE, [r], 6161, 864, 1536, 4, True), WORK / 'plate_raw.png')


def build():
    im = Image.open(SRC).convert('RGBA')
    w, h = im.size
    keep, soft = leaf_mask(im)
    raw = Image.open(WORK / 'plate_raw.png').convert('RGBA').resize(im.size, Image.LANCZOS)
    # plate: the painted-in pixels only where the leaves were (+ a margin), the original everywhere else
    area = ndi.gaussian_filter(ndi.binary_dilation(keep, iterations=10).astype(float), 4)[..., None]
    pl = np.asarray(im).astype(float) * (1 - area) + np.asarray(raw).astype(float) * area
    Image.fromarray(pl.astype(np.uint8), 'RGBA').convert('RGB').save(OUT / 'beach_n2_plate.png')
    # leaves: one sprite per side, cropped, alpha = the soft mask
    rgba = np.asarray(im).copy(); rgba[..., 3] = (soft * 255).astype(np.uint8)
    layers = {'w': w, 'h': h, 'leaves': []}
    for side, (xa, xb) in (('l', (0, w // 2)), ('r', (w // 2, w))):
        sub = np.zeros_like(rgba); sub[:, xa:xb] = rgba[:, xa:xb]
        sp = Image.fromarray(sub, 'RGBA'); bb = sp.getchannel('A').point(lambda v: 255 if v > 6 else 0).getbbox()
        if not bb: continue
        sp = sp.crop(bb); name = f'beach_n2_leaf_{side}'
        sp.save(OUT / f'{name}.png')
        # pivot = where the fronds meet (the corner the cluster grows from), normalised inside the sprite
        px = 0.0 if side == 'l' else 1.0
        layers['leaves'].append({'name': name, 'x': bb[0], 'y': bb[1], 'w': bb[2] - bb[0], 'h': bb[3] - bb[1],
                                 'px': px, 'py': 1.0})
        print(name, bb)
    json.dump(layers, open(OUT / 'beach_n2_layers.json', 'w'), indent=1)
    print('wrote', OUT / 'beach_n2_plate.png')


if __name__ == '__main__':
    {'mask': mask, 'plate': plate, 'build': build}[sys.argv[1]]()
