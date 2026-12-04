"""Loading-screen logo v2 for "Sizzle Streak Sort" (user 2026-12-04: "make a good one ... look at the references, use
colour psychology"). Built from ~35 store-trailer end-card logos of top food / puzzle games (Research/Logos/, ends_*.jpg):
chunky rounded bouncy letters, warm yellow->orange faces, a thick maroon-brown outline + white sticker rim, a big hero
line over a small second word on a ribbon, one food cue (skewers). Warm faces pop on the blue sky (complementary
colours); red + yellow are the appetite colours. The old cyan "Sort" sank into the sky.
Source: ArtSource/Logo/logo_sss_v2_warm.png (Figma, transparent). Out: Assets/GrillSort/Art/Loading/logo_sss_v2.png
Run: python -I Tools/ArtPipeline/make_logo_v2.py   (from the project root)"""
from PIL import Image
im = Image.open("ArtSource/Logo/logo_sss_v2_warm.png").convert("RGBA")
a = im.getchannel("A").point(lambda v: 0 if v < 24 else v)    # drop the faint halo
im.putalpha(a)
im = im.crop(im.getbbox())
pad = 6
out = Image.new("RGBA", (im.width + 2 * pad, im.height + 2 * pad), (0, 0, 0, 0)); out.alpha_composite(im, (pad, pad))
w = 960
out = out.resize((w, round(out.height * w / out.width)), Image.LANCZOS)
out.save("Assets/GrillSort/Art/Loading/logo_sss_v2.png", optimize=True)
print(out.size)
