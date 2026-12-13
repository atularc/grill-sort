"""Customer set v5 (2026-12-08, the user's own 12 characters, ArtSource/V2/people5/<nn>_<name>_idle.png +
_blink_1..3.png, 720x720 transparent, every person already turned slightly to the left like Foodie Fever's cast).

Framing: every face scaled to ONE eye spacing (EYE_DIST px of the 512 sprite, x a factor per
kind of person) with the eyes on ONE line (EYE_Y), the chest cut (the source's bottom edge) repeated straight down so
every bust runs well behind the counter. Eye centres are found automatically: the blink frames differ from the idle
frame only round the eyes, so the closed-eye difference splits into a left and a right eye.

Blinks: the 3 blink frames (half shut, nearly shut, shut) are cut as small overlays for the head, feathered so only the
eyes change: Customers5Rig/<name>_blink1..3.png + blink_rects.json ([x, y, w, h] in the 512 sprite, y from the top).
The overlays share one rect per person, so the game swaps their sprite only.

Writes NEW files (OVERWRITE=1 to replace): Art/V2/Customers5/<name>.png + neck_cuts.json, Art/V2/Customers5Rig/
blink overlays, lineup Screenshots/aaron/people5_lineup.png. Then: python -I Tools/ArtPipeline/rig_people.py
Usage (repo root): python -I Tools/ArtPipeline/cut_people5.py
"""
import glob
import json
import os

import numpy as np
from PIL import Image, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "ArtSource", "V2", "people5")
OUT = os.path.join(ROOT, "Assets", "GrillSort", "Art", "V2", "Customers5")
RIG = os.path.join(ROOT, "Assets", "GrillSort", "Art", "V2", "Customers5Rig")
EYE_DIST, EYE_Y = 72, 262       # in the 512 sprite (same as v4)
# chin (source px from the top, measured by hand at the middle of the jaw); the neck cut goes CHIN_PAD below it
CHIN = {"granny": 460, "ponytail_girl": 474, "curly_lady": 523, "bun_lady": 530, "hoodie_boy": 484,
        "curly_boy": 597, "braid_girl": 569, "blond_guy": 450, "ginger_boy": 568, "pigtails_girl": 544,
        "bob_girl": 467, "braids_lady": 451}
CHIN_PAD = 14
KIND = {"blond_guy": "man", "ponytail_girl": "teen", "hoodie_boy": "teen", "curly_boy": "teen", "bob_girl": "teen",
        "braid_girl": "kid", "ginger_boy": "kid", "pigtails_girl": "kid"}
SIZE = {"man": (.93, -2), "woman": (1.0, 0), "teen": (.95, 6), "kid": (.88, 16)}   # eye-spacing factor, eye-line shift (man was 1.1, -14, then 1.0, -6: user 2026-12-13 found the blond guy too big, twice)
BOTTOM_ROW = 714   # a clean row of clothes just above the source's bottom edge, repeated downward
BOTTOM = {"curly_boy": 697}   # striped shirt: repeat a teal row, not the white stripe
SLOPE_ROWS, SHOULDER_T = 30, 90   # shoulder slope measured over the last 30 source rows; it eases off over ~90 rows


def eyes(idle, shut):
    """Left / right eye centres from where the shut-eye frame differs from the idle one."""
    d = np.abs(idle.astype(int) - shut.astype(int)).max(-1) > 24
    ys, xs = np.nonzero(d)
    cols = d.sum(0)
    x0, x1 = xs.min(), xs.max()
    sx = min(range(x0 + (x1 - x0) * 3 // 10, x0 + (x1 - x0) * 7 // 10), key=lambda x: cols[x])
    l = np.nonzero(d[:, :sx]); r = np.nonzero(d[:, sx:])
    return l[1].mean(), r[1].mean() + sx, (l[0].mean() + r[0].mean()) / 2


def place(rgba, k, ox, oy):
    """Scale an (extended) RGBA source by k and drop it on the 512 canvas at offset (ox, oy)."""
    full = Image.fromarray(rgba)
    im = full.resize((round(full.width * k), round(full.height * k)), Image.LANCZOS)
    canvas = Image.new("RGBA", (im.width + 1024 + abs(ox), im.height + 1024 + abs(oy)), (0, 0, 0, 0))
    canvas.alpha_composite(im, (ox + 512, oy + 512))
    return canvas.crop((512, 512, 1024, 1024))


def extend(a, name):
    """Continue the bust below the source's bottom edge. A straight repeat of the last row gave every shirt hard vertical
    sides (user 2026-12-08: "this seems cut"), so each new row is that row with its left and right halves stretched
    outward: the shoulders keep the slope they had over the last SLOPE_ROWS rows (hair ending at the side gives 0),
    easing off over SHOULDER_T rows like a real shoulder line."""
    r = BOTTOM.get(name, BOTTOM_ROW)
    row = a[r]
    h, w = a.shape[:2]

    def edges(y):
        xs = np.nonzero(a[y, :, 3] > 128)[0]
        return xs.min(), xs.max()
    l1, r1 = edges(r)
    l0, r0 = edges(r - SLOPE_ROWS)
    cx = (l1 + r1) / 2
    sl = float(np.clip((l0 - l1) / SLOPE_ROWS, 0.15, 0.9))   # px per row each side widens
    sr = float(np.clip((r1 - r0) / SLOPE_ROWS, 0.15, 0.9))
    xs = np.arange(w, dtype=float)
    rows = []
    for t in range(1, 421):
        e = SHOULDER_T * (1 - np.exp(-t / SHOULDER_T))         # eased growth
        dl, dr = sl * e, sr * e
        # output x -> source x: left half squeezed toward cx by (cx - l1) / (cx - l1 + dl), right likewise
        src = np.where(xs < cx, cx - (cx - xs) * (cx - l1) / (cx - l1 + dl), cx + (xs - cx) * (r1 - cx) / (r1 - cx + dr))
        i0 = np.clip(np.floor(src).astype(int), 0, w - 1)
        i1 = np.clip(i0 + 1, 0, w - 1)
        f = (src - np.floor(src))[:, None]
        rows.append((row[i0] * (1 - f) + row[i1] * f).astype(np.uint8))
    return np.concatenate([a[:r], np.stack(rows)], 0)


def main():
    over = os.environ.get("OVERWRITE") == "1"
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(RIG, exist_ok=True)
    cuts, rects, tiles = {}, {}, []

    def save(img, path):
        if os.path.exists(path) and not over:
            print("skip (exists)", os.path.relpath(path, ROOT))
        else:
            img.save(path)

    for p in sorted(glob.glob(os.path.join(SRC, "*_idle.png"))):
        stem = os.path.basename(p)[:-9]            # 01_granny
        name = stem.split("_", 1)[1]               # granny
        idle = np.asarray(Image.open(p).convert("RGBA"))
        blinks = [np.asarray(Image.open(os.path.join(SRC, f"{stem}_blink_{i}.png")).convert("RGBA")) for i in (1, 2, 3)]
        lx, rx, ey = eyes(idle, blinks[2])
        sf, sy = SIZE[KIND.get(name, "woman")]
        k = EYE_DIST * sf / float(rx - lx)
        ox = round(256 - (lx + rx) / 2 * k)
        oy = round(EYE_Y + sy - ey * k)
        base = place(extend(idle, name), k, ox, oy)
        save(base, os.path.join(OUT, name + ".png"))
        cuts[name] = round(EYE_Y + sy + (CHIN[name] + CHIN_PAD - ey) * k)
        tiles.append(base)
        # blink overlays: feathered to where any blink frame differs, cropped to one shared rect
        b = np.asarray(base).astype(int)
        frames = [np.asarray(place(extend(f, name), k, ox, oy)) for f in blinks]
        diff = np.zeros(b.shape[:2], bool)
        for f in frames:
            diff |= np.abs(f.astype(int) - b).max(-1) > 10
        m = Image.fromarray((diff * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(3))
        m = np.asarray(m).astype(float) / 255
        ys, xs = np.nonzero(m > .01)
        x0, y0, x1, y1 = xs.min() - 2, ys.min() - 2, xs.max() + 3, ys.max() + 3
        rects[name] = [int(x0), int(y0), int(x1 - x0), int(y1 - y0)]
        for i, f in enumerate(frames, 1):
            o = f.copy()
            o[..., 3] = (o[..., 3] * m).astype(np.uint8)
            save(Image.fromarray(o[y0:y1, x0:x1], "RGBA"), os.path.join(RIG, f"{name}_blink{i}.png"))
        print(f"{name}: eyes {lx:.0f},{rx:.0f} @ {ey:.0f}  scale {k:.3f}  neck {cuts[name]}  blink rect {rects[name]}")
    with open(os.path.join(OUT, "neck_cuts.json"), "w") as f:
        json.dump(cuts, f, indent=1)
    with open(os.path.join(RIG, "blink_rects.json"), "w") as f:
        json.dump(rects, f, indent=1)
    sheet = Image.new("RGBA", (256 * 6, 256 * ((len(tiles) + 5) // 6)), (176, 214, 232, 255))
    for i, t in enumerate(tiles):
        sheet.alpha_composite(t.resize((256, 256), Image.LANCZOS), ((i % 6) * 256, (i // 6) * 256))
    os.makedirs(os.path.join(ROOT, "Screenshots", "aaron"), exist_ok=True)
    sheet.save(os.path.join(ROOT, "Screenshots", "aaron", "people5_lineup.png"))


if __name__ == "__main__":
    main()
