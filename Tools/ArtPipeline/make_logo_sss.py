"""Loading-screen logo for "Sizzle Streak Sort" (2026-12-01). New file only, the old "Grill Sort" logo stays.

  topper   = the grill lid, skewers, flames and steam from the old logo (Assets/GrillSort/Art/Loading/logo.png),
             with the old "Grill Sort" text plate cut away
  wordmark = ArtSource/Logo/logo_sss_v1_yellow_cyan.png (same wordmark as the app icon, made by compose_icon_title.py)
  out      = Assets/GrillSort/Art/Loading/logo_sss.png

Run:  python -I Tools/ArtPipeline/make_logo_sss.py   (from the project root)
"""
import os
import numpy as np
from PIL import Image
from scipy import ndimage

OLD = "Assets/GrillSort/Art/Loading/logo.png"
WORD = "ArtSource/Logo/logo_sss_v1_yellow_cyan.png"
OUT = "Assets/GrillSort/Art/Loading/logo_sss.png"
TOPPER_W = .66      # topper width / wordmark width
OVERLAP = .40       # how much of the topper's height hides behind the wordmark


def topper():
    im = Image.open(OLD).convert("RGBA")
    a = np.array(im, np.float32)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    navy = (b > r + 25) & (b > g) & (r < 90) & (a[..., 3] > 128)        # the old text plate's dark blue
    navy[:150] = False                                                    # nothing of the plate is that high
    plate = ndimage.binary_dilation(navy, iterations=14)
    plate = ndimage.binary_fill_holes(plate)
    # everything below the top of the plate's main body is text: drop it
    rows = np.where(navy.sum(1) > im.width * .5)[0]
    plate[rows[0]:] = True
    alpha = a[..., 3] * (~plate)
    alpha = ndimage.gaussian_filter(alpha, .8) * (~plate)               # soften the cut edge a little
    a[..., 3] = alpha
    t = Image.fromarray(a.astype(np.uint8), "RGBA")
    return t.crop(t.getbbox())


NAVY = (22, 36, 92)
NAVY_DEEP = (10, 18, 56)
PLATE_PX = 26       # thick dark slab around the whole wordmark (title logos: Candy Crush, Royal Match, Tasty Skewer)
DEPTH_PX = 22       # 3D depth under the slab


def plated(word):
    """The wordmark on one thick navy slab with a darker 3D depth band under it, so it reads on any background."""
    pad = PLATE_PX + DEPTH_PX + 6
    W, H = word.width + 2 * pad, word.height + 2 * pad
    a = np.zeros((H, W), bool)
    a[pad:pad + word.height, pad:pad + word.width] = np.array(word.getchannel("A")) > 90
    yy, xx = np.mgrid[-PLATE_PX:PLATE_PX + 1, -PLATE_PX:PLATE_PX + 1]
    slab = ndimage.binary_dilation(a, structure=(xx * xx + yy * yy) <= PLATE_PX * PLATE_PX)
    slab = ndimage.binary_fill_holes(slab)
    soft = lambda m: Image.fromarray((ndimage.gaussian_filter(m.astype(np.float32), 1.2) * 255).astype(np.uint8))
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    depth = np.zeros_like(slab)
    for dy in range(1, DEPTH_PX + 1):
        depth[dy:] |= slab[:-dy]
    out.paste(Image.new("RGBA", (W, H), NAVY_DEEP + (255,)), (0, 0), soft(depth))
    out.paste(Image.new("RGBA", (W, H), NAVY + (255,)), (0, 0), soft(slab))
    out.alpha_composite(word, (pad, pad))
    return out.crop(out.getbbox())


def main():
    word = Image.open(WORD).convert("RGBA")
    word = plated(word.crop(word.getbbox()))
    top = topper()
    tw = int(word.width * TOPPER_W); th = int(top.height * tw / top.width)
    top = top.resize((tw, th), Image.LANCZOS)
    pad = 8
    W = word.width + 2 * pad
    H = int(th * (1 - OVERLAP)) + word.height + 2 * pad
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    out.alpha_composite(top, ((W - tw) // 2, pad))
    out.alpha_composite(word, (pad, H - pad - word.height))
    out.save(OUT)
    print("wrote", OUT, out.size)


if __name__ == "__main__":
    if not os.path.exists(OLD):
        raise SystemExit("run from the project root")
    main()
