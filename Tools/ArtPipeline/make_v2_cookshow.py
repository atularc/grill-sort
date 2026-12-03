# V2 cook-show preview video (2026-12-04): the Satay Grill-style "juice" mapped onto our vertical tray, for Aaron.
# Last piece lands + gold glint -> flames rise + fan waves + embers -> gochujang bottle glazes top to bottom
# ("Glazed!") -> "Sizzling!" -> the skewer lifts, turns and flies onto the customer's plate with a sparkle trail
# -> lands with a bounce, "+10", NICE! sticker + stars on the order card.
# Frames are rendered at 1080x1920, 30 fps, into the scratch folder given as argv[1], then encoded with ffmpeg to
# Docs/Mockups/V2-CookShow.mp4.   Usage: python -I Tools/ArtPipeline/make_v2_cookshow.py <frames_dir>
import os, sys, math, random, subprocess
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import compose_v2_mockups as C
from PIL import Image, ImageDraw, ImageFilter, ImageEnhance

FPS, DUR = 30, 4.6
CX = C.TRAY_X[2]
FOOD = "dakkochi"
random.seed(7)

def ease_out(t): return 1 - (1 - t) ** 3
def ease_in_out(t): return 3 * t * t - 2 * t * t * t
def back_out(t, k=1.7): t -= 1; return t * t * ((k + 1) * t + k) + 1
def clamp(t): return max(0.0, min(1.0, t))
def seg(t, a, b): return clamp((t - a) / (b - a))

piece = C.fit(C.L("food", FOOD), w=144)
pshadow = C.shadow_of(piece, .6, 8)
def glazed(p, k):
    if k <= 0: return p
    tint = Image.new("RGBA", p.size, (196, 40, 18, 0)); tint.putalpha(p.split()[3].point(lambda v: v * 0.30 * k))
    out = p.copy(); out.alpha_composite(tint)
    out = ImageEnhance.Contrast(out).enhance(1 + 0.12 * k)
    # wet highlight streak (soft, small)
    hl = Image.new("RGBA", p.size, (0, 0, 0, 0)); d = ImageDraw.Draw(hl)
    d.ellipse([p.width * .3, p.height * .18, p.width * .55, p.height * .3], fill=(255, 255, 255, int(150 * k)))
    hl = hl.filter(ImageFilter.GaussianBlur(4)); hl.putalpha(Image.fromarray(__import__("numpy").minimum(
        __import__("numpy").asarray(hl.split()[3]), __import__("numpy").asarray(p.split()[3]))))
    out.alpha_composite(hl)
    return out
glazed_pieces = [glazed(piece, k / 10) for k in range(11)]

flame = C.fit(C.L("props", "flame_strip"), w=196)
flame = flame.resize((flame.width, int(flame.height * 1.7)), Image.LANCZOS)
heart = C.fit(C.L("icons", "heart"), w=70)
fan = C.fit(C.L("props", "fan"), w=124)
bottle = C.fit(C.L("props", "sauce_bottle"), w=120)
star = C.L("icons", "star")
sticker = C.fit(C.L("ui", "sticker"), w=210)

# whole skewer for the serve flight: vertical stick + 4 glazed pieces, same spacing as on the tray
SK_H = C.SLOT_Y[3] - C.SLOT_Y[0] + 220
def build_skewer():
    im = Image.new("RGBA", (200, SK_H + 40), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.rounded_rectangle([92, 0, 108, SK_H + 40], 7, fill=(176, 120, 60)); d.rounded_rectangle([92, 0, 102, SK_H + 40], 5, fill=(226, 176, 104))
    for i in range(4):
        C.put(im, glazed_pieces[10], 100, 110 + i * 202)
    return im
skewer_img = build_skewer()
PRAISE_Y = C.COUNTER_TOP + 96   # NICE sticker on the counter, under the plate (user 2026-12-04: not on the order card)
PLATE_FIT = 150 / skewer_img.height   # landed skewer is 150 px long: fits inside the 176 px plate

base = C.level_screen(cook=False)

def text_pop(im, s, x, y, size, t, fill, sfill):
    if t <= 0 or t >= 1.6: return
    sc = back_out(min(1, t / 0.35)) if t < 0.35 else 1.0
    a = 1.0 if t < 1.2 else max(0, 1 - (t - 1.2) / 0.4)
    layer = Image.new("RGBA", im.size, (0, 0, 0, 0))
    C.text(layer, s, x, y - 20 * t, max(8, int(size * sc)), fill=fill, stroke=6, sfill=sfill)
    if a < 1: layer.putalpha(layer.split()[3].point(lambda v: v * a))
    im.alpha_composite(layer)

embers = [(random.uniform(-70, 70), random.uniform(0, 1), random.uniform(0.6, 1.2), random.randint(5, 10)) for _ in range(26)]
trail = []

def frame(t):
    im = base.copy()
    # --- the order card: NICE + stars after landing
    tl = t - 3.75
    # --- golden glow while cooking
    gk = seg(t, 0.55, 0.9) * (1 - seg(t, 2.7, 3.0))
    if gk > 0:
        g = C.glow(520, (255, 196, 70), int(200 * gk)).resize((440, 1200), Image.LANCZOS)
        C.put(im, g, CX, C.TRAY_TOP + C.TRAY_H / 2)
    # --- flames per slot (rise 0.6-0.9, flicker, sink 1.7-2.0)
    fk = seg(t, 0.6, 0.85) * (1 - seg(t, 1.75, 2.05))
    if fk > 0:
        for i, y in enumerate(C.SLOT_Y):
            fl = 0.85 + 0.15 * math.sin(t * 31 + i * 1.7)
            f = flame.resize((flame.width, max(1, int(flame.height * fk * fl))), Image.LANCZOS)
            im.alpha_composite(f, (round(CX - f.width / 2), round(y + 86 - f.height)))
    # --- pieces (until the skewer takes over at 2.55)
    if t < 2.55:
        for i in range(4):
            y = C.SLOT_Y[i]
            if i == 3:
                d = seg(t, 0.0, 0.35)
                y = y - 260 * (1 - ease_out(d)) if d < 1 else y
                if t > 0.35: y -= 14 * math.sin(min(1, (t - 0.35) / 0.18) * math.pi)  # little bounce
            gl = seg(t, 1.35 + i * 0.16, 1.55 + i * 0.16)
            p = glazed_pieces[round(gl * 10)]
            jig = 2 * math.sin(t * 40 + i) if 0.6 < t < 2.0 else 0
            C.put(im, pshadow, CX + 6, y + 14); C.put(im, p, CX + jig, y)
    # --- gold glint sweeping down the skewer after the last piece lands
    gt = seg(t, 0.38, 0.62)
    if 0 < gt < 1:
        gy = C.SLOT_Y[0] - 80 + (C.SLOT_Y[3] - C.SLOT_Y[0] + 160) * gt
        C.put(im, C.glow(240, (255, 245, 190), 230).resize((210, 130)), CX, gy)
    # --- embers
    if 0.6 < t < 2.2:
        d = ImageDraw.Draw(im)
        for ex, ph, sp, r in embers:
            u = ((t - 0.6) * sp + ph) % 1.0
            x = CX + ex + 10 * math.sin(u * 9 + ph * 6); y = C.SLOT_Y[3] + 60 - u * 760
            a = int(255 * (1 - u))
            d.ellipse([x - r / 2, y - r / 2, x + r / 2, y + r / 2], fill=(255, 170 + int(60 * (1 - u)), 60, a))
    # --- fan waving at the side
    fa = seg(t, 0.55, 0.75) * (1 - seg(t, 1.9, 2.1))
    if fa > 0:
        f = fan.rotate(18 + 22 * math.sin(t * 22), resample=Image.BICUBIC, expand=True)
        if fa < 1: f.putalpha(f.split()[3].point(lambda v: v * fa))
        C.put(im, f, CX + 104 + 30 * (1 - fa), C.SLOT_Y[2] + 30)
    # --- gochujang bottle sweeping down, pouring
    bt = seg(t, 1.25, 2.15)
    if 0 < bt < 1:
        enter = ease_out(seg(t, 1.25, 1.4)); leave = seg(t, 2.0, 2.15)
        by = C.SLOT_Y[0] - 70 + (C.SLOT_Y[3] - C.SLOT_Y[0]) * ease_in_out(seg(t, 1.35, 2.0))
        b = bottle.rotate(150, resample=Image.BICUBIC, expand=True)
        C.put(im, b, CX + 60 + 200 * (1 - enter) + 200 * leave, by - 70)
        d = ImageDraw.Draw(im)
        if 1.4 < t < 2.0:
            d.line([(CX + 18, by - 10), (CX + 8, by + 40)], fill=(200, 36, 20), width=9)
    text_pop(im, "Glazed!", CX + 60, C.SLOT_Y[2] + 120, 44, t - 1.7, (255, 244, 226), (196, 40, 18))
    text_pop(im, "Sizzling!", CX, C.SLOT_Y[1] + 100, 58, t - 2.05, (255, 214, 64), (120, 48, 12))
    # --- serve flight: lift, turn to -12 deg, shrink, arc to the plate
    if t >= 2.55:
        u = seg(t, 2.55, 3.6)
        lift = ease_out(seg(t, 2.55, 2.8))
        fly = ease_in_out(seg(t, 2.75, 3.55))
        x0, y0 = CX, (C.SLOT_Y[0] + C.SLOT_Y[3]) / 2 - 50 * lift
        x1, y1 = CX, C.COUNTER_TOP + 30          # plate centre (plate drawn at COUNTER_TOP + 34)
        cx = x0 + (x1 - x0) * fly + 140 * math.sin(fly * math.pi)
        cy = y0 + (y1 - y0) * fly - 160 * math.sin(fly * math.pi)
        ang = 0 + (-90) * ease_in_out(seg(t, 2.65, 3.4))   # vertical -> flat along the plate
        sc = 1.0 - (1.0 - PLATE_FIT) * ease_in_out(seg(t, 2.7, 3.5))
        land = seg(t, 3.55, 3.8)
        sq = 1 + 0.12 * math.sin(land * math.pi) if 0 < land < 1 else 1
        s = skewer_img.resize((max(1, int(skewer_img.width * sc * sq)), max(1, int(skewer_img.height * sc / sq))), Image.LANCZOS)
        s = s.rotate(ang, resample=Image.BICUBIC, expand=True)
        if 2.8 < t < 3.6: trail.append((cx, cy, t))
        d = ImageDraw.Draw(im)
        for (px, py, pt) in trail:
            age = t - pt
            if 0 <= age < 0.35:
                r = 10 * (1 - age / 0.35); a = int(230 * (1 - age / 0.35))
                d.ellipse([px - r, py - r, px + r, py + r], fill=(255, 240, 160, a))
        C.put(im, s, cx, cy)
    # --- +10 and the NICE sticker with stars
    if tl > 0:
        hk = seg(tl, 0.0, 0.3)
        hh = heart.resize((max(1, int(heart.width * back_out(hk))), max(1, int(heart.height * back_out(hk)))), Image.LANCZOS)
        C.put(im, hh, CX + 70, C.COUNTER_TOP - 250 - 30 * tl)
        text_pop(im, "+10", CX + 70, C.COUNTER_TOP - 10, 46, tl, (255, 220, 70), (120, 60, 10))
        sk = back_out(min(1, tl / 0.3))
        s = sticker.resize((max(1, int(sticker.width * sk)), max(1, int(sticker.height * sk))), Image.LANCZOS)
        C.put(im, s, CX, PRAISE_Y)
        if tl > 0.15: C.text(im, "NICE!", CX, PRAISE_Y - 4, 36, stroke=4, sfill=(70, 30, 120))
        for i, dx in enumerate((-50, 0, 50)):
            st = seg(tl, 0.2 + i * 0.1, 0.45 + i * 0.1)
            if st > 0:
                w = int((36 if i != 1 else 46) * back_out(st))
                C.put(im, C.fit(star, w=max(4, w)), CX + dx, PRAISE_Y + 34 + (6 if i == 1 else 0))
    return im.convert("RGB")

def main():
    out_dir = sys.argv[1]; os.makedirs(out_dir, exist_ok=True)
    n = int(DUR * FPS)
    for k in range(n):
        frame(k / FPS).save(os.path.join(out_dir, f"f{k:04d}.png"))
    mp4 = os.path.join(C.OUT, "V2-CookShow.mp4")
    subprocess.run(["ffmpeg", "-y", "-v", "error", "-framerate", str(FPS), "-i", os.path.join(out_dir, "f%04d.png"),
                    "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "18", "-preset", "slow", mp4], check=True)
    print("  ", os.path.relpath(mp4, C.ROOT), n, "frames")

if __name__ == "__main__":
    main()
