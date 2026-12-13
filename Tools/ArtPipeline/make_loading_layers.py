"""Loading screen R1 (kitchen) as separate layers (user 2026-12-13: "I like 1 ... make sure to have the character separate"):
  r1_plate.png  the kitchen WITHOUT her (local Qwen-Image-Edit removes her, everything else kept)
  r1_hero.png   her alone (rembg isnet-anime on the original, mask made solid, cut at the table edge)
  r1_front.png  the table in front of her (plate rows below the table edge), so she stands BEHIND the table
  r1_layers.json where she goes on the plate (normalised rect) - lower and a bit smaller than painted, so the logo
                 (17.5% from the top) clears her hat.
  python -I Tools/ArtPipeline/make_loading_layers.py plate     (ComfyUI, ~2 min)
  python -I Tools/ArtPipeline/make_loading_layers.py cut [preview_dir]
"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage

sys.path.insert(0, str(Path(__file__).resolve().parent))
import gen_local_mockups as g1
ms = g1.ms

ROOT = g1.ROOT
SRC = ROOT / 'ArtSource/V2/loading_refs/R1_kitchen.png'
WORK = ROOT / 'ArtSource/V2/loading_refs/r1_layers'
OUT = ROOT / 'Assets/GrillSort/Art/V2/Loading'
WORK.mkdir(parents=True, exist_ok=True)
TABLE_Y = 1122        # the table's top edge in the 864 x 1536 art
HERO_SCALE, HERO_DROP = .90, 80   # drawn smaller and lower than painted (px of the art), so the logo clears her hat

PLATE = ('Edit image 1: remove the woman completely, together with the plate of skewers she holds and her chef hat. Fill the '
         'space where she stood with the kitchen behind her, continuing naturally: the bright window with the sunny garden, '
         'the window frame, the wall, the kitchen counter and cabinets. Keep EVERYTHING else exactly the same: the copper '
         'pans, the stove with the wok and flames, the smoke, the wooden table, the sauce bottle, the bowl of veggies, the '
         'cutlery, the lighting, the colours, the framing. No people.')


def plate():
    ms.NEG = ''
    r = ms.upload(SRC)
    g1.run(ms.edit_graph(PLATE, [r], 4242, 864, 1536, 4, True), WORK / 'plate_raw.png')


def cut(prev=None):
    from rembg import new_session, remove
    src = Image.open(SRC).convert('RGB')
    W, H = src.size
    a = np.asarray(remove(src, session=new_session('isnet-anime')))[..., 3].astype(np.float32) / 255
    m = a > .12
    lab, n = ndimage.label(m)
    m = lab == (1 + np.argmax(ndimage.sum(m, lab, range(1, n + 1))))   # her only
    m = ndimage.binary_fill_holes(ndimage.binary_closing(m, iterations=4))
    m[TABLE_Y + 24:] = False                                              # hidden behind the table anyway
    soft = ndimage.gaussian_filter(m.astype(np.float32), 1.2)
    # keep rembg's fine edge where it is confident (hair), the solid mask inside
    alpha = np.where(ndimage.binary_erosion(m, iterations=3), 1., np.minimum(soft, np.maximum(a, soft * .9)))
    hero = Image.fromarray(np.dstack([np.asarray(src), (alpha * 255).astype(np.uint8)]), 'RGBA')
    box = hero.getbbox(); hero = hero.crop(box)
    hero.save(OUT / 'r1_hero.png')
    # the plate: the AI edit, back at the art size
    pl = Image.open(WORK / 'plate_raw.png').convert('RGB').resize((W, H), Image.LANCZOS)
    pl.save(OUT / 'r1_plate.png')
    # the table in front: plate rows from the table edge down, a 6 px soft top edge
    fa = np.zeros((H, W), np.float32); fa[TABLE_Y:] = 1
    fa = ndimage.gaussian_filter1d(fa, 3, axis=0); fa[TABLE_Y + 8:] = 1
    front = Image.fromarray(np.dstack([np.asarray(pl), (fa * 255).astype(np.uint8)]), 'RGBA')
    fb = front.getbbox(); front.crop(fb).save(OUT / 'r1_front.png')
    # her place: scaled about her bottom-centre, dropped
    x0, y0, x1, y1 = box
    w, h = (x1 - x0) * HERO_SCALE, (y1 - y0) * HERO_SCALE
    cx = (x0 + x1) / 2; by = y1 + HERO_DROP
    rect = {'w': W, 'h': H, 'x': cx - w / 2, 'y': by - h, 'rw': w, 'rh': h, 'frontY': fb[1]}
    json.dump(rect, open(OUT / 'r1_layers.json', 'w'))
    print('hero', box, '->', {k: round(v) for k, v in rect.items()})
    if prev:
        im = pl.convert('RGBA')
        hs = hero.resize((round(w), round(h)), Image.LANCZOS)
        im.alpha_composite(hs, (round(rect['x']), round(rect['y'])))
        im.alpha_composite(front.crop(fb), (0, fb[1]))
        im.convert('RGB').save(Path(prev) / 'r1_layers_preview.png')


if __name__ == '__main__':
    a = sys.argv[1:]
    if a[0] == 'plate':
        plate()
    else:
        cut(a[1] if len(a) > 1 else None)
