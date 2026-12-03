"""App icon + game name (2026-12-01): ArtSource/Icon/icon_sss_1_sorted_fan.png with the "Sizzle Streak Sort" wordmark
(ArtSource/Logo/logo_sss_v1_raw.png, Figma) in a band at the bottom, like the text icons of the 1M+ puzzle games.
The wordmark can be recoloured (same letter shapes): each line gets a colour that contrasts with what is behind it.
New files only.
Run:  python -I Tools/ArtPipeline/compose_icon_title.py <palette> <width_frac> <bottom_px> <out.png>
      python -I Tools/ArtPipeline/compose_icon_title.py --logo <palette> <out.png>      (recoloured wordmark alone)"""
import sys
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage

ART = "ArtSource/Icon/icon_sss_1_sorted_fan.png"
LOGO = "ArtSource/Logo/logo_sss_v1_raw.png"

# palette: (top line light -> dark, "Sort" light -> dark); None = keep the original colours
PALETTES = {
    "original": None,
    "cream_orange": (((255, 255, 252), (255, 232, 178)), ((255, 222, 60), (255, 112, 24))),
    "cyan_orange": (((190, 250, 255), (30, 196, 245)), ((255, 214, 50), (255, 96, 28))),
    "white_red": (((255, 255, 255), (232, 240, 255)), ((255, 92, 70), (214, 24, 40))),
    "yellow_cyan": (((255, 240, 90), (255, 176, 20)), ((150, 248, 255), (10, 170, 230))),
}


def recolor(lg, palette):
    if palette is None:
        return lg
    rgb = np.array(lg.convert("RGB"), np.float32)
    hsv = np.array(lg.convert("RGB").convert("HSV"), np.float32) / 255
    a = np.array(lg.getchannel("A"))
    inside = (a > 200) & (hsv[..., 2] > .42)                 # letter fills + white stroke (the navy outline splits them)
    lab, n = ndimage.label(inside)
    H, W = a.shape
    out = rgb.copy()
    comps = ndimage.find_objects(lab)
    for i, sl in enumerate(comps, 1):
        if sl is None:
            continue
        m = lab[sl] == i
        if m.sum() < 400:
            continue
        ys, xs = sl
        if xs.stop - xs.start > .6 * W:
            continue                                         # the outer white stroke ring (+ the flame on the "i", which touches it): keep
        cy = (ys.start + ys.stop) / 2
        top = cy < H * .43
        c0, c1 = (np.array(c, np.float32) for c in (palette[0] if top else palette[1]))
        yy = np.arange(ys.start, ys.stop, dtype=np.float32)[:, None]
        t = np.clip((yy - ys.start) / max(1, ys.stop - ys.start), 0, 1)
        base = c0 * (1 - t[..., None]) + c1 * t[..., None]   # vertical gradient per letter
        h = hsv[sl]
        v = h[..., 2] / max(1e-3, np.percentile(h[..., 2][m], 90))
        shade = np.clip(v, .45, 1.05)[..., None]
        glint = np.clip((.45 - h[..., 1]) / .3, 0, 1)[..., None]      # keep the white shine spots
        new = np.clip(base * shade, 0, 255) * (1 - glint) + rgb[sl] * glint
        o = out[sl]
        o[m] = new[m]
        out[sl] = o
    res = Image.fromarray(out.astype(np.uint8), "RGB").convert("RGBA")
    res.putalpha(lg.getchannel("A"))
    return res


def clean_logo(palette="original"):
    lg = Image.open(LOGO).convert("RGBA")
    a = np.array(lg.getchannel("A"), np.float32)
    a = np.clip((a - 150) / (235 - 150), 0, 1) * 255     # drop the soft white haze outside the white stroke, keep a clean edge
    lg.putalpha(Image.fromarray(a.astype(np.uint8)))
    lg = recolor(lg, PALETTES[palette])
    return lg.crop(lg.getbbox())


def compose(palette="original", width_frac=.8, bottom=30, out="ArtSource/Icon/icon_sss_1c_sorted_fan_title_small.png"):
    art = Image.open(ART).convert("RGBA")
    W, H = art.size
    lg = clean_logo(palette)
    w = int(W * width_frac); h = int(lg.height * w / lg.width)
    lg = lg.resize((w, h), Image.LANCZOS)
    x = (W - w) // 2; y = H - bottom - h
    # soft dark shadow under the title so it lifts off the busy art
    sa = Image.new("L", art.size, 0); sa.paste(lg.getchannel("A"), (x, y + 14))
    sa = sa.filter(ImageFilter.GaussianBlur(14)).point(lambda v: int(v * .55))
    sh = Image.new("RGBA", art.size, (20, 10, 40, 0)); sh.putalpha(sa)
    out_img = Image.alpha_composite(art, sh)
    out_img.alpha_composite(lg, (x, y))
    out_img.convert("RGB").save(out)
    print("wrote", out, "title", w, "x", h)


if __name__ == "__main__":
    a = sys.argv[1:]
    if a and a[0] == "--logo":
        clean_logo(a[1]).save(a[2]); print("wrote", a[2])
    else:
        compose(a[0] if a else "original", float(a[1]) if len(a) > 1 else .8, int(a[2]) if len(a) > 2 else 30,
                a[3] if len(a) > 3 else "ArtSource/Icon/icon_sss_1c_sorted_fan_title_small.png")
