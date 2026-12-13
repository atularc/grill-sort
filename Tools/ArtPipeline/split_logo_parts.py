"""Split the loading logo (Art/Loading/logo_sss_v3.png) into layers for a Foodie Fever-style build-up animation
(user 2026-12-13: their logo "animates good, not ours"): the backing (cream rim + brown plate, letters and foods
painted out) and one sprite per letter / food disc.

How: everything on the plate that is not plate-brown (letters, food discs) is foreground; the cream rim (touching the
logo's edge) is left on the plate. An opening cuts the thin skewer stick so each food is its own piece (the stick stays
on the plate). Each piece takes its pixels within GROW px of itself (nearest piece wins), so its brown outline and
shadow come along; the plate is inpainted brown under the pieces.

Writes NEW files: Art/Loading/LogoParts/plate.png, part_<row>_<i>.png, parts.json ({name, row, x, y, w, h}: centre and
size in the 1200 x 874 logo's px, y from the top). Rows: 0 = SIZZLE, 1 = STREAK, 2 = the SORT foods.
Usage (repo root): python -I Tools/ArtPipeline/split_logo_parts.py
"""
import json
import os

import cv2
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Assets", "GrillSort", "Art", "Loading", "logo_sss_v3.png")
OUT = os.path.join(ROOT, "Assets", "GrillSort", "Art", "Loading", "LogoParts")
RIM = 24          # px of the cream rim (from the logo's transparent edge) that always stays on the plate
GROW = 13         # a piece keeps the pixels this close to it (its brown outline + shadow)
OPEN = 7          # opening radius: cuts the skewer stick (~10 px) between the foods
ROWS = (390, 555)  # y splits between the three rows


FILL = np.array([80, 31, 12])   # the plate's chocolate (median of the dark brown inside the logo)
FOOD_SPLIT = (359, 600, 833)    # x between the SORT foods (corn | cucumber | onion | tomato)


def main():
    os.makedirs(OUT, exist_ok=True)
    im = np.asarray(Image.open(SRC).convert("RGBA")).astype(np.int32)
    r, g, b, a = im[..., 0], im[..., 1], im[..., 2], im[..., 3]
    solid = a > 200
    edge = ndi.distance_transform_edt(a > 8)
    brown = (r < 190) & (r >= g) & (g >= b) & (g > .3 * r)
    fg = solid & ~brown & (edge > RIM)
    k = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * OPEN + 1, 2 * OPEN + 1))
    core = cv2.morphologyEx(fg.astype(np.uint8), cv2.MORPH_OPEN, k) > 0
    lab, n = ndi.label(core)
    # rim bits (the cream rim's inner curls, touching the RIM cut-off) stay on the plate
    rimkeep = np.zeros(a.shape, bool)
    letters = []
    for i, sl in enumerate(ndi.find_objects(lab), 1):
        m = lab[sl] == i
        if m.sum() < 1500:
            continue
        mn = edge[sl][m].min()
        cy = (sl[0].start + sl[0].stop) / 2
        if mn < RIM + 5:
            rimkeep[sl] |= m
        elif cy < ROWS[1]:
            letters.append(i)
    rimkeep = cv2.dilate(rimkeep.astype(np.uint8), np.ones((7, 7), np.uint8)) > 0
    # labels: SIZZLE / STREAK letters = their components; the foods = 4 x-ranges of the bottom band
    lab2 = np.where(np.isin(lab, letters), lab, 0)
    ids = {}
    for L in letters:
        ys, xs = np.nonzero(lab2 == L)
        ids[L] = (0 if ys.mean() < ROWS[0] else 1, xs.mean())
    yy, xx = np.mgrid[0:a.shape[0], 0:a.shape[1]]
    band = (yy >= ROWS[1] - 15)
    food = np.digitize(xx, FOOD_SPLIT)          # 0..3
    base = 10000
    lab2 = np.where(band & core & ~rimkeep, base + food, lab2)
    for f in range(4):
        ids[base + f] = (2, f)
    # the whole cream rim = the light shape that touches the logo's edge (it curls inward in places); it and the dark
    # line along it stay on the plate, never on a piece
    light = solid & (im[..., :3].min(-1) > 150)
    ll, _ = ndi.label(light)
    rim_ids = np.unique(ll[(edge < 12) & light])
    rim = np.isin(ll, rim_ids[rim_ids > 0])
    rim = cv2.dilate(rim.astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (13, 13))) > 0
    inner = (edge > RIM + 6) & ~rimkeep & ~rim
    dist, (iy, ix) = ndi.distance_transform_edt(lab2 == 0, return_indices=True)
    near = lab2[iy, ix]
    near = np.where(band & (near >= base), base + food, near)   # the bottom band splits by x only
    # a piece keeps what differs from the plate's chocolate; what looks like the chocolate stays the plate's
    diff = np.abs(im[..., :3] - FILL).max(-1)
    hard = (diff > 30) & inner   # clean pieces (user 2026-12-13: "it should be clean"): a hard cut + 1 px AA, no faded halo
    order = sorted(ids, key=lambda L: ids[L])
    meta, count = [], {}
    for L in order:
        row = ids[L][0]
        i = count.get(row, 0); count[row] = i + 1
        cell = (near == L) & inner
        m = (hard & cell).astype(np.uint8)
        m = cv2.morphologyEx(m, cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
        cl, cn = ndi.label(m)
        if cn > 1:   # drop specks: keep the blobs over 1% of the piece
            sz = ndi.sum(m, cl, range(1, cn + 1))
            m = np.isin(cl, [j + 1 for j, v in enumerate(sz) if v > .01 * sz.max()]).astype(np.uint8)
        m = cv2.morphologyEx(m, cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8))
        al = cv2.GaussianBlur(m.astype(np.float32), (0, 0), .7) * (a / 255.0)
        part = im.copy()
        part[..., 3] = np.clip(al * 255, 0, 255).astype(np.int32)
        ys, xs = np.nonzero(part[..., 3] > 3)
        x0, y0, x1, y1 = xs.min(), ys.min(), xs.max() + 1, ys.max() + 1
        name = f"part_{row}_{i}"
        Image.fromarray(part[y0:y1, x0:x1].astype(np.uint8), "RGBA").save(os.path.join(OUT, name + ".png"))
        meta.append({"name": name, "row": row, "x": round((x0 + x1) / 2, 1), "y": round((y0 + y1) / 2, 1),
                     "w": int(x1 - x0), "h": int(y1 - y0)})
    # the plate: rim (+ its curls) as painted, the inside flat chocolate, softly joined
    keep = (~inner).astype(np.float32)
    keep = cv2.GaussianBlur(keep, (0, 0), 1.5)
    keep = np.maximum(keep, (~inner).astype(np.float32))
    rgb = im[..., :3] * keep[..., None] + FILL * (1 - keep[..., None])
    plate = np.dstack([rgb, a]).astype(np.uint8)
    Image.fromarray(plate, "RGBA").save(os.path.join(OUT, "plate.png"))
    with open(os.path.join(OUT, "parts.json"), "w") as f:
        json.dump({"w": int(a.shape[1]), "h": int(a.shape[0]), "parts": meta}, f, indent=1)
    print(count, "parts")
    # preview: plate | parts pulled out | everything put back together (must equal the original)
    W, H = a.shape[1], a.shape[0]
    sheet = Image.new("RGBA", (W * 3, H), (80, 31, 12, 255))   # the plate's brown, as in game
    sheet.alpha_composite(Image.fromarray(plate, "RGBA"), (0, 0))
    comp = Image.fromarray(plate, "RGBA")
    for p in meta:
        sp = Image.open(os.path.join(OUT, p["name"] + ".png"))
        at = (int(p["x"] - p["w"] / 2), int(p["y"] - p["h"] / 2))
        sheet.alpha_composite(sp, (W + at[0], at[1]))
        comp.alpha_composite(sp, at)
    sheet.alpha_composite(comp, (2 * W, 0))
    sheet.convert("RGB").save(os.path.join(ROOT, "Screenshots", "s03", "logo_parts_preview.png"))
    err = np.abs(np.asarray(comp).astype(int)[..., :3] - im[..., :3]).max(-1)[a > 200]
    print("rebuilt vs original: mean err %.1f, 99th pct %d" % (err.mean(), np.percentile(err, 99)))


if __name__ == "__main__":
    main()
