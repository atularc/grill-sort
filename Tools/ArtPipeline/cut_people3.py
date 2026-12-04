# Customers v3 (2026-12-04, Aaron: "the characters lean too much toward a Chinese style ... follow the character style
# of Foodie Fever, which fits US users better" and "the food looks much bigger than the characters"). Three Figma sheets
# (ArtSource/V2/people3/sheet_a|b|c.png) of 4 Western-cartoon head-and-shoulders busts each, cut straight at mid-chest.
# White shirts touch that cut, so a dark line is drawn just under it before the white flood-fill (it closes them), then
# everything below the cut is dropped. Every bust is scaled by ONE factor (the sheets share head size and eye line) and
# bottom-aligned in a 512x512 box, so faces stay even. Out: Assets/GrillSort/Art/V2/Customers3/<name>.png
# Run: python -I Tools/ArtPipeline/cut_people3.py   (from the project root)
import os, sys
import numpy as np
from scipy import ndimage
from PIL import Image, ImageDraw, ImageFilter

# (copied from process_assets.py, which runs its whole pipeline on import)
def alpha_white(a, thresh=236):
    """Alpha mask: background = near-white region connected to the image border."""
    near = (a.min(axis=2) >= thresh).astype(np.uint8) * 255
    m = Image.fromarray(near, "L").copy()
    W, H = m.size
    seeds = [(x, 0) for x in range(0, W, 8)] + [(x, H - 1) for x in range(0, W, 8)] + \
            [(0, y) for y in range(0, H, 8)] + [(W - 1, y) for y in range(0, H, 8)]
    for s in seeds:
        if m.getpixel(s) == 255: ImageDraw.floodfill(m, s, 128)
    alpha = np.where(np.asarray(m) == 128, 0, 255).astype(np.uint8)
    al = Image.fromarray(alpha, "L").filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(1.2))
    A = np.asarray(al).astype(np.float32) / 255.0
    k = A[..., None]
    with np.errstate(divide="ignore", invalid="ignore"):
        un = (a - (1 - k) * 255.0) / np.maximum(k, 1e-3)   # remove white fringe
    rgb = np.where(k > 0.02, np.clip(un, 0, 255), 0)
    return np.dstack([rgb, A * 255]).astype(np.uint8)

def runs(mask1d, min_gap):
    """Return [start, end) spans of True, merging spans separated by gaps < min_gap."""
    idx = np.flatnonzero(mask1d)
    if not len(idx): return []
    spans, s, prev = [], idx[0], idx[0]
    for i in idx[1:]:
        if i - prev > min_gap: spans.append((s, prev + 1)); s = i
        prev = i
    spans.append((s, prev + 1)); return spans


SRC = "ArtSource/V2/people3"
OUT = "Assets/GrillSort/Art/V2/Customers3"
NAMES = {"sheet_a": ["skater", "afro", "beard", "ponytail"],
         "sheet_b": ["granny", "courier", "redhead", "varsity"],
         "sheet_c": ["kid", "boss", "gramps", "visor"]}
SCALE = .74            # sheet px -> sprite px (one factor for all, so the heads stay one size)
BOX = 512
# eye line measured per person on the cut (sprite px), levelled to EYE_Y (the kid stands a little lower)
EYE = {"skater": 270, "afro": 285, "beard": 252, "ponytail": 268, "granny": 280, "courier": 252,
       "redhead": 280, "varsity": 275, "kid": 305, "boss": 280, "gramps": 255, "visor": 275}
EYE_Y, KID_DROP = 272, 26
EYE_FIX = {n: EYE_Y + (KID_DROP if n == "kid" else 0) - e for n, e in EYE.items()}

def cut_sheet(path):
    a = np.asarray(Image.open(path).convert("RGB")).astype(np.float32)
    dark = (a.min(axis=2) < 200).sum(axis=1)
    rows = np.flatnonzero(dark > a.shape[1] * .25)
    y_cut = rows.max()                                   # the straight chest line (last busy row)
    b = a.copy(); b[y_cut + 1:y_cut + 3, :, :] = 40      # close the shirts at the cut
    rgba = alpha_white(b)
    rgba[y_cut:, :, 3] = 0                               # drop the line and everything under it
    A = rgba[:y_cut, :, 3] > 20
    # heads are well apart, shoulders may touch: find the 4 heads in the upper band, then cut between neighbours at
    # the emptiest column
    top = np.flatnonzero(A.any(axis=1))[0]
    band = A[top:top + int((y_cut - top) * .45)]
    heads = [h for h in runs(band.any(axis=0), 3) if h[1] - h[0] > 80]
    occ = A.sum(axis=0)
    cuts = [0] + [int(h0[1] + np.argmin(occ[h0[1]:h1[0] + 1])) for h0, h1 in zip(heads, heads[1:])] + [A.shape[1]]
    figs = []
    for x0, x1 in zip(cuts, cuts[1:]):
        part = rgba[:y_cut, x0:x1].copy()
        lab, n = ndimage.label(part[..., 3] > 20)             # keep the person, drop specks of the neighbours
        if n > 1:
            sizes = ndimage.sum(np.ones_like(lab), lab, range(1, n + 1))
            keep = ndimage.binary_dilation(lab == 1 + int(np.argmax(sizes)), iterations=2)
            part[..., 3] = np.where(keep, part[..., 3], 0)
        im = Image.fromarray(part, "RGBA")
        figs.append(im.crop(im.getbbox()))
    return figs

def main():
    os.makedirs(OUT, exist_ok=True)
    for sheet, names in NAMES.items():
        figs = cut_sheet(os.path.join(SRC, sheet + ".png"))
        assert len(figs) == len(names), (sheet, len(figs))
        for im, n in zip(figs, names):
            im = im.resize((round(im.width * SCALE), round(im.height * SCALE)), Image.LANCZOS)
            box = Image.new("RGBA", (BOX, BOX), (0, 0, 0, 0))
            x = (BOX - im.width) // 2; y = BOX - im.height + EYE_FIX.get(n, 0)
            if y < 0: im = im.crop((0, -y, im.width, im.height)); y = 0
            box.alpha_composite(im, (x, y))
            if y + im.height < BOX:                          # lifted: extend the clothes to the box bottom
                strip = im.crop((0, im.height - 6, im.width, im.height - 2)).resize((im.width, BOX - (y + im.height) + 4))
                box.alpha_composite(strip, (x, y + im.height - 4))
            box.save(os.path.join(OUT, n + ".png"), optimize=True)
            print(n, im.size)

if __name__ == "__main__":
    main()
