"""Top band art (2026-12-14), local ComfyUI (Qwen-Image 2512 / Qwen-Image-Edit 2511). User: on tall phones the counter
comes down and the band freed under the HUD gets a hanging stall sign + string lights.
  - bgtop_*.png : the diner background (grillhouse_window/background.png) extended UPWARD by 256 px (outpaint of the grey
                  band in outpaint_in.png); cut to Art/V2/Backgrounds/Options/grillhouse_window/background_top.png
  - sign_*.png  : a blank hanging wooden sign (text is TMP in game), on white
  - lights_*.png: a string of warm bulbs on a sagging wire, on white (its wire ran off the image top: replaced by garland)
  - corner_*.png : ONE wire from the top-left corner to the top-right corner, five bulbs (no hooks), on white
  - garland_*.png: the string in two swags on three brass hooks (left / middle / right), on white
Start ComfyUI first (D:\\AI\\ComfyUI\\run_nvidia_gpu.bat). Skips results that exist.
  python -I Tools/ArtPipeline/gen_local_top_band.py [bgtop|sign|lights|garland|corner]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import gen_local_mockups as g1
ms = g1.ms

ROOT = g1.ROOT
OUT = ROOT / 'ArtSource/V2/top_band'
OUT.mkdir(parents=True, exist_ok=True)

STYLE = ('Polished casual mobile game art, soft 3D-rendered cartoon look, smooth shading, warm saturated colours, '
         'clean shapes, matching a cosy cartoon diner. ')

BGTOP = ('Fill the flat grey band at the top of the picture by continuing the scene upward: the warm cream diner wall and '
         'the wooden window frame continue up, the yellow-and-white striped awning stays where it is, above it the wall '
         'continues with a wooden beam near the very top and the pendant lamp cord on the left goes up to the ceiling. '
         'Keep everything below the grey band EXACTLY as it is, same style, colours and lighting. No text, no new objects.')

SIGN = (STYLE + 'One single blank hanging wooden shop sign board, wide rectangle with rounded corners (about 3.6 times as '
        'wide as tall), warm honey-brown planks with soft wood grain, a darker chunky wooden rim, two short brown ropes '
        'going straight up from its top left and top right corners. Seen straight from the front, centred, filling most '
        'of the picture width. The board face is EMPTY: no text, no letters, no pictures. Isolated on a plain pure white '
        'background, no shadow on the background.')

LIGHTS = (STYLE + 'One single string of 15 round warm glowing yellow-white festoon light bulbs hanging from a thin dark '
          'brown wire that sags gently in one smooth curve from the left edge to the right edge of the picture, each '
          'bulb on a small dark socket, evenly spaced, seen from the front. Isolated on a plain pure white background, '
          'nothing else, no text.')


GARLAND = (STYLE + 'One single string of about 20 small round warm glowing yellow-white festoon light bulbs on a thin dark brown '
           'wire, hanging in TWO equal gentle swags side by side. The wire is held up at exactly three points by three '
           'small shiny brass hooks: one hook near the far left edge, one hook in the exact horizontal middle, one hook '
           'near the far right edge, all three hooks at the same height near the top of the picture. The wire loops '
           'over each hook and is clearly attached to it; nothing hangs loose, the wire does not leave the picture. Each '
           'bulb on a small dark socket, evenly spaced, seen from the front. Isolated on a plain pure white background, '
           'nothing else, no text.')


# user 2026-12-14 (on the phone): hooks "holding air" make no sense; few bulbs; the wire must reach both screen corners
CORNER = (STYLE + 'One single thin dark brown electric wire that ENTERS the picture exactly at the top-left corner and LEAVES '
          'it exactly at the top-right corner, sagging between them in one smooth gentle curve (the lowest point in the '
          'middle, at about half the picture height). Only FIVE round warm glowing yellow-white festoon bulbs hang from '
          'the wire on small dark sockets, evenly spaced along it, with plenty of bare wire between them. Nothing else: '
          'no hooks, no nails, no poles. Seen from the front. Isolated on a plain pure white background, no text.')


# user 2026-12-14: "make it look good, I need to see more design for this" - sign style options (blank faces: the
# title and the food icons are drawn in game)
ROPES = ('two short brown ropes going straight up from its top left and top right corners. Seen straight from the front, '
         'centred, filling most of the picture width. The face is EMPTY: no text, no letters, no pictures. Isolated on a '
         'plain pure white background, no shadow on the background.')
SIGN_STYLES = {
    'chalk': 'One single hanging menu chalkboard, wide rectangle (about 2.6 times as wide as tall), dark green-black '
             'chalkboard face with faint chalk smudges, framed by a thick rounded honey-wood frame with small brass '
             'corner caps, ',
    'diner': 'One single hanging retro diner enamel sign, wide rounded rectangle (about 2.6 times as wide as tall), glossy '
             'cherry-red face with a thick cream inner border line and a chunky dark-red outer rim, four little silver '
             'bolts in the corners, ',
    'awning': 'One single hanging wooden shop sign, wide rectangle (about 2.4 times as wide as tall), warm honey-brown '
              'planks, with a tiny scalloped yellow-and-white striped fabric awning along its whole top edge, a dark '
              'wooden rim, ',
    'flame': 'One single hanging wooden BBQ shop sign, wide rectangle with rounded corners (about 2.4 times as wide as '
             'tall), dark walnut wood with a warm orange glow on the rim, a small cartoon flame and two crossed grill '
             'skewers carved on top of the board as a crest, ',
    'ribbon': 'One single hanging cream parchment board (about 2.6 times as wide as tall) with a red fabric ribbon banner '
              'wrapped across its upper part, gold trim, ',
}


def signs():
    ms.NEG = 'text, letters, words, watermark, blurry, photo, realistic'
    for i, (k, v) in enumerate(SIGN_STYLES.items()):
        out = OUT / f'style_{k}.png'
        if not out.exists():
            g1.run(ms.t2i_graph(STYLE + v + ROPES, 8800 + i * 13, 1280, 640, 4), out)
            print('done', k, flush=True)


def main():
    which = sys.argv[1:] or ['bgtop', 'sign', 'lights']
    if 'styles' in which:
        signs()
    if 'bgtop' in which:
        ms.NEG = ''
        ref = ms.upload(OUT / 'outpaint_in.png')
        for i in range(1):   # bgtop_0 lined up (240 px over the original): one is enough
            out = OUT / f'bgtop_{i}.png'
            if not out.exists():
                g1.run(ms.edit_graph(BGTOP, [ref], 8300 + i * 17, 1024, 768, 4, True), out)
    ms.NEG = 'text, letters, words, watermark, blurry, photo, realistic'
    if 'sign' in which:
        for i in range(2):
            out = OUT / f'sign_{i}.png'
            if not out.exists():
                g1.run(ms.t2i_graph(SIGN, 8400 + i * 13, 1472, 640, 4), out)
    if 'corner' in which:
        for i in range(3):
            out = OUT / f'corner_{i}.png'
            if not out.exists():
                g1.run(ms.t2i_graph(CORNER, 8700 + i * 13, 1664, 384, 4), out)
    if 'garland' in which:
        for i in range(3):
            out = OUT / f'garland_{i}.png'
            if not out.exists():
                g1.run(ms.t2i_graph(GARLAND, 8600 + i * 13, 1664, 320, 4), out)
    if 'lights' in which:
        for i in range(2):
            out = OUT / f'lights_{i}.png'
            if not out.exists():
                g1.run(ms.t2i_graph(LIGHTS, 8500 + i * 13, 1664, 448, 4), out)


if __name__ == '__main__':
    main()
