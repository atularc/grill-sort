"""App icon from the user's final wordmark (2026-12-08): Assets/GrillSort/Icon/logo_07_v2_final.png.

The logo is a transparent sticker, so it is placed on a warm sunny gradient (stores need an opaque square).
Writes NEW files next to it (old icons kept):
  app_icon_v4.png              1024 full icon (iOS, default, Android legacy + round)
  app_icon_v4_round.png        1024 logo at 80% (Android legacy round icon, cropped to a circle)
  app_icon_v4_adaptive_bg.png  1024 gradient only (Android 8+ background layer)
  app_icon_v4_adaptive_fg.png  1024 transparent, logo inside the adaptive safe zone
Run from the repo root: python -I Tools/ArtPipeline/compose_icon_logo07.py
"""
import numpy as np
from PIL import Image, ImageFilter

DIR = "Assets/GrillSort/Icon/"
S = 1024


def gradient():
    y, x = np.mgrid[0:S, 0:S].astype(np.float32)
    d = np.sqrt((x - S * .5) ** 2 + (y - S * .42) ** 2) / (S * .75)
    d = np.clip(d, 0, 1)[..., None]
    inner = np.array([255, 214, 92], np.float32)   # sunny yellow
    outer = np.array([236, 92, 34], np.float32)    # warm grill orange
    rgb = inner * (1 - d) + outer * d
    return Image.fromarray(rgb.astype(np.uint8), "RGB").convert("RGBA")


def logo(width):
    im = Image.open(DIR + "logo_07_v2_final.png").convert("RGBA")
    im = im.crop(im.getbbox())
    h = round(im.height * width / im.width)
    return im.resize((width, h), Image.LANCZOS)


def place(canvas, lg, cy=.5):
    # soft drop shadow so the sticker sits on the gradient
    sh = Image.new("RGBA", lg.size, (60, 20, 0, 0))
    sh.putalpha(lg.getchannel("A").point(lambda a: a * .45))
    sh = sh.filter(ImageFilter.GaussianBlur(S * .012))
    x = (S - lg.width) // 2
    y = round(S * cy - lg.height / 2)
    canvas.alpha_composite(sh, (x, y + round(S * .012)))
    canvas.alpha_composite(lg, (x, y))
    return canvas


bg = gradient()
bg.convert("RGB").save(DIR + "app_icon_v4_adaptive_bg.png")
place(bg.copy(), logo(round(S * .94))).convert("RGB").save(DIR + "app_icon_v4.png")
# Android legacy round icon: the launcher crops a circle, so the logo must fit inside it
place(bg.copy(), logo(round(S * .80))).convert("RGB").save(DIR + "app_icon_v4_round.png")
# adaptive: visible circle ~66/108 of the layer -> keep the logo within ~60% width
place(Image.new("RGBA", (S, S), (0, 0, 0, 0)), logo(round(S * .60))).save(DIR + "app_icon_v4_adaptive_fg.png")
print("ok")
