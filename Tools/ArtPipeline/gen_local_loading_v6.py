"""Loading key art round 6 (2026-12-14), local ComfyUI. User: "I need better loading screens which make sense and look good
in terms of colours". Rules for every option:
  - it SAYS our game: a BBQ skewer stall / grill full of colourful skewers (what the player does)
  - COOL sky / sea behind the logo area (our logo is warm yellow + chocolate + cream: it needs blue around it, the same
    contrast as the sky-blue app icon the user picked), ONE warm focal point in the middle (grill + chef)
  - clear zones: top ~30% calm for the logo, hero + grill in the middle, a simple floor / counter at the bottom for the bar
  - bright, clean, few props, no clutter, no text
  python -I Tools/ArtPipeline/gen_local_loading_v6.py [only=N1,N4]  -> ArtSource/V2/loading_v6/<name>.png
  python -I Tools/ArtPipeline/gen_local_loading_v6.py mock          -> Screenshots/s03/loading_v6_options.png
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, str(Path(__file__).resolve().parent))
import gen_local_mockups as g1
ms = g1.ms

ROOT = g1.ROOT
OUT = ROOT / 'ArtSource/V2/loading_v6'
OUT.mkdir(parents=True, exist_ok=True)
WHO = '04_bun_lady'

LOOK = ('Portrait 9:16 mobile game loading screen key art for a casual BBQ skewer cooking game. Polished, bright, clean, '
        'soft 3D-rendered cartoon look, smooth shading, saturated but balanced colours, soft sunlight, very little clutter. '
        'COLOUR PLAN: the TOP 30 PERCENT is calm clear blue sky (a few soft white clouds at most), nothing important there. '
        'The warm colours (grill glow, food, wood) are only in the middle and lower part. No text, no letters, no signs '
        'with writing. ')
FOOD = ('colourful juicy grilled skewers: golden chicken cubes, red and green pepper, sausage slices, red onion, corn, '
        'cherry tomatoes, with clear soft grill marks, a little smoke rising')
HERO = ('Image 1 is OUR character: keep her face, hair bun, hair colour, skin tone and her cartoon style exactly. She is '
        'medium size (about 45 percent of the picture width), her head at about 40 percent of the height, smiling, '
        'wearing a white chef hat and a bright red apron. ')

SCENES = [
    ('N1_sky_stall', True, HERO + 'She stands behind the counter of a cute wooden BBQ street stall seen straight from the '
     'front, with a red-and-white striped awning at the top of the stall (below the sky area) and little bunting flags. '
     'In front of her on the counter a long glowing charcoal grill full of ' + FOOD + '. She is turning a skewer and '
     'waving. Simple light street behind, mostly sky. The wooden counter front fills the bottom 22 percent.'),
    ('N2_beach_shack', True, HERO + 'A bright beach BBQ shack at noon: turquoise sea and blue sky behind, two palm leaves '
     'framing the top corners, light sand. In front of her a glowing charcoal grill on a wooden stand full of ' + FOOD +
     '. She holds up one big skewer proudly. A wooden counter fills the bottom 22 percent.'),
    ('N3_park_grill', True, HERO + 'A sunny green park, soft green trees far behind on both sides, blue sky. In front of '
     'her a big red kettle-style BBQ grill with the lid open, full of ' + FOOD + '. She flips a skewer with tongs and '
     'smiles. A picnic table with a red-and-white checkered cloth fills the bottom 22 percent.'),
    ('N4_grill_hero', False, 'No people. A clean sky-blue background with soft white clouds and soft light rays from '
     'the middle. In the middle a big shiny red BBQ grill with glowing coals, seen from a slight top view, completely full '
     'of ' + FOOD + ', sizzling with smoke and a few sparkles. A few loose skewers lie in front on a wooden board that '
     'fills the bottom 22 percent.'),
    ('N5_food_truck', True, HERO + 'A cute mint-green food truck on a sunny street, she leans out of its big serving '
     'window holding a plate of ' + FOOD + '. A small glowing grill is on the window ledge. Blue sky above the truck, a '
     'few light green trees. The pavement and the truck bottom fill the bottom 22 percent.'),
    ('N6_counter_customers', True, HERO + 'She stands behind a long wooden BBQ counter with a glowing grill full of ' + FOOD
     + '. Two happy cartoon customers (a boy and a girl, seen from behind, only their heads and shoulders) wait at the '
     'front corners of the counter. Behind her an open window to a bright blue sky and soft green trees. The wooden '
     'counter fills the bottom 22 percent.'),
]


def gen(only):
    ms.NEG = ''
    ref = ms.upload(g1.white_ref(g1.PEOPLE / f'{WHO}_idle.png', g1.WORK / f'{WHO}.png'))
    for i, (name, hero, scene) in enumerate(SCENES):
        out = OUT / f'{name}.png'
        if (only and name.split('_')[0] not in only) or out.exists():
            continue
        if hero:
            g1.run(ms.edit_graph(LOOK + scene, [ref], 7100 + i * 37, 864, 1536, 4, False), out)
        else:
            g1.run(ms.t2i_graph(LOOK + scene, 7100 + i * 37, 864, 1536, 4), out)


def mock():
    """In-game look: our logo at its game size (740 x 0.75 of 1080 wide, 17.5% from the top) + the loading bar."""
    logo = Image.open(ROOT / 'Assets/GrillSort/Art/Loading/logo_sss_v3.png').convert('RGBA')
    font = ImageFont.truetype(str(ROOT / 'Assets/GrillSort/Fonts/MPLUSRounded1c-Black.ttf'), 30)
    names = [n for n, *_ in SCENES if (OUT / f'{n}.png').exists()]
    tw = 400; th = round(tw * 1920 / 1080)
    cols = 3; rows = (len(names) + cols - 1) // cols
    sh = Image.new('RGB', (cols * (tw + 14) + 14, rows * (th + 56) + 14), (28, 28, 34))
    d = ImageDraw.Draw(sh)
    for k, n in enumerate(names):
        src = Image.open(OUT / f'{n}.png').convert('RGBA')
        s = max(tw / src.width, th / src.height)
        im = src.resize((round(src.width * s), round(src.height * s)), Image.LANCZOS)
        im = im.crop(((im.width - tw) // 2, (im.height - th) // 2, (im.width - tw) // 2 + tw, (im.height - th) // 2 + th))
        lw = round(tw * 740 * .75 / 1080); lg = logo.resize((lw, round(logo.height * lw / logo.width)), Image.LANCZOS)
        im.alpha_composite(lg, ((tw - lw) // 2, round(th * .175 - lg.height / 2)))
        bd = ImageDraw.Draw(im); bw = tw * .62; bx = (tw - bw) / 2; by = th * .9
        bd.rounded_rectangle((bx, by, bx + bw, by + 18), 9, fill=(60, 30, 10, 230))
        bd.rounded_rectangle((bx + 3, by + 3, bx + bw * .6, by + 15), 6, fill=(255, 190, 40, 255))
        x = 14 + (k % cols) * (tw + 14); y = 14 + (k // cols) * (th + 56)
        d.text((x + tw / 2, y + 22), n.replace('_', ' '), font=font, fill=(255, 255, 255), anchor='mm')
        sh.paste(im.convert('RGB'), (x, y + 44))
    p = ROOT / 'Screenshots/s03/loading_v6_options.png'; sh.save(p); print('wrote', p)


if __name__ == '__main__':
    args = sys.argv[1:]
    if 'mock' in args:
        mock()
    else:
        only = next((a.split('=')[1].split(',') for a in args if a.startswith('only=')), None)
        gen(only); mock()
