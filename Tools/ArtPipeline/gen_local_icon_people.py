"""App icon round (2026-12-14), local ComfyUI. User: "look at the Foodie Fever icon ... not the exact copy but something
like that, 10 very good variants". The idea we take (not their art): one big friendly character filling the square,
holding the hero food, bright food popping round them, warm saturated colours, no text. Ours: OUR people (people5,
image 1 = the character, face kept) with OUR food: colourful BBQ skewers on a grill.
  python -I Tools/ArtPipeline/gen_local_icon_people.py [only=I1,I4]  -> ArtSource/V2/icon_people/<name>.png + sheet
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, str(Path(__file__).resolve().parent))
import gen_local_mockups as g1
ms = g1.ms

ROOT = g1.ROOT
OUT = ROOT / 'ArtSource/V2/icon_people'
OUT.mkdir(parents=True, exist_ok=True)

BASE = ('Square mobile game APP ICON, premium polished soft 3D cartoon render like top casual cooking games. Image 1 is OUR '
        'character: keep the face, hair, hair colour and skin tone exactly. The character is big, close-up from the chest '
        'up, filling most of the square, smiling warmly at the viewer. Bold, very readable at small size, rich saturated '
        'warm colours, clean shapes, strong soft rim light, a little depth. NO text, NO letters, NO logo, NO frame, no '
        'border, no rounded corners: the art fills the whole square edge to edge. ')
ICONS = [
    ('I1_bun_platter', '04_bun_lady', 'She wears a red apron and holds a big plate piled with colourful glazed BBQ '
     'skewers toward us; a few skewers and corn pieces pop out around her; warm sunny orange background with soft rays.'),
    ('I2_bun_fan', '04_bun_lady', 'She wears a white chef hat and holds a fan of five juicy BBQ skewers in one hand like a '
     'bouquet, winking; little flames and sparkles; sky-blue background with a soft sunburst.'),
    ('I3_ponytail_bite', '02_ponytail_girl', 'She happily takes a bite of a glazed BBQ skewer, eyes closed with joy, steam '
     'rising; more skewers on a glowing grill in front of her; warm red-orange background.'),
    ('I4_blond_grill', '08_blond_guy', 'He wears a chef hat and red apron, flipping skewers over a flaming round red '
     'grill right in front of him, big grin; flames, sparks and steam; deep warm orange background.'),
    ('I5_granny_tray', '01_granny', 'She proudly holds up a tray of colourful BBQ skewers (sausage, corn, pepper, '
     'shrimp), cheerful; hearts and sparkles; soft yellow background with rays.'),
    ('I6_curly_thumbs', '03_curly_lady', 'She gives a thumbs up with one hand and holds a big sizzling skewer in the other; '
     'a red grill with flames along the bottom of the icon; turquoise background.'),
    ('I7_hoodie_two', '05_hoodie_boy', 'He holds two big colourful BBQ skewers crossed like swords, excited open-mouth '
     'smile; flames behind; bright purple-to-orange background.'),
    ('I8_bun_sort', '04_bun_lady', 'She stands behind three neat skewers each holding only one kind of food (all sausages, '
     'all corn, all peppers), presenting them with open hands; sparkles; warm orange background.'),
    ('I9_duo', '04_bun_lady', 'She and a smiling customer side by side, she hands him a glazed BBQ skewer; steam, sparkles; '
     'sunny sky-blue background with a red-and-white striped awning edge at the top.'),
    ('I10_bun_flame', '04_bun_lady', 'She holds a long glazed BBQ skewer up high like a trophy, bright flames and golden '
     'sparks bursting behind her, confident smile; deep red background with a warm glow.'),
]


def gen(only):
    ms.NEG = ''
    for i, (name, who, scene) in enumerate(ICONS):
        out = OUT / f'{name}.png'
        if (only and name.split('_')[0] not in only) or out.exists():
            continue
        hero = ms.upload(g1.white_ref(g1.PEOPLE / f'{who}_idle.png', g1.WORK / f'{who}.png'))
        g1.run(ms.edit_graph(BASE + scene, [hero], 15500 + i * 53, 1024, 1024, 4, False), out)
        print('done', name, flush=True)


def squircle(im, size):
    im = im.convert('RGB').resize((size, size), Image.LANCZOS)
    m = Image.new('L', (size * 4, size * 4), 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, size * 4 - 1, size * 4 - 1), radius=size * 4 * .23, fill=255)
    out = Image.new('RGBA', (size, size)); out.paste(im, (0, 0), m.resize((size, size), Image.LANCZOS))
    return out


def sheet():
    font = ImageFont.truetype(str(ROOT / 'Assets/GrillSort/Fonts/MPLUSRounded1c-Black.ttf'), 26)
    names = [n for n, _, _ in ICONS if (OUT / f'{n}.png').exists()]
    big, small, pad, cols = 300, 96, 26, 5
    rows = (len(names) + cols - 1) // cols
    cw, ch = big + pad, big + small + 80
    sh = Image.new('RGB', (cols * cw + pad, rows * ch + pad), (40, 44, 60)); d = ImageDraw.Draw(sh)
    for k, n in enumerate(names):
        x, y = pad + (k % cols) * cw, pad + (k // cols) * ch
        im = Image.open(OUT / f'{n}.png')
        sh.paste(squircle(im, big), (x, y), squircle(im, big))
        s = squircle(im, small); sh.paste(s, (x, y + big + 12), s)      # phone home-screen size
        d.text((x + small + 16, y + big + 12 + small / 2), n.split('_')[0], font=font, fill='white', anchor='lm')
    p = ROOT / 'Screenshots/s03/icon_people_options.png'; sh.save(p); print('sheet', p)


if __name__ == '__main__' and not {'mix', 'ff', 'gg', 'sj', 'sk'} & set(sys.argv[1:]):
    args = sys.argv[1:]
    only = next((a.split('=')[1].split(',') for a in args if a.startswith('only=')), None)
    if 'sheet' not in args:
        gen(only)
    sheet()


# round 2 (user: "I9's background in I4 with our character"): image 1 = the character, image 2 = I4 (pose / grill /
# flames to keep), image 3 = I9 (the background to use: sunny sky-blue, red-and-white striped awning edge on top).
MIX = ('Make a NEW square mobile game app icon. Image 1 is OUR character: keep the face, hair bun, hair colour and skin '
       'tone exactly; she wears a white chef hat and a red apron. Use the POSE and SCENE of image 2: the character big '
       'from the chest up, flipping glazed BBQ skewers with tongs over a round red grill with bright flames, sparks and '
       'steam right in front, big happy grin. Use the BACKGROUND of image 3: bright sunny sky-blue with soft clouds and '
       'sparkles, and a red-and-white striped scalloped awning edge across the top. Premium soft 3D cartoon render, rich '
       'saturated colours, very readable at small size. NO text, NO letters, no frame, no border, art fills the square. ')
MIXES = [('M1_bun_grill_sky', '04_bun_lady', 0), ('M2_bun_grill_sky', '04_bun_lady', 1),
         ('M3_bun_grill_sky', '04_bun_lady', 2), ('M4_blond_grill_sky', '08_blond_guy', 3)]


def gen_mix():
    ms.NEG = ''
    i4 = ms.upload(OUT / 'I4_blond_grill.png'); i9 = ms.upload(OUT / 'I9_duo.png')
    for name, who, k in MIXES:
        out = OUT / f'{name}.png'
        if out.exists():
            continue
        hero = ms.upload(g1.white_ref(g1.PEOPLE / f'{who}_idle.png', g1.WORK / f'{who}.png'))
        prompt = MIX if 'bun' in who else MIX.replace('hair bun, ', '').replace('she wears', 'he wears')
        # with I4 as a reference the model copied its blond chef (round 2a); for her, only her + the I9 background
        refs = [hero, i4, i9] if 'bun' not in who else [hero, i9]
        if 'bun' in who:
            prompt = (prompt.replace('Use the POSE and SCENE of image 2:', 'Pose and scene:')
                      .replace('BACKGROUND of image 3', 'BACKGROUND of image 2 (only its sky and awning, not its people)'))
        g1.run(ms.edit_graph(prompt, refs, 16600 + k * 61, 1024, 1024, 4, False), out)
        print('done', name, flush=True)


if __name__ == '__main__' and 'mix' in sys.argv[1:]:
    gen_mix()
    names = [n for n, _, _ in MIXES if (OUT / f'{n}.png').exists()] + ['I4_blond_grill', 'I9_duo']
    font = ImageFont.truetype(str(ROOT / 'Assets/GrillSort/Fonts/MPLUSRounded1c-Black.ttf'), 26)
    big, small, pad = 300, 96, 26
    sh = Image.new('RGB', (len(names) * (big + pad) + pad, big + small + 80), (40, 44, 60)); d = ImageDraw.Draw(sh)
    for k, n in enumerate(names):
        x = pad + k * (big + pad); im = Image.open(OUT / f'{n}.png')
        a = squircle(im, big); sh.paste(a, (x, pad), a); b = squircle(im, small); sh.paste(b, (x, pad + big + 12), b)
        d.text((x + small + 16, pad + big + 12 + small / 2), n.split('_')[0], font=font, fill='white', anchor='lm')
    p = ROOT / 'Screenshots/s03/icon_mix_options.png'; sh.save(p); print('sheet', p)


# round 3 (user: "more close to Foodie Fever"): what makes that icon work, done with our own people and food: the FOOD is
# huge in the foreground (bigger than the face), the character right behind it leaning in with a big smile, a light airy
# background with sparkles and ingredients flying round, bold clean outline, everything big and readable.
FF = ('Square mobile game APP ICON, premium polished cartoon render with bold clean outlines, like top casual cooking '
      'games. Image 1 is OUR character: keep the face, hair, hair colour and skin tone exactly. Composition: the FOOD is '
      'huge in the foreground, even bigger than the face, pushed toward the viewer; the character is right behind it '
      'from the waist up, leaning in, with a big warm open smile looking at us. Light bright airy background with soft '
      'sparkles and little food pieces (corn kernels, pepper slices, sesame, cherry tomatoes) flying around. Very '
      'readable at small size, rich saturated food colours. NO text, NO letters, no frame, no border, art fills the '
      'whole square. ')
FFS = [
    ('F1_blond_bundle', '08_blond_guy', 'He wears a white chef hat and red apron and pushes a giant bundle of glazed '
     'colourful BBQ skewers toward us with both hands; soft sky-blue background.'),
    ('F2_blond_plate', '08_blond_guy', 'He wears a red apron and holds out a big white plate piled high with juicy glazed '
     'BBQ skewers, steam rising, with his other hand giving an OK sign; pale mint background.'),
    ('F3_bun_bundle', '04_bun_lady', 'She wears a red apron and holds a giant fan of glazed BBQ skewers (sausage, corn, '
     'pepper, shrimp) right in front of us; soft light-blue background with a red-and-white awning edge at the top.'),
    ('F4_bun_two', '04_bun_lady', 'She holds one huge sizzling skewer in one hand and a plate of skewers in the other, '
     'both pushed toward us; warm cream-white background with yellow sparkles.'),
    ('F5_blond_bite', '08_blond_guy', 'He holds a giant glazed sausage-and-pepper skewer right at the front, about to take '
     'a bite, eyes sparkling; light sky-blue background.'),
    ('F6_bun_tray', '04_bun_lady', 'She carries a big round wooden tray loaded with colourful BBQ skewers and a sauce '
     'bowl, tilted toward us; light peach background.'),
    ('F7_ponytail_bundle', '02_ponytail_girl', 'She hugs a giant bunch of glazed BBQ skewers close to the viewer, winking; '
     'light lilac-blue background.'),
    ('F8_blond_grillfront', '08_blond_guy', 'A big red grill full of sizzling colourful skewers fills the bottom half right '
     'in front of us, small happy flames; he leans over it with tongs and a huge grin, chef hat; bright sky-blue '
     'background.'),
]


def gen_ff():
    ms.NEG = ''
    for i, (name, who, scene) in enumerate(FFS):
        out = OUT / f'{name}.png'
        if out.exists():
            continue
        hero = ms.upload(g1.white_ref(g1.PEOPLE / f'{who}_idle.png', g1.WORK / f'{who}.png'))
        g1.run(ms.edit_graph(FF + scene, [hero], 17700 + i * 67, 1024, 1024, 4, False), out)
        print('done', name, flush=True)


if __name__ == '__main__' and 'ff' in sys.argv[1:]:
    gen_ff()
    names = [n for n, _, _ in FFS if (OUT / f'{n}.png').exists()]
    font = ImageFont.truetype(str(ROOT / 'Assets/GrillSort/Fonts/MPLUSRounded1c-Black.ttf'), 26)
    big, small, pad, cols = 300, 96, 26, 4
    rows = (len(names) + cols - 1) // cols; cw, ch = big + pad, big + small + 80
    sh = Image.new('RGB', (cols * cw + pad, rows * ch + pad), (40, 44, 60)); d = ImageDraw.Draw(sh)
    for k, n in enumerate(names):
        x, y = pad + (k % cols) * cw, pad + (k // cols) * ch; im = Image.open(OUT / f'{n}.png')
        a = squircle(im, big); sh.paste(a, (x, y), a); b = squircle(im, small); sh.paste(b, (x, y + big + 12), b)
        d.text((x + small + 16, y + big + 12 + small / 2), n.split('_')[0], font=font, fill='white', anchor='lm')
    p = ROOT / 'Screenshots/s03/icon_ff_options.png'; sh.save(p); print('sheet', p)


# round 4 (user: "real close to Foodie Fever ... no need to show exactly our food, Foodie Fever doesn't either"): their
# FEEL with our own people: glossy bold-outlined cartoon girl at a 3/4 angle, excited, holding classic crowd-pleasing
# food (towering burger, fries, a big skewer) huge and right at the front, pale sky + white glow, salad bits flying.
GG = ('Square mobile game APP ICON in a glossy, polished cartoon style with thick clean dark outlines and bright cel '
      'shading, like the most successful restaurant / cooking games. Image 1 is OUR character: keep the face, hair, hair '
      'colour and skin tone exactly; she wears a pink-and-red waitress dress with a white collar. She is at a three-quarter '
      'angle from the waist up, very happy and excited, mouth open in a big smile, sparkling eyes. The food she holds is '
      'big, juicy and glossy, held up beside her face; nothing else in the foreground, her waist and the bottom of the '
      'icon are just the light background. Background: pale sky blue with a '
      'soft white glow behind her and little sparkles; lettuce leaves, tomato slices, cheese and sesame seeds flying '
      'around. Very readable at small size. NO text, NO letters, no frame, no border, art fills the whole square. ')
GGS = [
    ('G1_ponytail_burger', '02_ponytail_girl', 'In one hand a towering double cheeseburger, in the other a red box of '
     'golden fries, both pushed toward us.'),
    ('G2_ponytail_skewer', '02_ponytail_girl', 'In one hand a giant glossy BBQ skewer (sausage, pepper, corn), in the '
     'other a red box of golden fries, both pushed toward us.'),
    ('G3_bun_burger', '04_bun_lady', 'She holds a towering cheeseburger on a plate in one hand and a big glossy BBQ '
     'skewer in the other, both pushed toward us.'),
    ('G4_ponytail_tray', '02_ponytail_girl', 'She carries a round tray with a big burger, fries and two glossy BBQ '
     'skewers, tilted toward us.'),
    ('G5_bun_fries', '04_bun_lady', 'In one hand a towering burger, in the other a box of fries, winking.'),
    ('G6_ponytail_hotdog', '02_ponytail_girl', 'She holds a giant hot dog and a big glossy BBQ skewer crossed in front of '
     'her.'),
    ('G7_curly_burger', '03_curly_lady', 'In one hand a towering cheeseburger, in the other a big glossy BBQ skewer.'),
    ('G8_ponytail_plate', '02_ponytail_girl', 'She holds a big white plate stacked with glossy BBQ skewers and fries, '
     'leaning toward us, winking.'),
    # G1-G4 were made before the fix above (a giant bun / sausage blob across the bottom): clean takes of G2 and G1
    ('G9_ponytail_skewer', '02_ponytail_girl', 'In one hand a giant glossy BBQ skewer (sausage, pepper, corn), in the '
     'other a red box of golden fries.'),
    ('G10_ponytail_burger', '02_ponytail_girl', 'In one hand a towering double cheeseburger, in the other a red box of '
     'golden fries.'),
]


def gen_gg():
    ms.NEG = ''
    for i, (name, who, scene) in enumerate(GGS):
        out = OUT / f'{name}.png'
        if out.exists():
            continue
        hero = ms.upload(g1.white_ref(g1.PEOPLE / f'{who}_idle.png', g1.WORK / f'{who}.png'))
        g1.run(ms.edit_graph(GG + scene, [hero], 18800 + i * 71, 1024, 1024, 4, False), out)
        print('done', name, flush=True)


if __name__ == '__main__' and 'gg' in sys.argv[1:]:
    gen_gg()
    names = [n for n, _, _ in GGS if (OUT / f'{n}.png').exists()]
    font = ImageFont.truetype(str(ROOT / 'Assets/GrillSort/Fonts/MPLUSRounded1c-Black.ttf'), 26)
    big, small, pad, cols = 300, 96, 26, 4
    rows = (len(names) + cols - 1) // cols; cw, ch = big + pad, big + small + 80
    sh = Image.new('RGB', (cols * cw + pad, rows * ch + pad), (40, 44, 60)); d = ImageDraw.Draw(sh)
    for k, n in enumerate(names):
        x, y = pad + (k % cols) * cw, pad + (k // cols) * ch; im = Image.open(OUT / f'{n}.png')
        a = squircle(im, big); sh.paste(a, (x, y), a); b = squircle(im, small); sh.paste(b, (x, y + big + 12), b)
        d.text((x + small + 16, y + big + 12 + small / 2), n.split('_')[0], font=font, fill='white', anchor='lm')
    p = ROOT / 'Screenshots/s03/icon_gg_options.png'; sh.save(p); print('sheet', p)


# round 5 (user 2026-12-15: "go with the Skewer Jam icon and make something close to that ... not necessary to use our
# exact food items"). Image 1 = Skewer Jam's icon (iKame's own game, Research/Icons/big/skewerjam_512.png) used ONLY as a
# style reference: glossy chunky skewers big at the front, glowing rim light, fire + grill behind, sparkles. New
# composition, new food, every time; no people.
SJ_REF = ROOT / 'Research/Icons/big/skewerjam_512.png'
SJ = ('Make a NEW square mobile game APP ICON in the SAME art style as image 1 (style reference only: do not copy its '
      'layout or its exact food): glossy, juicy, chunky cartoon food with soft painterly shading, thick saturated '
      'colours, bright golden rim light glowing around every piece, white four-point sparkles, a dark charcoal grill and '
      'warm flames behind. Very readable at small size, the food fills most of the square. NO text, NO letters, NO '
      'people, no frame, no border, art fills the whole square edge to edge. ')
SJS = [
    ('J1_three_diag', 'Three big BBQ skewers standing diagonally, the front one biggest: chunky sausage on top, red '
     'pepper square, grilled chicken chunk, yellow corn wheel, on wooden sticks.'),
    ('J2_one_hero', 'ONE giant hero skewer tilted across the square: grilled meatball, green pepper, plump shrimp, red '
     'onion ring and a juicy steak cube, glaze dripping; flames rising behind.'),
    ('J3_fan', 'Four colourful BBQ skewers fanned out like a hand of cards over a hot grill grate: sausages, peppers, '
     'mushrooms, cherry tomatoes, pineapple chunks.'),
    ('J4_sorted', 'Three skewers side by side, each holding only ONE kind of food (all sausages, all yellow corn, all '
     'green peppers), perfectly sorted, glowing on a hot grill.'),
    ('J5_cross', 'Two big glossy BBQ skewers crossed in an X in front of roaring flames: chicken, sausage, red pepper, '
     'onion, mushroom.'),
    ('J6_tray', 'A tilted black grill tray seen from above at an angle with three glossy skewers lying on it, smoke and '
     'flames curling up around the edges, juices sizzling.'),
    ('J7_korean', 'Three big Korean street-food skewers: glossy red-glazed chicken, fishcake folded on a stick, and '
     'tteok rice cakes in sweet chili sauce, standing diagonally over a grill.'),
    ('J8_meat_veg', 'Two tall skewers in front (chunky beef with peppers, shrimp with lemon and zucchini) and a third '
     'smaller behind, golden sparks and flames, deep warm red-orange background.'),
]


def gen_sj():
    ms.NEG = ''
    ref = ms.upload(SJ_REF)
    for i, (name, scene) in enumerate(SJS):
        out = OUT / f'{name}.png'
        if out.exists():
            continue
        g1.run(ms.edit_graph(SJ + scene, [ref], 21400 + i * 67, 1024, 1024, 4, False), out)
        print('done', name, flush=True)


if __name__ == '__main__' and 'sj' in sys.argv[1:]:
    gen_sj()
    names = [n for n, _ in SJS if (OUT / f'{n}.png').exists()]
    font = ImageFont.truetype(str(ROOT / 'Assets/GrillSort/Fonts/MPLUSRounded1c-Black.ttf'), 26)
    big, small, pad, cols = 300, 96, 26, 4
    rows = (len(names) + cols - 1) // cols; cw, ch = big + pad, big + small + 80
    sh = Image.new('RGB', (cols * cw + pad, rows * ch + pad), (40, 44, 60)); d = ImageDraw.Draw(sh)
    for k, n in enumerate(names):
        x, y = pad + (k % cols) * cw, pad + (k // cols) * ch; im = Image.open(OUT / f'{n}.png')
        a = squircle(im, big); sh.paste(a, (x, y), a); b = squircle(im, small); sh.paste(b, (x, y + big + 12), b)
        d.text((x + small + 16, y + big + 12 + small / 2), n.split('_')[0], font=font, fill='white', anchor='lm')
    p = ROOT / 'Screenshots/s03/icon_sj_options.png'; sh.save(p); print('sheet', p)


# round 6: J1-J4/J6-J8 kept Skewer Jam's own layout and front skewer (the image ref leaks). Same look, described in
# words only: image 1 is a plain white canvas, so nothing can be copied.
SK = ('Square mobile game APP ICON, premium hand-painted cartoon style like top casual food games: glossy, juicy, chunky '
      'grilled food with soft painterly shading and thick saturated warm colours, a bright golden glow outlining every '
      'piece, white four-point sparkles, a dark charcoal grill grate and warm orange flames and smoke behind. Very '
      'readable at small size, the food fills most of the square. NO text, NO letters, NO people, no frame, no border, '
      'art fills the whole square edge to edge, ignore the white input image. ')
SKS = [
    ('K1_cross_big', 'Two huge BBQ skewers crossed in an X filling the square: chunky grilled chicken, red and green '
     'pepper squares, mushrooms, onion, on wooden sticks; flames bursting behind the cross.'),
    ('K2_one_vertical', 'ONE giant BBQ skewer standing straight up in the middle, filling the height: a grilled meatball '
     'on top, then a fat shrimp, a red pepper square, a juicy steak cube and a corn wheel; glaze dripping.'),
    ('K3_sorted_three', 'Three skewers standing upright side by side, perfectly sorted: one all plump sausages, one all '
     'yellow corn wheels, one all green pepper squares; glowing over the grill.'),
    ('K4_grill_closeup', 'A close-up of a hot grill grate seen from above at a slight angle, three glossy skewers lying '
     'across it diagonally (shrimp and pepper, chicken and onion, beef and mushroom), flames licking between the bars.'),
    ('K5_burst', 'Three skewers bursting out of the flames toward us like a fan from the bottom centre: sausages, '
     'peppers, tomatoes, chicken; sparks and sparkles flying.'),
    ('K6_korean', 'Two big Korean street-food skewers crossed: glossy red gochujang chicken and chewy tteok rice cakes '
     'in sweet chili glaze, sesame seeds on top; flames behind.'),
    ('K7_plate', 'A round white plate tilted toward us piled with four glossy BBQ skewers, steam rising, flames and a '
     'grill behind it.'),
    ('K8_drip', 'One fat diagonal skewer of glazed chicken and peppers, a golden drop of sauce falling off it, a second '
     'skewer behind it, bright flames.'),
]


def gen_sk():
    ms.NEG = ''
    blank = ROOT / 'ArtSource/V2/icon_people/_blank.png'
    if not blank.exists():
        Image.new('RGB', (1024, 1024), 'white').save(blank)
    ref = ms.upload(blank)
    for i, (name, scene) in enumerate(SKS):
        out = OUT / f'{name}.png'
        if out.exists():
            continue
        g1.run(ms.edit_graph(SK + scene, [ref], 23900 + i * 59, 1024, 1024, 4, False), out)
        print('done', name, flush=True)


if __name__ == '__main__' and 'sk' in sys.argv[1:]:
    gen_sk()
    names = [n for n, _ in SKS if (OUT / f'{n}.png').exists()]
    font = ImageFont.truetype(str(ROOT / 'Assets/GrillSort/Fonts/MPLUSRounded1c-Black.ttf'), 26)
    big, small, pad, cols = 300, 96, 26, 4
    rows = (len(names) + cols - 1) // cols; cw, ch = big + pad, big + small + 80
    sh = Image.new('RGB', (cols * cw + pad, rows * ch + pad), (40, 44, 60)); d = ImageDraw.Draw(sh)
    for k, n in enumerate(names):
        x, y = pad + (k % cols) * cw, pad + (k // cols) * ch; im = Image.open(OUT / f'{n}.png')
        a = squircle(im, big); sh.paste(a, (x, y), a); b = squircle(im, small); sh.paste(b, (x, y + big + 12), b)
        d.text((x + small + 16, y + big + 12 + small / 2), n.split('_')[0], font=font, fill='white', anchor='lm')
    p = ROOT / 'Screenshots/s03/icon_sk_options.png'; sh.save(p); print('sheet', p)
