# Art direction v2 (2026-12-04, market-level reskin): cuts the Figma sheets in ArtSource/V2/sheets/ into single
# transparent sprites in ArtSource/V2/cut/<group>/<name>.png. Sheets that Figma returned already transparent (RGBA)
# are split as they are; white-background sheets get the border flood-fill cut (white inside an outline is kept).
# Usage (repo root):  python -I Tools/ArtPipeline/cut_v2.py
# Never overwrites unless OVERWRITE=1.
import os, numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SHEETS = os.path.join(ROOT, "ArtSource", "V2", "sheets")
OUT = os.path.join(ROOT, "ArtSource", "V2", "cut")

# sheet -> (group, item names in reading order: rows top to bottom, left to right)
JOBS = {
    "kfood_sheet1.png": ("food", ["tteok", "eomuk", "dakkochi", "samgyeopsal"]),
    "kfood_sheet2.png": ("food", ["sotteok", "galbi", "king_oyster", "green_chili"]),
    "people_sheet1.png": ("people", ["rider", "idol", "ajumma"]),
    "people_sheet2.png": ("people", ["office", "student", "grandpa"]),
    "people_sheet3.png": ("people", ["critic", "builder", "taekwondo"]),
    "people_sheet4.png": ("people", ["tourist", "_removed", "firefighter"]),
    # people v2b (2026-12-04, user: "customers are not good"): Foodie Fever-style 2D painted, head to hips, arms + poses
    "people2_sheet1b.png": ("people2", ["rider", "idol", "ajumma"]),
    "people2_sheet2.png": ("people2", ["office", "student", "grandpa"]),
    "people2_sheet3.png": ("people2", ["critic", "builder", "taekwondo"]),
    "people2_sheet4.png": ("people2", ["tourist", "_removed", "firefighter"]),   # middle one removed (user 2026-12-04)
    "people2_sheet5.png": ("people2", ["jogger", "gamer", "chef"]),
    "trays_sheet1.png": ("board", ["tray_grill", "tray_helper", "tray_locked"]),
    "props_sheet1.png": ("props", ["fan", "sauce_bottle", "brush", "flame_strip"]),
    "icons_sheet1.png": ("icons", ["undo", "hint", "shuffle", "add_tray", "coin", "star", "settings", "heart", "lock"]),
}

def alpha_white(a, thresh=238):
    near = (a.min(axis=2) >= thresh).astype(np.uint8) * 255
    m = Image.fromarray(near, "L").copy()
    W, H = m.size
    seeds = [(x, 0) for x in range(0, W, 6)] + [(x, H - 1) for x in range(0, W, 6)] + \
            [(0, y) for y in range(0, H, 6)] + [(W - 1, y) for y in range(0, H, 6)]
    for s in seeds:
        if m.getpixel(s) == 255: ImageDraw.floodfill(m, s, 128)
    alpha = np.where(np.asarray(m) == 128, 0, 255).astype(np.uint8)
    al = Image.fromarray(alpha, "L").filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(1.0))
    A = np.asarray(al).astype(np.float32) / 255.0
    k = A[..., None]
    with np.errstate(divide="ignore", invalid="ignore"):
        un = (a - (1 - k) * 255.0) / np.maximum(k, 1e-3)
    rgb = np.where(k > 0.02, np.clip(un, 0, 255), 0)
    return np.dstack([rgb, A * 255]).astype(np.uint8)

def components(mask, min_area):
    """Bounding boxes of connected blobs (4-neighbour), biggest-first filtered by area, via a cheap label pass."""
    from collections import deque
    H, W = mask.shape
    seen = np.zeros_like(mask, bool)
    boxes = []
    ys, xs = np.nonzero(mask[::4, ::4])          # coarse seeds keep it fast
    for y, x in zip(ys * 4, xs * 4):
        if seen[y, x] or not mask[y, x]: continue
        q = deque([(y, x)]); seen[y, x] = True
        y0 = y1 = y; x0 = x1 = x; n = 0
        while q:
            cy, cx = q.popleft(); n += 1
            y0 = min(y0, cy); y1 = max(y1, cy); x0 = min(x0, cx); x1 = max(x1, cx)
            for ny, nx in ((cy + 1, cx), (cy - 1, cx), (cy, cx + 1), (cy, cx - 1)):
                if 0 <= ny < H and 0 <= nx < W and mask[ny, nx] and not seen[ny, nx]:
                    seen[ny, nx] = True; q.append((ny, nx))
        if n >= min_area: boxes.append((x0, y0, x1 + 1, y1 + 1, n))
    return boxes

def largest_blob(m):
    """Boolean mask of the biggest 8-connected blob in m (PIL flood fill on a label image)."""
    from collections import deque
    H, W = m.shape; lab = np.zeros((H, W), np.int32); best, best_n, cur = 0, 0, 0
    for y0 in range(0, H, 3):
        for x0 in range(0, W, 3):
            if m[y0, x0] and not lab[y0, x0]:
                cur += 1; q = deque([(y0, x0)]); lab[y0, x0] = cur; n = 0
                while q:
                    y, x = q.popleft(); n += 1
                    for ny in (y - 1, y, y + 1):
                        for nx in (x - 1, x, x + 1):
                            if 0 <= ny < H and 0 <= nx < W and m[ny, nx] and not lab[ny, nx]:
                                lab[ny, nx] = cur; q.append((ny, nx))
                if n > best_n: best, best_n = cur, n
    return lab == best

def merge(boxes, gap):
    """Merge boxes that overlap or sit closer than gap (pieces of one item, e.g. a leek next to chicken)."""
    boxes = [list(b[:4]) for b in boxes]
    changed = True
    while changed:
        changed = False
        for i in range(len(boxes)):
            for j in range(i + 1, len(boxes)):
                a, b = boxes[i], boxes[j]
                if a[0] - gap < b[2] and b[0] - gap < a[2] and a[1] - gap < b[3] and b[1] - gap < a[3]:
                    boxes[i] = [min(a[0], b[0]), min(a[1], b[1]), max(a[2], b[2]), max(a[3], b[3])]
                    del boxes[j]; changed = True; break
            if changed: break
    return boxes

def reading_order(boxes):
    boxes = sorted(boxes, key=lambda b: (b[1] + b[3]) / 2)
    rows, row = [], []
    for b in boxes:
        if row and (b[1] + b[3]) / 2 - (row[-1][1] + row[-1][3]) / 2 > (b[3] - b[1]) * 0.5:
            rows.append(row); row = []
        row.append(b)
    if row: rows.append(row)
    return [b for r in rows for b in sorted(r, key=lambda b: b[0])]

def main():
    for sheet, (group, names) in JOBS.items():
        src = os.path.join(SHEETS, sheet)
        if not os.path.exists(src): print("missing", sheet); continue
        im = Image.open(src)
        rgba = np.array(im.convert("RGBA")) if im.mode == "RGBA" else alpha_white(np.asarray(im.convert("RGB")).astype(np.float32))
        mask = rgba[..., 3] > 24
        area = mask.shape[0] * mask.shape[1]
        if group == "people2":   # figures touch: cut at the thinnest columns between them, keep the main blob
            W_ = mask.shape[1]
            c = np.convolve(mask.sum(axis=0), np.ones(15) / 15, mode="same")
            n = len(names); cuts = [0]
            for k in range(1, n):
                lo, hi = int(W_ * (k / n - 0.12)), int(W_ * (k / n + 0.12))
                cuts.append(lo + int(np.argmin(c[lo:hi])))
            cuts.append(W_)
            boxes = []
            for x0, x1 in zip(cuts[:-1], cuts[1:]):
                keep = largest_blob(mask[:, x0:x1])
                rgba[:, x0:x1, 3] = np.where(keep, rgba[:, x0:x1, 3], 0)
                ys, xs = np.nonzero(keep)
                boxes.append((x0 + xs.min(), ys.min(), x0 + xs.max() + 1, ys.max() + 1))
        else:
            boxes = reading_order(merge(components(mask, area // 400), gap=14))
        if len(boxes) != len(names):
            print(f"!! {sheet}: found {len(boxes)} items, expected {len(names)}; skipped"); continue
        os.makedirs(os.path.join(OUT, group), exist_ok=True)
        for (x0, y0, x1, y1), name in zip(boxes, names):
            if name.startswith("_"): continue
            dst = os.path.join(OUT, group, name + ".png")
            if os.path.exists(dst) and os.environ.get("OVERWRITE") != "1":
                print("  keep", group, name); continue
            item = rgba[y0:y1, x0:x1].copy()
            # drop stray specks from neighbours that fall inside the box
            img = Image.fromarray(item, "RGBA")
            p = max(4, int(max(img.size) * 0.03))
            c = Image.new("RGBA", (img.width + 2 * p, img.height + 2 * p), (0, 0, 0, 0)); c.paste(img, (p, p))
            c.save(dst, optimize=True)
            print("  ", group, name, c.size)

if __name__ == "__main__":
    main()
