"""Frame a generated loading key art for the logo (2026-12-13): moves the picture DOWN by D px (the bottom D px are cut,
the sky above the old top edge is a mirrored + blurred copy of the top band), so the logo (centred 17.5% from the top,
GrillSortSetup.LoadingLogoY) sits above the hero's head like Foodie Fever's, not on it.
  python -I Tools/ArtPipeline/frame_keyart.py <src.png> <dst.png> [D=130]
"""
import sys

import numpy as np
from PIL import Image, ImageFilter


def main():
    src, dst = sys.argv[1], sys.argv[2]
    d = int(sys.argv[3]) if len(sys.argv) > 3 else 130
    im = Image.open(src).convert('RGB')
    w = im.width
    a = np.array(im)
    out = Image.fromarray(np.concatenate([a[:d][::-1], a[:-d]], 0))
    band = out.crop((0, 0, w, d + 40)).filter(ImageFilter.GaussianBlur(6))
    m = Image.linear_gradient('L').resize((w, d + 40)).point(lambda v: 255 if v < 150 else max(0, int(255 - (v - 150) * 2.4)))
    out.paste(band, (0, 0), m)
    out.save(dst)
    print('wrote', dst)


if __name__ == '__main__':
    main()
