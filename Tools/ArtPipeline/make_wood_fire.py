"""Wood tray with the always-visible fire (user 2026-12-05: "the fire below is really bad, I only see it when I pick an
item ... it should be visible all the time, we had it better 5 days ago, check what Aaron said").
Aaron's rules (CLAUDE.md): the coal glow on its own layer with a gentle flicker + ember shimmer, always on; unfinished
grills only slightly dimmer (he found the dark version too dark), a finished grill full brightness.
The v2 wood tray baked dead coals (tray_wood) vs bright coals (tray_wood_lit) into one picture, so the fire only showed
on a tap. This puts the old split fire layers (grill_cartoon[_dim]_{bed,front,hot_a,hot_b}) inside the wood frame:
  Generated/tray_wood_fire[_dim]_bed.png    glowing coal bed (drawn first, breathes)
  Generated/tray_wood_fire[_dim]_hot_a/b.png ember shimmer patches
  Generated/tray_wood_fire[_dim]_front.png  wood frame + coals + bars, glow gaps cut out
  Generated/tray_wood_fire_helper_front.png  helper tray: same fire, brushed-steel frame
All 360x1540 like tray_wood.png. NEW files; nothing overwritten.
"""
import os
from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
GEN = os.path.join(ROOT, "Assets", "GrillSort", "Art", "Generated")
WOOD = os.path.join(ROOT, "Assets", "GrillSort", "Art", "V2", "Board", "tray_wood.png")

OLD_IN = (42, 40, 326, 1778)          # inside the red enamel frame of the old 373x1818 grill
WOOD_IN = (50, 73, 309, 1418)         # opening of the 360x1540 wood tray
RADIUS = 12
PAD = 8                               # fire continues a little under the wood so no gap shows


def opening_mask(size, grow=0):
    m = Image.new("L", size, 0)
    x0, y0, x1, y1 = WOOD_IN
    ImageDraw.Draw(m).rounded_rectangle((x0 - grow, y0 - grow, x1 + grow, y1 + grow), radius=RADIUS + grow, fill=255)
    return m


def fit_interior(old_path, size):
    src = Image.open(old_path).convert("RGBA").crop(OLD_IN)
    x0, y0, x1, y1 = WOOD_IN
    w, h = x1 - x0 + 2 * PAD, y1 - y0 + 2 * PAD
    out = Image.new("RGBA", size, (0, 0, 0, 0))
    out.paste(src.resize((w, h), Image.LANCZOS), (x0 - PAD, y0 - PAD))
    clip = opening_mask(size, PAD)
    a = Image.composite(out.split()[3], Image.new("L", size, 0), clip)
    out.putalpha(a)
    return out


def main():
    wood = Image.open(WOOD).convert("RGBA")
    size = wood.size
    frame = wood.copy()
    hole = opening_mask(size)
    fa = frame.split()[3]
    frame.putalpha(Image.composite(Image.new("L", size, 0), fa, hole))   # wood frame only, opening cleared
    for stage in ("", "_dim"):
        for part in ("bed", "hot_a", "hot_b"):
            img = fit_interior(os.path.join(GEN, f"grill_cartoon{stage}_{part}.png"), size)
            name = f"tray_wood_fire{stage}_{part}.png"
            img.save(os.path.join(GEN, name)); print("wrote", name)
        front = fit_interior(os.path.join(GEN, f"grill_cartoon{stage}_front.png"), size)
        front.alpha_composite(frame)
        name = f"tray_wood_fire{stage}_front.png"
        front.save(os.path.join(GEN, name)); print("wrote", name)
    # helper tray (user 2026-12-05: "same coals and flames, but the grill should look a little different"): the same fire
    # in the same frame shape, recoloured to brushed steel so it never reads as a customer tray
    lum = frame.convert("L")
    steel = Image.new("RGBA", size)
    lo, hi = (44, 50, 64), (200, 208, 222)
    lut = [tuple(int(lo[c] + (hi[c] - lo[c]) * min(1, (v / 255) ** .8 * 1.08)) for c in range(3)) for v in range(256)]
    px = [lut[v] + (0,) for v in lum.get_flattened_data()]
    steel.putdata(px)
    steel.putalpha(frame.split()[3])
    helper = fit_interior(os.path.join(GEN, "grill_cartoon_dim_front.png"), size)
    helper.alpha_composite(steel)
    helper.save(os.path.join(GEN, "tray_wood_fire_helper_front.png")); print("wrote tray_wood_fire_helper_front.png")


if __name__ == "__main__":
    main()
