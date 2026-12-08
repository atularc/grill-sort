"""Cut-out rig for the customers (Aaron 2026-12-07: "for the characters, you could look into cut-out rigging to
give them some simple movement").

Splits every Assets/GrillSort/Art/V2/Customers5/<name>.png (512x512 bust, from cut_people5.py) into two layers on the
same 512 canvas, so they line up exactly when drawn at the same rect:
  <name>_head.png  everything above the neck cut; its bottom FEATHER px fade out over the neck
  <name>_body.png  the bust with the head erased; it keeps OVERLAP px of the head above the cut, so the head can turn a
                   few degrees round its neck pivot without a gap at the seam
The neck cut comes from Customers5/neck_cuts.json. The pivot (x, y in 0..1 from the bottom-left, Unity sprite
convention) is the middle of the head at the cut; it is written to rig_pivots.json for GrillSortSetup.

Writes NEW files to Assets/GrillSort/Art/V2/Customers5Rig/ (OVERWRITE=1 to replace) + a preview sheet with the head
turned -3 / 0 / +3 degrees in Screenshots/aaron/rig_preview_v5.png.

Usage (repo root): python -I Tools/ArtPipeline/rig_people.py
"""
import json
import os

import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Assets", "GrillSort", "Art", "V2", "Customers5")
OUT = os.path.join(ROOT, "Assets", "GrillSort", "Art", "V2", "Customers5Rig")
# neck cuts (512 sprite px from the top, just under the chin), written by cut_people5.py
with open(os.path.join(SRC, "neck_cuts.json")) as _f:
    CUT = json.load(_f)
FEATHER = 14   # head fades out over this many rows above the cut
OVERLAP = 22   # the body keeps this many rows of the head above the cut (round the neck only)
NECK_W = 46    # half width of that neck window (source px)
EXT = 10       # at the sides the head reaches this far below the cut


def split(a, cut, cx):
    """Neck window (|x - cx| < NECK_W): the chin fades out over FEATHER rows onto the body, which keeps OVERLAP rows of
    the head under it. Sides (hair): the head stays solid down to EXT rows BELOW the cut and covers the body's top, so a
    turned head never opens a see-through gap or leaves a sliver of the old hair."""
    h, w = a.shape[:2]
    head = a.copy()
    body = a.copy()
    xs = np.abs(np.arange(w) - cx)
    neck = np.clip((NECK_W + 12 - xs) / 12.0, 0.0, 1.0)          # 1 in the neck window, 0 at the sides
    ys = np.arange(h)[:, None]
    feather = np.clip((cut - ys) / FEATHER, 0.0, 1.0)              # neck: 1 above, fading to 0 at the cut
    solid = (ys < cut + EXT).astype(float)                          # sides: solid to cut + EXT
    head_a = neck[None, :] * feather + (1 - neck[None, :]) * solid
    head[..., 3] = (head[..., 3] * head_a).astype(np.uint8)
    keep = (ys >= cut).astype(float) * np.ones((1, w))
    band = (ys >= cut - OVERLAP) & (ys < cut)
    keep = np.where(band, neck[None, :], keep)
    body[..., 3] = (body[..., 3] * keep).astype(np.uint8)
    return head, body


def pivot(a, cut):
    rows = a[max(0, cut - 60):cut - FEATHER, :, 3] > 40
    xs = np.nonzero(rows.any(0))[0]
    cx = (xs.min() + xs.max()) / 2 if len(xs) else 256
    return round(cx / 512, 4), round(1 - cut / 512, 4)


def main():
    over = os.environ.get("OVERWRITE") == "1"
    os.makedirs(OUT, exist_ok=True)
    pivots = {}
    previews = []
    for name, cut in CUT.items():
        a = np.asarray(Image.open(os.path.join(SRC, name + ".png")).convert("RGBA"))
        px, py = pivot(a, cut)
        head, body = split(a, cut, px * 512)
        pivots[name] = [px, py]
        for tag, arr in (("head", head), ("body", body)):
            p = os.path.join(OUT, f"{name}_{tag}.png")
            if os.path.exists(p) and not over:
                print("skip (exists)", os.path.relpath(p, ROOT))
                continue
            Image.fromarray(arr, "RGBA").save(p)
        # preview: head turned round the pivot
        row = []
        for ang in (-3, 0, 3):
            canvas = Image.new("RGBA", (512, 512), (205, 230, 250, 255))
            canvas.alpha_composite(Image.fromarray(body, "RGBA"))
            hi = Image.fromarray(head, "RGBA").rotate(ang, resample=Image.BICUBIC, center=(px * 512, (1 - py) * 512))
            canvas.alpha_composite(hi)
            row.append(canvas.resize((200, 200)))
        previews.append(row)
        print(f"{name}: cut {cut} pivot {px},{py}")
    with open(os.path.join(OUT, "rig_pivots.json"), "w") as f:
        json.dump(pivots, f, indent=1)
    sheet = Image.new("RGBA", (200 * 6, 200 * ((len(previews) + 1) // 2)), "white")
    for i, row in enumerate(previews):
        for j, im in enumerate(row):
            sheet.paste(im, ((i % 2) * 600 + j * 200, (i // 2) * 200))
    os.makedirs(os.path.join(ROOT, "Screenshots", "aaron"), exist_ok=True)
    sheet.save(os.path.join(ROOT, "Screenshots", "aaron", "rig_preview_v5.png"))


if __name__ == "__main__":
    main()
