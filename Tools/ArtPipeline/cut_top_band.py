"""Cuts the top band art (2026-12-14) from ArtSource/V2/top_band (gen_local_top_band.py) into the game:
  bgtop  : bgtop_0.png lined up on grillhouse_window/background.png (scale 1.155, original row 0 = gen row 240 after
           scaling, found by a least-squares search) -> background_top.png = the 240 source px ABOVE the original,
           tone-matched to the original's top rows so the seam does not show.
  sign   : sign_<N>.png on white -> Art/V2/TopBand/sign.png (white flood-filled from the border, trimmed)
  lights : lights_<N>.png on white -> Art/V2/TopBand/lights.png
  rope   : the left rope of the cut sign.png (cols 168-222, rows 4-56, above the knot) -> Art/V2/TopBand/rope.png; in game it runs from
           the sign up to the light wire (StageLayout.PlaceTopBand)
  garland: garland_<N>.png (the string on three hooks, user 2026-12-14: the old strands' ends hung loose) -> garland.png
  knot   : the sign's rope knot (cols 166-222, rows 60-102), flipped: tied on the light wire where each rope meets it
  python -I Tools/ArtPipeline/cut_top_band.py [bgtop] [sign=N] [lights=N] [rope] [knot] [garland=N]
"""
import sys
from collections import deque
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / 'ArtSource/V2/top_band'
BGDIR = ROOT / 'Assets/GrillSort/Art/V2/Backgrounds/Options/grillhouse_window'
OUT = ROOT / 'Assets/GrillSort/Art/V2/TopBand'
EXT = 240          # source px above the original background
SCALE = 1.155      # gen px per original px


def bgtop():
    orig = Image.open(BGDIR / 'background.png').convert('RGB')
    g = Image.open(SRC / 'bgtop_0.png').convert('RGB')
    g = g.resize((1024, round(g.height / SCALE)), Image.LANCZOS)
    a = np.asarray(g, float)
    o = np.asarray(orig, float)
    ext = a[:EXT].copy()
    # tone match: the gen rows that overlap the original's top 40 rows tell the colour shift; apply it fully at the seam,
    # fading to half at the top (the wall far above has no reference)
    shift = (o[:40] - a[EXT:EXT + 40]).mean(axis=(0, 1))
    w = np.linspace(.5, 1., EXT)[:, None, None]
    ext = ext + shift * w
    # the last 12 rows blend into the original's first row, column by column (no visible line)
    for k in range(12):
        t = (k + 1) / 13
        r = EXT - 12 + k
        ext[r] = ext[r] * (1 - t) + o[0] * t
    Image.fromarray(np.clip(ext, 0, 255).astype(np.uint8)).save(BGDIR / 'background_top.png')
    print('background_top.png', ext.shape)


def cut_white(src: Path, dst: Path, tol=28, seeds=()):
    im = Image.open(src).convert('RGB')
    a = np.asarray(im).astype(int)
    h, w, _ = a.shape
    white = (a.min(axis=2) > 255 - tol)
    bgm = np.zeros((h, w), bool)
    q = deque([(y, x) for x in range(w) for y in (0, h - 1)] + [(y, x) for y in range(h) for x in (0, w - 1)]
              + [(int(fy * h), int(fx * w)) for fx, fy in seeds])   # white areas closed in by the art
    while q:
        y, x = q.popleft()
        if y < 0 or x < 0 or y >= h or x >= w or bgm[y, x] or not white[y, x]:
            continue
        bgm[y, x] = True
        q.extend(((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)))
    alpha = Image.fromarray(np.where(bgm, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2))
    al = np.asarray(alpha).astype(float) / 255.
    # un-premultiply the white fringe
    rgb = np.asarray(im).astype(float)
    with np.errstate(divide='ignore', invalid='ignore'):
        un = np.where(al[..., None] > .05, (rgb - 255 * (1 - al[..., None])) / np.maximum(al[..., None], .05), rgb)
    out = np.dstack([np.clip(un, 0, 255), al * 255]).astype(np.uint8)
    res = Image.fromarray(out, 'RGBA')
    res = res.crop(res.getbbox())
    pad = Image.new('RGBA', (res.width + 8, res.height + 8), (0, 0, 0, 0))
    pad.alpha_composite(res, (4, 4))
    OUT.mkdir(parents=True, exist_ok=True)
    pad.save(dst)
    print(dst.name, pad.size)


def main():
    args = sys.argv[1:]
    if 'bgtop' in args:
        bgtop()
    for a in args:
        if a.startswith('sign='):
            cut_white(SRC / f'sign_{a[5:]}.png', OUT / 'sign.png')
        if a == 'rope':
            s = Image.open(OUT / 'sign.png').convert('RGBA')
            s.crop((168, 4, 222, 56)).save(OUT / 'rope.png')
            print('rope.png')
        if a == 'knot':
            s = Image.open(OUT / 'sign.png').convert('RGBA')
            s.crop((166, 60, 222, 102)).transpose(Image.FLIP_TOP_BOTTOM).save(OUT / 'knot.png')
            print('knot.png')
        if a.startswith('garland='):
            cut_white(SRC / f'garland_{a[8:]}.png', OUT / 'garland.png', seeds=[(.3, .4), (.7, .4), (.2, .37), (.8, .37), (.4, .4), (.6, .4)])
        if a.startswith('lights='):
            cut_white(SRC / f'lights_{a[7:]}.png', OUT / 'lights.png')


if __name__ == '__main__':
    main()
