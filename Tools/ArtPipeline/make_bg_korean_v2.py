# Korean stall background v2 (user 2026-12-04: "the main bg please make it better ... look for app references").
# Refs: Skewer Jam (clean cream floor), cooking games with a bright open scene behind the customers.
#   above the counter: the calm loading key art's sunny street (sky, bunting, blurred stalls), with our orange awning +
#                      paper lanterns kept on top (cut from bg_korean_stall: the wooden wall between them removed)
#   counter: unchanged (rows 452..~560 of bg_korean_stall)
#   floor:   warm cream tiles with crisp grout, slightly darker toward the bottom, soft shadow under the counter
# Output (new files): Assets/GrillSort/Art/V2/Backgrounds/Korean/background_v2.png + layer_front_v2.png (1024x1536).
# Usage: python -I Tools/ArtPipeline/make_bg_korean_v2.py
import os
from PIL import Image, ImageDraw, ImageFilter, ImageEnhance
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SH = os.path.join(ROOT, "ArtSource", "V2", "sheets")
OUT = os.path.join(ROOT, "Assets", "GrillSort", "Art", "V2", "Backgrounds", "Korean")
TOP, FLOOR = 452, 556        # counter top, first floor row (counter front ends) in source px

def floor(w, h):
    tile, g = 128, 3
    im = Image.new("RGBA", (w, h)); d = ImageDraw.Draw(im)
    for y in range(h):                               # cream, a touch warmer/darker toward the bottom
        t = y / h; c = tuple(round(a + (b - a) * t) for a, b in zip((248, 238, 218), (238, 222, 196)))
        d.line([(0, y), (w, y)], fill=c + (255,))
    ov = Image.new("RGBA", (w, h), (0, 0, 0, 0)); od = ImageDraw.Draw(ov)
    for j in range(h // tile + 2):
        for i in range(w // tile + 2):
            if (i + j) % 2: od.rectangle([i * tile - 16, j * tile, i * tile + tile - 16, j * tile + tile], fill=(214, 186, 150, 26))
    for i in range(w // tile + 2):
        x = i * tile - 16; od.rectangle([x - g // 2, 0, x + g // 2, h], fill=(214, 188, 152, 150))
    for j in range(h // tile + 2):
        y = j * tile; od.rectangle([0, y - g // 2, w, y + g // 2], fill=(214, 188, 152, 150))
        od.rectangle([0, y + g // 2, w, y + g // 2 + 2], fill=(255, 255, 255, 70))      # light edge under each grout line
    im.alpha_composite(ov)
    sh = Image.new("RGBA", (w, h), (0, 0, 0, 0)); sd = ImageDraw.Draw(sh)
    for y in range(70): sd.line([(0, y), (w, y)], fill=(110, 60, 30, round(95 * (1 - y / 70) ** 2)))
    im.alpha_composite(sh)
    return im

def main_v3():
    """v3 (user 2026-12-04: the blurred street "is not good at all"): a crisp flat tent back wall (Figma
    bg_tent_wall_v1.png: orange tarp, lanterns, wooden poles, sunset-city windows behind the faces) + the v2 counter/floor."""
    stall = Image.open(os.path.join(SH, "bg_korean_stall.png")).convert("RGBA")
    W, H = stall.size
    wall = Image.open(os.path.join(SH, "bg_tent_wall_v1.png")).convert("RGBA")
    wall = wall.resize((W, round(wall.height * W / wall.width)), Image.LANCZOS)
    wall = ImageEnhance.Color(wall).enhance(.92)
    bg = Image.new("RGBA", (W, H)); bg.paste(wall.crop((0, 24, W, 24 + TOP)), (0, 0))
    # soft dark band behind the HUD so the top numbers stay readable over the bright tarp (user 2026-12-04)
    sh = Image.new("RGBA", (W, 120), (0, 0, 0, 0)); sd = ImageDraw.Draw(sh)
    for y in range(120): sd.line([(0, y), (W, y)], fill=(40, 14, 4, round(120 * (1 - y / 120) ** 1.6)))
    bg.alpha_composite(sh)
    front = Image.open(os.path.join(OUT, "layer_front_v2.png")).convert("RGBA")
    bg.alpha_composite(front)
    bg.convert("RGB").save(os.path.join(OUT, "background_v3.png"), optimize=True)
    bg.resize((512, 768)).save(os.path.join(ROOT, "Build", "Shots", "bg_v3_preview.png"))
    print("v3 ok")

def main():
    stall = Image.open(os.path.join(SH, "bg_korean_stall.png")).convert("RGBA")
    W, H = stall.size
    key = Image.open(os.path.join(SH, "loading_keyart_korean_calm.png")).convert("RGBA").resize((W, H), Image.LANCZOS)
    street = key.crop((0, 390, W, 390 + TOP)).filter(ImageFilter.GaussianBlur(2))
    # theme grade: golden hour, so the street's blues/pinks sit in the stall's orange / honey / cream palette
    street = ImageEnhance.Color(street).enhance(.72)
    street = Image.blend(street, Image.new("RGBA", street.size, (255, 178, 96, 255)), .2)
    street = ImageEnhance.Brightness(street).enhance(1.04)
    bg = Image.new("RGBA", (W, H)); bg.paste(street, (0, 0))
    # awning + lanterns: rows 0..150 of the stall with the brown wall made transparent
    band = stall.crop((0, 0, W, 150)); px = band.load(); m = Image.new("L", band.size, 255); mp = m.load()
    for y in range(band.height):
        for x in range(W):
            r, g, b, _ = px[x, y]
            if y > 18 and 100 < r < 185 and 35 < g < 95 and 15 < b < 70 and r - g > 60: mp[x, y] = 0
    m = m.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(1))
    band.putalpha(m); bg.alpha_composite(band, (0, 0))
    # counter + new floor (front layer: transparent above the counter top)
    front = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    front.alpha_composite(stall.crop((0, TOP, W, FLOOR)), (0, TOP))
    front.alpha_composite(floor(W, H - FLOOR), (0, FLOOR))
    bg.alpha_composite(front)
    bg.convert("RGB").save(os.path.join(OUT, "background_v2.png"), optimize=True)
    front.save(os.path.join(OUT, "layer_front_v2.png"), optimize=True)
    bg.resize((512, 768)).save(os.path.join(ROOT, "Build", "Shots", "bg_v2_preview.png"))
    print("ok")

import sys
main_v3() if "v3" in sys.argv else main()
