"""Soft order-served sound (user 2026-12-05: the serve sound "is bombing my ears, use a soothing one").
Same iKame chime as before (ArtSource/Audio/iKameRef/serve_raw.wav, Screwdom 3D) made warm and gentle: pitched an
octave down (warm bell), the bright top rolled off, the hard attack eased in, a longer soft tail, and the level dropped a lot. NEW file:
Assets/GrillSort/Audio/SFX/serve_soft.ogg (serve.ogg is kept).
"""
import os
import subprocess

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "ArtSource", "Audio", "iKameRef", "serve_raw.wav")
OUT = os.path.join(ROOT, "Assets", "GrillSort", "Audio", "SFX", "serve_soft.ogg")

FILTER = ",".join([
    "asetrate=22050", "aresample=44100",  # one octave down and half speed: the tinkly 5.9 kHz chime becomes a warm bell
    "lowpass=f=3500",                # no sharp top end
    "highpass=f=200",                # no thump
    "afade=t=in:st=0:d=0.02",        # rounded attack
    "aecho=0.8:0.45:70|130:0.22|0.12",  # a little warmth / room
    "afade=t=out:st=0.9:d=0.5",
    "volume=-3dB",                   # peak about -14 dB (the old one peaked at -4 dB)
])


def main():
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", SRC, "-af", FILTER, "-ar", "44100", "-ac", "1",
                    "-c:a", "libvorbis", "-q:a", "5", OUT], check=True)
    print("wrote", OUT)


if __name__ == "__main__":
    main()
