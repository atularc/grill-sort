"""Loading-screen + Settings-popup mockups (2026-12-13) through the LOCAL ComfyUI (D:\\AI\\ComfyUI, Qwen-Image).

Reference the user gave: ff1-ff4 (another game's loading screen + settings popup) -> "close to that, not the same".
- Loading: Qwen-Image-Edit-2511 with one of OUR customers (ArtSource/V2/people5) as image 1 -> full-screen key art.
- Settings: Qwen-Image-Edit-2511 over a dimmed shot of our game (Screenshots/check/v42a.png) -> popup mockup.
Start ComfyUI first (D:\\AI\\ComfyUI\\run_nvidia_gpu.bat). Skips results that exist.
  python -I Tools/ArtPipeline/gen_local_mockups.py [loading|settings]
"""
import json, shutil, sys, time, uuid
from pathlib import Path
from PIL import Image, ImageEnhance

sys.path.insert(0, r'D:\AI\Zod Film\tools')
import make_still as ms

ROOT = Path(__file__).resolve().parents[2]
PEOPLE = ROOT / 'ArtSource/V2/people5'
OUT_L = ROOT / 'ArtSource/V2/loading_v3/raw'
OUT_S = ROOT / 'ArtSource/V2/settings_v3/raw'
WORK = ROOT / 'ArtSource/V2/style_refs'
for d in (OUT_L, OUT_S, WORK):
    d.mkdir(parents=True, exist_ok=True)

LOAD_STYLE = (
    'Portrait mobile game loading screen key art, polished glossy cartoon casual-game illustration like a top-grossing '
    'cooking game, soft 3D-like shading, bold clean shapes, vibrant warm saturated colours, soft cinematic lighting, '
    'the character drawn in the exact same cartoon style, face, hairstyle and skin tone as the person in image 1, '
    'shown from the waist up, centred in the middle of the picture, big friendly smile looking at the viewer. '
    'The top quarter of the picture is open sky or soft background with nothing important in it (space for a logo). '
    'A wooden table runs along the bottom fifth in the foreground with a few small props on it. '
    'No text, no letters, no logo, no UI.')

LOADING = [
    ('L01_ponytail_streetbbq', '02_ponytail_girl', 'She wears a white chef apron over her lilac hoodie and holds out a big round platter piled with colourful grilled BBQ skewers (sausage, chicken, peppers, corn), steam rising. Behind her a cosy evening BBQ street with warm string lights and a red food truck, softly blurred, deep teal-blue dusk sky with a few stars.'),
    ('L02_blond_beach', '08_blond_guy', 'He wears a red-and-white striped grill apron over his plaid shirt, holding up tongs in one hand and a plate of juicy grilled skewers in the other. Behind him a bright sunny beach BBQ shack with palm leaves, turquoise sea and a light blue sky with fluffy clouds, softly blurred.'),
    ('L03_braids_nightmarket', '12_braids_lady', 'She holds a fan of five glossy grilled skewers like a bouquet, sauce dripping. Behind her a glowing night food market with red paper lanterns, neon food stall signs without readable text, purple-blue night sky, softly blurred bokeh.'),
    ('L04_granny_winter', '01_granny', 'She wears a cosy red knitted scarf and a white apron, proudly holding a wooden board of grilled kebabs and roasted vegetables. Behind her a snowy winter market at evening with warm golden lights, snowy pine trees and gentle falling snow, deep blue sky, softly blurred.'),
    ('L05_curlyboy_park', '06_curly_boy', 'He raises two giant grilled skewers above his head, cheering, a small chef hat on his curly hair. Behind him a sunny summer park picnic with a red-checkered blanket, a smoking kettle grill, green trees and a bright blue sky, softly blurred.'),
    ('L06_bun_koreanbbq', '04_bun_lady', 'She wears a black apron over her green top and holds a plate of Korean BBQ skewers (glazed tteok rice cakes, chicken, fish cake) shining with red-orange sauce. Behind her a warm Korean street food alley at night with glowing lanterns and a small grill cart, softly blurred, deep indigo sky.'),
    ('L07_ginger_backyard', '09_ginger_boy', 'He happily bites a sausage skewer while holding a plate of more skewers, cheeks puffed, eyes sparkling. Behind him a cheerful backyard BBQ at golden sunset with a smoking grill, fairy lights on a wooden fence and orange-pink sky, softly blurred.'),
    ('L08_pigtails_festival', '10_pigtails_girl', 'She holds a big plate of grilled corn on the cob and colourful veggie skewers, a tiny chef hat clipped in her hair. Behind her a cosy autumn harvest food festival with bunting flags, pumpkins and warm lanterns, warm amber sky, softly blurred.'),
    ('L09_bob_foodtruck', '11_bob_girl', 'She leans out of the serving window of a cute mint-green food truck, handing a paper boat of grilled skewers toward the viewer, a cap on her head. Pastel sky with soft clouds, small potted plants on the truck counter, softly blurred street behind.'),
    ('L10_curlylady_stall', '03_curly_lady', 'She stands behind a wooden BBQ stall grill full of sizzling skewers with little flames, holding one skewer up proudly with a wink. Behind her a warm wooden market stall with a red-and-white striped awning and hanging lights, golden hour sky, softly blurred.'),
]

POP_COMMON = (
    'A single mobile game settings popup window, front view, centred, filling most of the picture width, isolated on a flat '
    'plain solid very dark charcoal background (#141414) with nothing else. The window has strong thick 3D depth: a chunky '
    'rounded beveled frame, glossy highlights on the top edges, a darker thick bottom edge so it looks like a solid slab, '
    'soft inner shadows. At the top, overlapping the frame, a title banner with the big bold bubbly white text "Settings" '
    'with a thick dark outline. A round glossy red close button with a white X at the top right corner. '
    'Inside: a lighter recessed inset card holding three chunky glossy rounded-square 3D icon buttons in a row, each a '
    'coloured puffy button with a bold white glyph: a speaker, a music note, a vibrating phone; under them the labels '
    '"Sound", "Music", "Vibration" in bold dark rounded text. Below the card two big chunky glossy pill buttons side by side '
    'with white bold text with dark outline: "Restart" and "Continue". '
    'Polished casual mobile game UI like top-grossing puzzle games, glossy bubbly 3D, crisp clean rendering, '
    'perfectly spelled text, no other text. ')

SETTINGS = [
    ('S01_wood_board', 'The window is a warm honey-brown wooden board frame with rounded corners and visible soft wood grain, cream inner card. The title sits on a red ribbon banner. Orange icon buttons, a green Restart button and a yellow Continue button.'),
    ('S02_tomato_picnic', 'The window is glossy tomato-red with a thin white-and-red checkered picnic trim around the inner cream card. The title sits on a golden rounded plaque. White icon buttons with red icons. Orange Restart and green Continue buttons.'),
    ('S03_mint_sign', 'The window is soft mint-teal with a thick cream border. The title is painted on a wooden sign hanging from two little ropes above the window. Coral-orange icon buttons. Coral Restart and leaf-green Continue buttons.'),
    ('S04_grill_lid', 'The window looks like a cartoon charcoal-grey metal grill lid with small rivets and a warm orange glow at the edges. The title sits on a flame-orange banner with small cartoon flames. Warm orange icon buttons, red Restart and yellow Continue buttons.'),
    ('S05_mustard_ketchup', 'The window is sunny mustard-yellow with a chocolate-brown outline and cream inner card. The title sits on a ketchup-red rounded banner. Red icon buttons with white icons. Red Restart and green Continue buttons.'),
    ('S06_berry_lantern', 'The window is a rich berry-magenta with a golden rim, two small glowing paper lanterns hanging from the top corners. The title sits on a golden banner. Purple icon buttons with white icons. Pink Restart and teal Continue buttons.'),
    ('S07_chalk_menu', 'The window is a dark green chalkboard menu inside a thick rounded wooden frame. The title sits on a cream paper tag pinned at the top. White chalk-style icon buttons on wooden squares. Orange Restart and green Continue buttons.'),
    ('S08_orange_chef', 'The window is glossy tangerine orange with a cream inner card, a small white chef hat sitting on the top left corner of the frame. The title sits on a cream rounded banner with brown text. Orange icon buttons. Red Restart and green Continue buttons.'),
    ('S09_leaf_apron', 'The window is fresh leaf-green with a light wooden trim, the title on a red-and-white striped apron-style banner. Cream icon buttons with green icons. Yellow Restart and orange Continue buttons.'),
    ('S10_caramel_cream', 'The window is glossy cream-white with a thick caramel-brown candy-like border. The title sits on a sausage-shaped rounded red banner. Caramel-orange icon buttons. Red Restart and green Continue buttons.'),
]


def white_ref(src: Path, dst: Path):
    im = Image.open(src).convert('RGBA')
    bg = Image.new('RGBA', im.size, (255, 255, 255, 255))
    bg.alpha_composite(im)
    bg.convert('RGB').save(dst)
    return dst


def dimmed_game(dst: Path):
    im = Image.open(ROOT / 'Screenshots/check/v42a.png').convert('RGB').resize((864, 1536), Image.LANCZOS)
    im = ImageEnhance.Brightness(im).enhance(0.38)
    im.save(dst)
    return dst


def run(graph, out: Path):
    pid = ms.post('/prompt', json.dumps({'prompt': graph, 'client_id': uuid.uuid4().hex}).encode(), 'application/json')['prompt_id']
    t0 = time.time()
    while True:
        h = ms.get(f'/history/{pid}')
        if pid in h:
            if h[pid].get('status', {}).get('status_str') == 'error':
                print('ERROR', out.name, json.dumps(h[pid]['status'].get('messages', []))[-800:], flush=True)
                return
            for node in h[pid]['outputs'].values():
                for f in node.get('images', []):
                    shutil.copy2(ms.COMFY_OUT / f.get('subfolder', '') / f['filename'], out)
                    print(f'{out.name} ok ({time.time() - t0:.0f}s)', flush=True)
                    return
        time.sleep(3)


def main():
    which = sys.argv[1:] or ['loading', 'settings']
    ms.NEG = ''
    steps = int(next((a[6:] for a in which if a.startswith('steps=')), 4))
    if 'settings' in which:
        ms.NEG = 'blurry, low quality, misspelled text, extra text, gibberish letters, photo, realistic, background scene'
        for i, (name, look) in enumerate(SETTINGS):
            out = OUT_S / f'{name}.png'
            if not out.exists():
                run(ms.t2i_graph(POP_COMMON + look, 9100 + i * 7, 1056, 1248, steps), out)
        ms.NEG = ''
    if 'loading' in which:
        for i, (name, who, scene) in enumerate(LOADING):
            out = OUT_L / f'{name}.png'
            if out.exists():
                continue
            ref = ms.upload(white_ref(PEOPLE / f'{who}_idle.png', WORK / f'{who}.png'))
            run(ms.edit_graph(f'{scene} {LOAD_STYLE}', [ref], 5100 + i * 11, 864, 1536, steps, False), out)


if __name__ == '__main__':
    main()
