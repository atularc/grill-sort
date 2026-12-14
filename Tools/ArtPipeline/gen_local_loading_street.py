"""Loading key art round 9 (2026-12-14), local ComfyUI. User idea: a full loading background set in the sunny street you
see through the level's diner window (grillhouse_window/background.png): trees, pastel shop fronts, lamp posts, the
yellow-and-white awning. One of our people runs a roadside BBQ food cart there, like an American street-food cart.
Image 1 = the window crop of the game background (the place), image 2 = the vendor (people5).
  python -I Tools/ArtPipeline/gen_local_loading_street.py [only=S1,S3]  -> ArtSource/V2/loading_street/<name>.png + sheet
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, str(Path(__file__).resolve().parent))
import gen_local_mockups as g1
ms = g1.ms

ROOT = g1.ROOT
OUT = ROOT / 'ArtSource/V2/loading_street'
OUT.mkdir(parents=True, exist_ok=True)
STREET = OUT / 'street_ref.png'

BASE = ('Image 1 shows OUR place: the sunny tree-lined town street with pastel shop fronts, round green trees, a black '
        'street lamp, blue sky with soft clouds and a yellow-and-white striped awning, in a soft 3D cartoon style. Draw that '
        'same street, same style, same colours and light, as ONE full picture standing on the pavement (not through a '
        'window, no window frame, no room). Image 2 is OUR vendor: keep the face, hair and skin tone exactly. '
        'Portrait 9:16 mobile cooking game loading screen, bright rich sunny colours, clean, no text, no letters, no logo, '
        'no UI. The top 25 percent stays calm (sky, tree tops) and the bottom 15 percent is just plain empty pavement (draw nothing there, no bar, no dots). ')
SCENES = [
    ('S1_cart_front', 'In the middle stands a cute roadside BBQ food cart (American street-food cart): a red cart on two '
     'wheels with a yellow-and-white striped umbrella, a glowing grill on top full of colourful BBQ skewers with soft '
     'steam rising. The vendor stands behind the cart smiling and waving, wearing a red apron. Seen from the front.', '04_bun_lady'),
    ('S2_cart_side', 'A cute vintage food trolley parked by the kerb under a tree, seen from a three-quarter angle: '
     'yellow-and-white striped canopy, a little grill with sizzling BBQ skewers and steam, a small chalk menu board with '
     'only drawings of skewers, a sauce bottle. The vendor in a white cap and apron holds up a skewer, smiling.', '08_blond_guy'),
    ('S3_cart_customer', 'A roadside BBQ food cart with a striped awning in the middle: the vendor grills skewers and '
     'hands one over the cart to a happy little customer; skewers glow on the grill with gentle steam, string lights hang '
     'from the awning, a few potted plants beside the cart.', '01_granny'),
    ('S4_cart_close', 'Close and big: the BBQ food cart fills the lower 60 percent, its grill packed with colourful juicy '
     'skewers, small flames and steam; the vendor leans on the cart behind it with a big smile and a thumbs up; the street '
     'with trees and shops softly blurred behind.', '02_ponytail_girl'),
]

# round 2 (user: "like this but I need better"): the cart is the hero, big and charming; lively pavement instead of
# empty road; warm late-afternoon light; lots of food appeal.
RICH = ('Premium polished mobile game key art, like the loading screen of a top cooking game: rich saturated warm colours, '
        'golden late-afternoon sunlight, soft bokeh glow, crisp clean shapes, lots of charming detail. The food cart is the '
        'HERO, big in the centre (about 75 percent of the picture width), the vendor big and expressive behind it. '
        'The pavement around it is lively: flower pots, a little cafe table, bunting flags between the lamp posts; '
        'NO empty grey road. Any menu board shows only pictures of skewers, never writing. ')
SCENES += [
    ('B1_red_cart', RICH + 'A cute red-and-wood BBQ food cart with big spoked wheels, a yellow-and-white striped awning '
     'with scalloped edges and warm string lights, a long glowing grill packed with colourful juicy BBQ skewers, flames '
     'licking up, thick soft steam. The vendor waves happily with a skewer in the other hand, red apron.', '04_bun_lady'),
    ('B2_trolley', RICH + 'A charming vintage wooden food trolley with a striped red-and-white canopy, hanging lanterns, '
     'jars of sauce, a grill full of sizzling glazed skewers with steam; the vendor in a white chef hat flips skewers and '
     'smiles at us; a small happy customer waits beside the cart holding a skewer.', '08_blond_guy'),
    ('B3_corner', RICH + 'A street corner food cart under a big round tree: mint-green cart with a yellow-and-white '
     'striped umbrella, glowing grill with colourful skewers, flames and steam, little potted flowers on the cart; the '
     'vendor leans forward with a big smile offering a skewer to the viewer.', '02_ponytail_girl'),
    ('B4_night_lights', RICH + 'Golden-hour sunset sky in orange and pink, the street lamps and the string lights just '
     'turning on; a red BBQ food cart with a striped awning glows warmly, its grill full of colourful skewers with '
     'flames and steam; the vendor waves with a big smile.', '04_bun_lady'),
]

# round 3 (user: "more versions, make sure everything is balanced"): symmetric framing, cart centred, vendor in proportion.
BAL = (RICH + 'BALANCED symmetric composition: the cart exactly in the centre; the left and right sides framed equally '
       '(one lamp post and one round tree on each side, flower pots on both sides); sky and tree tops fill the top 25 '
       'percent, the cart and vendor the middle 50 percent, sunny pavement with flowers the bottom 25 percent. The vendor is '
       'normal adult size for the cart (the cart counter at their waist, their head under the awning). Even spacing, nothing '
       'cramped on one side, no big empty areas. Absolutely no writing or letters anywhere, menu boards only show pictures. ')
SCENES += [
    ('C1_red_wave', BAL + 'A red-and-wood BBQ cart with a yellow-and-white scalloped awning and string lights, a grill full '
     'of colourful skewers, gentle flames and steam; the vendor in a red apron waves with one hand.', '04_bun_lady'),
    ('C2_wood_chef', BAL + 'A vintage wooden food trolley with a red-and-white striped canopy and two hanging lanterns, a '
     'grill of glazed skewers with steam; the vendor in a white chef hat holds up a skewer and smiles.', '08_blond_guy'),
    ('C3_mint_offer', BAL + 'A mint-green cart with a yellow-and-white striped awning, a grill of colourful skewers with '
     'flames and steam; the vendor smiles and holds a skewer out toward us.', '02_ponytail_girl'),
    ('C4_two_customers', BAL + 'A red BBQ cart with a striped awning and string lights; the vendor grills skewers in the '
     'middle, one happy customer on the left and one on the right of the cart, each holding a skewer, mirrored.', '04_bun_lady'),
    ('C5_orange_cart', BAL + 'A sunny orange-and-cream BBQ cart with a turquoise-and-white striped awning, a grill packed '
     'with skewers, steam rising; the vendor gives a thumbs up with a big grin.', '05_hoodie_boy'),
    ('C6_golden_hour', BAL + 'Warm golden late-afternoon light, soft peach sky; the red BBQ cart with a striped awning '
     'glows with string lights and flames, steam rising; the vendor waves happily.', '03_curly_lady'),
]


def street_ref():
    if not STREET.exists():
        bg = Image.open(ROOT / 'Assets/GrillSort/Art/V2/Backgrounds/Options/grillhouse_window/background.png').convert('RGB')
        bg.crop((90, 0, 930, 300)).save(STREET)   # the window: awning, trees, shops, lamp post
    return STREET


def gen(only):
    ms.NEG = ''
    street = ms.upload(street_ref())
    for i, (name, scene, who) in enumerate(SCENES):
        out = OUT / f'{name}.png'
        if (only and name.split('_')[0] not in only) or out.exists():
            continue
        hero = ms.upload(g1.white_ref(g1.PEOPLE / f'{who}_idle.png', g1.WORK / f'{who}.png'))
        g1.run(ms.edit_graph(BASE + scene, [street, hero], 12100 + i * 37 + {'B': 500, 'C': 900}.get(name[0], 0), 864, 1536, 4, False), out)
        print('done', name, flush=True)


def sheet():
    font = ImageFont.truetype(str(ROOT / 'Assets/GrillSort/Fonts/MPLUSRounded1c-Black.ttf'), 28)
    names = [n for n, _, _ in SCENES if (OUT / f'{n}.png').exists()]
    tw, th = 360, 640
    sh = Image.new('RGB', (len(names) * (tw + 12) + 12, th + 56), (28, 28, 34)); d = ImageDraw.Draw(sh)
    for k, n in enumerate(names):
        im = Image.open(OUT / f'{n}.png').convert('RGB').resize((tw, th), Image.LANCZOS)
        x = 12 + k * (tw + 12)
        d.text((x + tw / 2, 24), n.replace('_', ' '), font=font, fill='white', anchor='mm')
        sh.paste(im, (x, 46))
    p = ROOT / 'Screenshots/s03/loading_street_options.png'; sh.save(p); print('sheet', p)



# round 4 (user: "I like C1 but it's zoomed out"): the same C1 scene, the camera moved in. Image 1 = C1 itself.
ZOOM = ('Image 1 is our loading screen. Redraw EXACTLY the same scene, same style, same colours and light: the same red '
        'BBQ cart with the yellow-and-white striped awning, string lights and bunting, the same vendor (image 2: keep her '
        'face, hair bun and red apron), the same picture menu board, round trees, lamp post, flower pots and cafe table. '
        'But the CAMERA IS MUCH CLOSER: the cart fills about 90 percent of the picture width and sits in the lower middle, '
        'the vendor is big and clearly visible behind the grill with a happy smile, the grill packed with colourful '
        'skewers and soft steam. Tree tops and a little blue sky at the top 20 percent, the pavement at the bottom 15 '
        'percent. Balanced, centred. Portrait 9:16. No writing or letters anywhere. ')
ZOOMS = [('Z1_close_grill', 'She grills the skewers and smiles at us.'),
         ('Z2_close_wave', 'She waves at us with one hand, holding a skewer in the other.'),
         ('Z3_close_offer', 'She leans forward and holds a skewer out toward us, smiling.')]


def gen_zoom(only):
    ms.NEG = ''
    c1 = ms.upload(OUT / 'C1_red_wave.png')
    hero = ms.upload(g1.white_ref(g1.PEOPLE / '04_bun_lady_idle.png', g1.WORK / '04_bun_lady.png'))
    for i, (name, act) in enumerate(ZOOMS):
        out = OUT / f'{name}.png'
        if (only and name.split('_')[0] not in only) or out.exists():
            continue
        g1.run(ms.edit_graph(ZOOM + act, [c1, hero], 13300 + i * 41, 864, 1536, 4, False), out)
        print('done', name, flush=True)




def crop_zoom():
    """C1 zoomed in code: crop around the cart (x1.44), upscale, then Qwen-Edit redraws it sharp with nothing changed."""
    src = Image.open(OUT / 'C1_red_wave.png').convert('RGB')
    w = 600; h = round(w * 16 / 9); x0 = 455 - w // 2; y0 = 1170 - round(h * .84)
    crop = src.crop((x0, y0, x0 + w, y0 + h)).resize((864, 1536), Image.LANCZOS)
    p = OUT / 'Z0_crop_raw.png'; crop.save(p)
    ms.NEG = ''
    ref = ms.upload(p)
    hero = ms.upload(g1.white_ref(g1.PEOPLE / '04_bun_lady_idle.png', g1.WORK / '04_bun_lady.png'))
    for i in range(2):
        out = OUT / f'Z{4 + i}_crop_sharp.png'
        if not out.exists():
            g1.run(ms.edit_graph('Redraw image 1 EXACTLY as it is, same framing, same composition, same colours, same '
                                 'objects in the same places, only in crisp high detail and sharp clean edges (it is a '
                                 'blurry upscale). The vendor is the woman of image 2: keep her face. No writing or '
                                 'letters anywhere.', [ref, hero], 14400 + i * 7, 864, 1536, 4, True), out)
            print('done', out.name, flush=True)


if __name__ == '__main__':
    args = sys.argv[1:]
    only = next((a.split('=')[1].split(',') for a in args if a.startswith('only=')), None)
    if 'crop' in args:
        crop_zoom(); sys.exit()
    if 'zoom' in args:
        gen_zoom(only); sys.exit()
    if 'sheet' not in args:
        gen(only)
    sheet()
