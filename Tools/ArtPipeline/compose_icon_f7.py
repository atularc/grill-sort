"""App icon v6 (user 2026-12-14 picked F7 from the Foodie-Fever-style round: our ponytail girl hugging a bunch of BBQ
skewers, winking, light lilac-blue). Source ArtSource/V2/icon_people/F7_ponytail_bundle.png (local ComfyUI,
gen_local_icon_people.py ff) -> Assets/GrillSort/Icon/app_icon_v6*.png. v5 (logo on a sky sunburst) stays on disk.
Adaptive icon: launchers show only the middle ~66% of the 108 dp layer, so the art sits at 74% on the bg layer over a
blurred, zoomed copy of itself (the visible circle / squircle then shows ~90% of the picture); the fg layer is empty.
  python -I Tools/ArtPipeline/compose_icon_f7.py            (v6 from F7)
  python -I Tools/ArtPipeline/compose_icon_f7.py g3         (v7 from G3, user pick 2026-12-15: bun-hair waitress, burger
                                                           on a plate + skewer, big bun in front, light sky)
  python -I Tools/ArtPipeline/compose_icon_f7.py j5         (v8 from J5, user pick 2026-12-15: two crossed glowing
                                                           skewers over a fiery grill, Skewer Jam style)
"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
PICKS = {'f7': ('F7_ponytail_bundle.png', 'v6'), 'g3': ('G3_bun_burger.png', 'v7'),
         'j5': ('J5_cross.png', 'v8')}
SRC_NAME, V = PICKS[sys.argv[1] if len(sys.argv) > 1 else 'f7']
SRC = ROOT / 'ArtSource/V2/icon_people' / SRC_NAME
D = ROOT / 'Assets/GrillSort/Icon'
S = 1024

art = Image.open(SRC).convert('RGB').resize((S, S), Image.LANCZOS)
art.save(D / f'app_icon_{V}.png')
art.save(D / f'app_icon_{V}_round.png')

# adaptive background: blurred zoom of the art as the outer ring, the art itself (soft-edged) in the middle
back = art.resize((round(S * 1.35),) * 2, Image.LANCZOS).filter(ImageFilter.GaussianBlur(26))
o = (back.width - S) // 2; back = back.crop((o, o, o + S, o + S))
n = round(S * .74); inner = art.resize((n, n), Image.LANCZOS)
m = Image.new('L', (n, n), 0); ImageDraw.Draw(m).rectangle((18, 18, n - 19, n - 19), fill=255)
m = m.filter(ImageFilter.GaussianBlur(14))
back.paste(inner, ((S - n) // 2,) * 2, m)
back.save(D / f'app_icon_{V}_adaptive_bg.png')
Image.new('RGBA', (S, S), (0, 0, 0, 0)).save(D / f'app_icon_{V}_adaptive_fg.png')
print(f'app_icon_{V} written')
