"""Praise voice lines (user 2026-12-05: "like Sort Streak, a calm soothing voice says the words").

Kokoro-82M (Apache-2.0, local, free) through the faceless-shorts venv:
  ~/.faceless-shorts/venv/Scripts/python.exe -I Tools/ArtPipeline/make_praise_voice.py [voice] [speed]
Writes Assets/GrillSort/Audio/Voice/<voice>/<word>.wav (trimmed, short fades, peak -4 dB).
Sort Streak's voice (measured on `sort strek.mp4`): soft female, ~220-310 Hz, gentle rise. Closest Kokoro voices:
af_heart (warm, default) and af_nicole (soft, close).
"""
import os, sys
from pathlib import Path
import numpy as np
from scipy.io import wavfile

ROOT = Path(__file__).resolve().parents[2]
KDIR = Path.home() / '.faceless-shorts' / 'kokoro'
VOICE = sys.argv[1] if len(sys.argv) > 1 else 'af_heart'
SPEED = float(sys.argv[2]) if len(sys.argv) > 2 else 0.9
SR = 24000
# file name -> spoken text (the combo ladder in GameController.V2 PraiseWords, plus the Hard card line)
LINES = {
    'nice': 'Nice!', 'great': 'Great!', 'tasty': 'Tasty!', 'sizzling': 'Sizzling!', 'amazing': 'Amazing!',
    'delicious': 'Delicious!', 'unstoppable': 'Unstoppable!', 'legendary': 'Legendary!', 'good_luck': 'Good luck!',
}


def trim(x, thr=0.01):
    idx = np.where(np.abs(x) > thr * np.abs(x).max())[0]
    a = max(0, idx[0] - int(.015 * SR)); b = min(len(x), idx[-1] + int(.06 * SR))
    return x[a:b]


def main():
    from kokoro_onnx import Kokoro
    k = Kokoro(str(KDIR / 'kokoro-v1.0.onnx'), str(KDIR / 'voices-v1.0.bin'))
    out = ROOT / 'Assets' / 'GrillSort' / 'Audio' / 'Voice' / VOICE
    out.mkdir(parents=True, exist_ok=True)
    for name, text in LINES.items():
        x = np.asarray(k.create(text, voice=VOICE, speed=SPEED, lang='en-us')[0], dtype=np.float64)
        x = trim(x)
        f = int(.012 * SR); x[:f] *= np.linspace(0, 1, f); g = int(.05 * SR); x[-g:] *= np.linspace(1, 0, g)
        x *= 10 ** (-4 / 20) / max(1e-6, np.abs(x).max())
        wavfile.write(out / f'{name}.wav', SR, (x * 32767).astype(np.int16))
        print(name, f'{len(x) / SR:.2f}s')


if __name__ == '__main__':
    main()
