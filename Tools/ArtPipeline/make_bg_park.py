"""Level background v4 (user 2026-12-04: 2x3 grill grid, "better bg same like Foodie Fever and Skewer Jam"): a sunny
US park with food trucks behind a honey-wood counter (Foodie Fever), and a calm plain plank play area for the tray grid
(Skewer Jam). Source ArtSource/V2/sheets/bg_park_grid_v1.png (Figma, 1024x1536). The front layer is the same image,
transparent above the counter top (row 400), so the customers stand behind the counter.
Out: Assets/GrillSort/Art/V2/Backgrounds/Park/background.png, layer_front.png
Run: python -I Tools/ArtPipeline/make_bg_park.py"""
import os
from PIL import Image
COUNTER_TOP, COUNTER_BOTTOM = 400, 532      # px of the 1024x1536 source (GrillSortSetup.ThemePark uses the same)
src = Image.open("ArtSource/V2/sheets/bg_park_grid_v1.png").convert("RGBA")
out = "Assets/GrillSort/Art/V2/Backgrounds/Park"
os.makedirs(out, exist_ok=True)
src.convert("RGB").save(os.path.join(out, "background.png"), optimize=True)
mask = Image.new("L", src.size, 0); mask.paste(255, (0, COUNTER_TOP, src.width, src.height))
front = src.copy(); front.putalpha(mask)
front.save(os.path.join(out, "layer_front.png"), optimize=True)
print("ok")
