"""Hard-level start card art (user 2026-12-05: a Sort Streak style card with a "% of players fail" line, in our look).

  python -I Tools/ArtPipeline/make_hard_card.py
Writes Assets/GrillSort/Art/V2/UI/hard_band.png (full-width grill-red band, ember dots), hard_badge.png (cream
rounded diamond with one flame), hard_panel.png (white rounded card, 9-slice 48). Drawn at 4x and scaled down.
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
UI = ROOT / 'Assets' / 'GrillSort' / 'Art' / 'V2' / 'UI'
SS = 4


def vgrad(w, h, top, bottom):
    g = Image.new('RGBA', (1, h))
    for y in range(h):
        t = y / max(1, h - 1)
        g.putpixel((0, y), tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3)) + (255,))
    return g.resize((w, h))


def band():
    w, h = 1080 * SS, 150 * SS
    im = vgrad(w, h, (232, 62, 58), (178, 28, 44))
    dots = Image.new('RGBA', (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(dots)
    # ember dots, a soft repeating pattern (Sort Streak uses diagonal hatching; ours are warm sparks)
    for row in range(5):
        for col in range(40):
            x = col * 28 * SS + (row % 2) * 14 * SS; y = (16 + row * 30) * SS
            r = 3 * SS
            d.ellipse((x - r, y - r, x + r, y + r), fill=(255, 140, 110, 38))
    im.alpha_composite(dots); d = ImageDraw.Draw(im)
    d.rectangle((0, 0, w, 6 * SS), fill=(255, 150, 130, 255))          # thin light top edge
    d.rectangle((0, h - 10 * SS, w, h), fill=(130, 16, 32, 255))       # darker bottom lip
    im.resize((1080, 150), Image.LANCZOS).save(UI / 'hard_band.png')


def badge():
    s = 170 * SS
    im = Image.new('RGBA', (s, s), (0, 0, 0, 0))
    sq = Image.new('RGBA', (s, s), (0, 0, 0, 0)); d = ImageDraw.Draw(sq)
    m = 30 * SS
    d.rounded_rectangle((m, m, s - m, s - m), radius=26 * SS, fill=(255, 248, 236, 255), outline=(150, 20, 36, 255), width=7 * SS)
    d.rounded_rectangle((m + 18 * SS, m + 18 * SS, s - m - 18 * SS, s - m - 18 * SS), radius=16 * SS, fill=(222, 50, 52, 255))
    sq = sq.rotate(45, resample=Image.BICUBIC)
    sh = sq.split()[3].filter(ImageFilter.GaussianBlur(6 * SS)).point(lambda a: a * .45)
    im.paste((60, 10, 20, 255), (0, 6 * SS), sh)
    im.alpha_composite(sq)
    flames = Image.open(UI / 'prop_flame_strip.png').convert('RGBA')
    # the strip's flames overlap, so one whole flame is the left half of the first one, mirrored (its tip is at x ~47)
    half = flames.crop((0, 0, 47, flames.height))
    one = Image.new('RGBA', (94, flames.height), (0, 0, 0, 0))
    one.paste(half, (0, 0)); one.paste(half.transpose(Image.FLIP_LEFT_RIGHT), (47, 0))
    one = one.crop(one.getbbox())
    fh = 84 * SS; one = one.resize((int(one.width * fh / one.height), fh), Image.LANCZOS)
    im.alpha_composite(one, ((s - one.width) // 2, (s - one.height) // 2 - 2 * SS))
    im.resize((170, 170), Image.LANCZOS).save(UI / 'hard_badge.png')


def panel():
    w, h = 240 * SS, 160 * SS
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.rounded_rectangle((0, 0, w - 1, h - 1), radius=40 * SS, fill=(226, 206, 184, 255))        # cream lip
    d.rounded_rectangle((0, 0, w - 1, h - 8 * SS), radius=40 * SS, fill=(255, 252, 246, 255))
    im.resize((240, 160), Image.LANCZOS).save(UI / 'hard_panel.png')


def borders():
    import json
    f = UI / 'borders.json'; b = json.loads(f.read_text(encoding='utf-8'))
    b['hard_panel.png'] = [48, 48, 48, 48]
    f.write_text(json.dumps(b, indent=1), encoding='utf-8')


if __name__ == '__main__':
    band(); badge(); panel(); borders(); print('ok')
