"""App icon v9 (user, 2026-12-28): three skewers (beef, shrimp, corn + tomato) on a flaming grill, full bleed.
Source: ArtSource/Icon/icon_sss_18_three_skewers_grill.png (512 px, as given). Writes NEW files in Assets/GrillSort/Icon/:
  app_icon_v9.png / _round.png     1024 full picture (iOS, default, Android legacy / round: the launcher crops the circle)
  app_icon_v9_adaptive_bg.png      1024: the picture fills the 72 of 108 dp a launcher shows; mirrored + blurred outside it
  app_icon_v9_adaptive_fg.png      empty layer (the picture is one piece, so nothing slides over it)
Run from the repo root: python -I Tools/ArtPipeline/compose_icon_v9.py
"""
import numpy as np
from PIL import Image, ImageFilter
D, S = "Assets/GrillSort/Icon/app_icon_v9", 1024
src = Image.open("ArtSource/Icon/icon_sss_18_three_skewers_grill.png").convert("RGB")
full = src.resize((S, S), Image.LANCZOS)
full.save(D + ".png"); full.save(D + "_round.png")
V = round(S * 72 / 108); V += V % 2; m = (S - V) // 2
pic = src.resize((V, V), Image.LANCZOS)
ext = Image.fromarray(np.pad(np.asarray(pic), ((m, m), (m, m), (0, 0)), mode="symmetric"))
bg = ext.filter(ImageFilter.GaussianBlur(10)); bg.paste(pic, (m, m))
bg.save(D + "_adaptive_bg.png")
Image.new("RGBA", (S, S), (0, 0, 0, 0)).save(D + "_adaptive_fg.png")
