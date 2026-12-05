"""Performed praise lines (user 2026-12-05: "the voice has no feel; match Sort Streak's level, don't copy it").

What gives Sort Streak's praise its feel (measured on their Level 2 audio, Research/SortStreak/audio): the voice glides
about an octave up on the stressed vowel, a rising bell run rings under and after the word, and everything sits in a
short reverb. Ours does the same things in its own way:
  1. Kokoro reads the word a little slow (local, free).
  2. Praat (parselmouth) re-sings it: a designed pitch curve per word (low start, big glide up on the stressed
     syllable, a small lift at the end), base pitch raised to a bright, friendly register; the stressed vowel stretched.
  3. A warm kalimba/marimba run (not a glockenspiel) climbs under the word, pentatonic, in one key; every combo step
     starts a step higher, so a streak sounds like it is climbing.
  4. A short soft room reverb.

  ~/.faceless-shorts/venv/Scripts/python.exe -I Tools/ArtPipeline/make_praise_voice_fx.py [voice]
Writes Assets/GrillSort/Audio/Voice/<voice>_fx/<word>.wav.
"""
import sys
from pathlib import Path
import numpy as np
from scipy.io import wavfile
from scipy.signal import fftconvolve, butter, sosfilt

ROOT = Path(__file__).resolve().parents[2]
KDIR = Path.home() / '.faceless-shorts' / 'kokoro'
VOICE = sys.argv[1] if len(sys.argv) > 1 else 'af_heart'
SR = 24000
rng = np.random.default_rng(7)

# Our own words (user 2026-12-05: "the words should be different", not Sort Streak's Nice / Great / Amazing /
# Unstoppable / Legendary). Two words per ladder step, used in turn so a streak never repeats itself. The order matches
# GameController.PraiseWords (step * 2 + alt). Fields: file name, spoken text, ladder step, stressed syllable centre (0..1).
WORD_LIST = [
    ('yummy', 'Yummy!', 0, .3),          ('tasty', 'Tasty!', 0, .3),
    ('juicy', 'Juicy!', 1, .3),          ('so_good', 'So good!', 1, .65),
    ('delicious', 'Delicious!', 2, .45), ('finger_licking', 'Finger licking!', 2, .2),
    ('sizzling', 'Sizzling!', 3, .25),   ('hot_stuff', 'Hot stuff!', 3, .7),
    ('smokin', 'Smokin!', 4, .3),        ('sensational', 'Sensational!', 4, .45),
    ('five_stars', 'Five stars!', 5, .7), ('spectacular', 'Spectacular!', 5, .45),
    ('on_fire', 'On fire!', 6, .65),     ('red_hot', 'Red hot!', 6, .65),
    ('grill_master', 'Grill master!', 7, .45), ('top_chef', 'Top chef!', 7, .7),
    ('good_luck', 'Good luck!', 2, .7),
]


def curve_for(step, c):
    """Performed contour: low start, a big glide up into the stressed syllable, a dip, a bright lift at the end.
    Higher ladder steps start higher and reach higher (the streak climbs)."""
    lo, peak = -1 + step * .5, 9 + step * .7
    pts = [(0, lo), (max(.02, c - .22), lo + 3), (c, peak), (min(.97, c + .2), peak - 4), (1, peak + 1)]
    return sorted({round(t, 3): v for t, v in pts}.items())


WORDS = [(n, t, st, curve_for(st, c), (max(0, c - .17), min(1, c + .17))) for n, t, st, c in WORD_LIST]
BASE_HZ = 180.0          # low start; peaks at +11..+15 st land at 340-430 Hz, the reference voice's top (~380-420)
PENTA = [0, 2, 4, 7, 9]  # major pentatonic; key of D (293.66 Hz)
KEY = 293.66


def kokoro(text):
    from kokoro_onnx import Kokoro
    global _k
    try: _k
    except NameError: _k = Kokoro(str(KDIR / 'kokoro-v1.0.onnx'), str(KDIR / 'voices-v1.0.bin'))
    x = np.asarray(_k.create(text, voice=VOICE, speed=.82, lang='en-us')[0], dtype=np.float64)
    idx = np.where(np.abs(x) > .01 * np.abs(x).max())[0]
    return x[max(0, idx[0] - 240): idx[-1] + 600]


def sing(x, curve, stress):
    import parselmouth
    from parselmouth.praat import call
    snd = parselmouth.Sound(x, SR)
    man = call(snd, 'To Manipulation', .01, 120, 500)
    dur = snd.get_total_duration()
    pt = call(man, 'Extract pitch tier')
    call(pt, 'Remove points between', 0, dur)
    for t, st in curve:
        call(pt, 'Add point', max(.001, min(dur - .001, t * dur)), BASE_HZ * 2 ** (st / 12))
    call([pt, man], 'Replace pitch tier')
    dt = call(man, 'Extract duration tier')
    a, b = stress[0] * dur, stress[1] * dur
    for t, k in [(a - .02, 1.0), (a, 1.35), (b, 1.35), (b + .02, 1.0)]:
        call(dt, 'Add point', max(0, t), k)
    call([dt, man], 'Replace duration tier')
    out = call(man, 'Get resynthesis (overlap-add)')
    return out.values[0].astype(np.float64)


def kalimba(freq, dur=1.1):
    t = np.arange(int(dur * SR)) / SR
    # warm tine: fundamental + soft inharmonic partials, quick attack, long gentle decay
    y = (np.sin(2 * np.pi * freq * t) + .32 * np.sin(2 * np.pi * freq * 2.76 * t) * np.exp(-t * 9)
         + .12 * np.sin(2 * np.pi * freq * 5.4 * t) * np.exp(-t * 18))
    env = np.minimum(1, t / .004) * np.exp(-t * 4.2)
    return y * env


def run(step, length):
    """4 rising notes; each ladder step starts one pentatonic step higher."""
    out = np.zeros(length)
    for i in range(4):
        n = step + i * 2
        f = KEY * 2 ** ((12 * (n // 5) + PENTA[n % 5]) / 12)
        s = int((.03 + i * .075) * SR)
        k = kalimba(f) * (.9 - .12 * i)
        e = min(length, s + len(k)); out[s:e] += k[:e - s]
    return out


def reverb(x, secs=.7, wet=.2):
    n = int(secs * SR); t = np.arange(n) / SR
    ir = rng.standard_normal(n) * np.exp(-t * 6.5)
    ir = sosfilt(butter(2, 4500, 'low', fs=SR, output='sos'), ir); ir[0] = 0
    w = fftconvolve(x, ir)[:len(x)]
    return x + wet * w / (np.abs(w).max() + 1e-9) * np.abs(x).max()


def main():
    out = ROOT / 'Assets' / 'GrillSort' / 'Audio' / 'Voice' / (VOICE + '_fx')
    out.mkdir(parents=True, exist_ok=True)
    for name, text, step, curve, stress in WORDS:
        v = sing(kokoro(text), curve, stress)
        v /= np.abs(v).max()
        L = len(v) + int(1.0 * SR)
        mix = np.zeros(L)
        lead = int(.04 * SR)
        mix[lead:lead + len(v)] += v
        mix += .2 * run(step, L)
        mix = reverb(mix)
        f = int(.25 * SR); mix[-f:] *= np.linspace(1, 0, f)
        mix *= 10 ** (-3 / 20) / np.abs(mix).max()
        wavfile.write(out / f'{name}.wav', SR, (mix * 32767).astype(np.int16))
        print(name, f'{L / SR:.2f}s')


if __name__ == '__main__':
    main()
