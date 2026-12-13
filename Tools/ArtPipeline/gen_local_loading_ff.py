"""Loading key art round 4 (2026-12-13), local ComfyUI (Qwen-Image-Edit-2511), user: the calm set (C01-C06) is
"like nothing", get closer to Foodie Fever's loading screen (ff4.jpg, repo root).
What makes theirs work (matched in words, nothing of theirs is copied): a sharp soft-3D hero, fairly big, holding one
big dish at chest height; the scene behind is real and detailed but camera-blurred, hazy, a little desaturated and cool,
so it never competes; a ROUND wooden table seen from above with 3-4 props; logo space at the top.
Image 1 = our customer (people5, who=04_bun_lady by default, the user's pick), image 2 = the rendering crop (style_refs/style_hero.png).
  python -I Tools/ArtPipeline/gen_local_loading_ff.py [who=04_bun_lady] [only=F01,F02] [steps=4]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import gen_local_mockups as g1
ms = g1.ms

ROOT = g1.ROOT
REFS = ROOT / 'ArtSource/V2/style_refs'
OUT0 = ROOT / 'ArtSource/V2/loading_ff'

BASE = (
    'Image 1 is OUR character: keep her face, hairstyle (hair bun), hair colour, skin tone and body exactly. Image 2 is only a STYLE '
    'reference for the rendering: redraw her as a polished soft 3D-rendered cartoon like an animated movie, smooth soft '
    'shading, big shiny eyes, glossy hair, NO line art, NO black outlines. Copy nothing else from image 2. '
    'Portrait 9:16 mobile game loading screen key art, premium casual cooking game. '
    'COMPOSITION: she stands in the centre, slightly turned, big friendly open smile, the top of her head at about 30 percent '
    'of the picture height; she holds a big plate at chest height with both hands, piled with colourful grilled BBQ skewers '
    '(golden chicken cubes, green pepper, sausage, red onion, corn), a little steam. Her body is cut by the table at about '
    '72 percent of the height. The top quarter is calm sky with nothing important (space for a logo). '
    'BACKGROUND: a real detailed place, but strongly camera-blurred with a shallow depth of field, slightly hazy, softly '
    'desaturated and a little darker and cooler than the character, so it stays calm and never competes with her; only a '
    'few soft warm lights. She is the sharpest, brightest thing in the picture, with a soft warm rim light. '
    'FOREGROUND: the near edge of a ROUND warm wooden table seen slightly from above fills the bottom 22 percent, with 3 '
    'small sharp props spread to the left and right corners, leaving the middle free: ')

SCENES = [
    ('F01_winter_market', 'a mug of hot cocoa with marshmallows on the left, a red plaid napkin with a pine sprig in the middle-left, '
     'a small sauce bottle on the right. She wears a cosy red knitted hat with a white pompom and a red scarf over her outfit. '
     'Scene: a snowy evening town square, snowy trees on the left and right edges, a decorated Christmas tree and a lamp post '
     'far behind, a small cosy BBQ stall with a striped awning in the distance, gentle snowflakes, deep blue evening sky.'),
    ('F02_winter_park', 'a small basket of bread rolls on the left, a folded green-and-red plaid cloth, a pepper grinder on the '
     'right. She wears a red knitted scarf and earmuffs. Scene: a quiet snowy park in the evening, frosted trees framing both '
     'sides, a path with old street lamps, a small wooden kiosk far away, soft falling snow, dusky blue-violet sky.'),
    ('F03_winter_village', 'a cup of tea on the left, a rolling pin on a checkered cloth, a small bowl of dipping sauce on the right. '
     'She wears a red knitted scarf. Scene: a snowy village lane at dusk, snowy rooftops and pine trees softly blurred on the '
     'sides, a few warm windows, a lantern, gentle snow, deep blue sky.'),
    ('F04_summer_park', 'a glass of lemonade on the left, a red checkered napkin, a ketchup bottle on the right. She wears a '
     'white apron. Scene: a summer park BBQ at golden late afternoon, leafy trees framing both sides, a picnic area and a '
     'small grill cart in the distance, soft warm haze, soft blue sky with a few clouds.'),
    ('F05_autumn_street', 'a small pumpkin on the left, a plaid napkin, a jar of honey sauce on the right. She wears a mustard '
     'scarf. Scene: an autumn street food market at dusk, orange trees framing both sides, small food stalls with awnings far '
     'behind, a few warm lanterns, falling leaves, soft purple-blue sky.'),
    ('F06_beach_evening', 'a coconut drink on the left, a striped napkin, a small grilled corn on a plate on the right. She wears '
     'a white apron and a flower in her hair. Scene: a beach BBQ at sunset, palm trees framing both sides, a small wooden '
     'beach shack and the calm sea far behind, soft pink-orange haze, gentle sky.'),
]


def main():
    args = sys.argv[1:]
    only = next((a[5:].split(',') for a in args if a.startswith('only=')), None)
    steps = int(next((a[6:] for a in args if a.startswith('steps=')), 4))
    who = next((a[4:] for a in args if a.startswith('who=')), '04_bun_lady')
    out_dir = OUT0 / who
    out_dir.mkdir(parents=True, exist_ok=True)
    ms.NEG = ''
    style = ms.upload(REFS / 'style_hero.png')
    ref = ms.upload(g1.white_ref(g1.PEOPLE / f'{who}_idle.png', g1.WORK / f'{who}.png'))
    for i, (name, scene) in enumerate(SCENES):
        out = out_dir / f'{name}.png'
        if (only and name.split('_')[0] not in only) or out.exists():
            continue
        g1.run(ms.edit_graph(BASE + scene, [ref, style], 8200 + i * 17, 864, 1536, steps, False), out)
        print('done', name, flush=True)


if __name__ == '__main__':
    main()
