"""Same reference-style popups (palette 1) drawn with candidate fonts -> Docs/Mockups/V2-Font-Options.png."""
import os, sys
sys.path.insert(0, os.path.dirname(__file__))
import make_popup_mockups_v2 as m
from PIL import Image, ImageDraw, ImageFont

C = os.path.join(m.ROOT, "ArtSource", "Fonts", "candidates")
FONTS = [
    ("Fredoka Bold (today)", m.FB, None),
    ("Lilita One", os.path.join(C, "LilitaOne-Regular.ttf"), None),
    ("Titan One", os.path.join(C, "TitanOne-Regular.ttf"), None),
    ("Baloo 2 ExtraBold", os.path.join(C, "Baloo2.ttf"), b"ExtraBold"),
    ("Luckiest Guy", os.path.join(C, "LuckiestGuy-Regular.ttf"), None),
]
p = m.PALETTES["Reference Blue"]
cw, ph = 400, 575
sheet = Image.new("RGB", (len(FONTS) * (cw + 20) + 20, 80 + 2 * ph + 10 + 70), (36, 30, 30)); d = ImageDraw.Draw(sheet)
d.text((20, 18), "Font options on the same popups (titles, buttons and labels all switch). Mockups only.",
       font=ImageFont.truetype(m.FB, 30), fill="white")
for i, (name, path, var) in enumerate(FONTS):
    m.FB, m.FONTVAR = path, var
    a, b = m.settings(p, "park"), m.stuck(p, "park")
    tag = name.split(" (")[0].lower().replace(" ", "_")
    a.save(os.path.join(m.SHOTS, f"font_{tag}_settings.png")); b.save(os.path.join(m.SHOTS, f"font_{tag}_stuck.png"))
    x = 20 + i * (cw + 20)
    for j, im in enumerate((a, b)):
        c = im.crop((60, 560, 1020, 560 + round(960 * ph / cw))).resize((cw, ph), Image.LANCZOS)
        sheet.paste(c, (x, 80 + j * (ph + 10)))
    f = ImageFont.truetype(path, 36)
    if var: f.set_variation_by_name(var)
    d.text((x, 80 + 2 * ph + 26), f"{i + 1}  {name}", font=f, fill=(255, 214, 90))
sheet.save(os.path.join(m.ROOT, "Docs", "Mockups", "V2-Font-Options.png"), optimize=True)
print(sheet.size)
