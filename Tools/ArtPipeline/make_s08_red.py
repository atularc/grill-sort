"""btn_red_s08.png: the S08 orange pill (cut_ui_s08.py) with its hue turned to red, same shape, depth and shine.
Green, mostly opaque pixels rotate by HUE_SHIFT; the shine and the soft teal shadow under it keep their colour."""
import colorsys, os
import numpy as np
from PIL import Image

D = os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', 'GrillSort', 'Art', 'V2', 'UI_S08')
HUE_SHIFT = -0.1            # the orange pill (~43 deg) -> the plaque's coral red (~7 deg)
im = np.asarray(Image.open(os.path.join(D, 'btn_orange.png')).convert('RGBA')).astype(float) / 255.
rgb = im[..., :3]
mx = rgb.max(2); mn = rgb.min(2); sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
out = rgb.copy()
h, w = rgb.shape[:2]
for y in range(h):
    for x in range(w):
        if im[y, x, 3] < .6 or sat[y, x] < .08:
            continue
        H, S, V = colorsys.rgb_to_hsv(*rgb[y, x])
        if not (12 / 360 < H < 75 / 360):       # only the pill's oranges / yellows: its teal shadow on the window stays teal
            continue
        H = (H + HUE_SHIFT) % 1.
        V = V * .97
        out[y, x] = colorsys.hsv_to_rgb(H, S, V)
res = np.dstack([out, im[..., 3:]])
Image.fromarray((res * 255 + .5).astype(np.uint8)).save(os.path.join(D, 'btn_red_s08.png'))
print('wrote btn_red_s08.png', w, h)
