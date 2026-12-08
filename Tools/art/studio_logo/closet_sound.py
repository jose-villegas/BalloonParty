"""Makes the logo's sound, a closet's door opening, timed to the window opening in logo.html.

The recording is "Closet Door Open; Near" by Shamewap on Freesound (https://freesound.org/s/389675/, CC0), its
high-quality preview kept as sound/source/. In it a hand works the knob from 1.31 s, the latch lets go at 1.609 s
and the door creaks open until about 2.9 s. The window starts opening at T.scene (650 ms), so the latch is put just
before, at 640 ms, the knob turning while the storefront builds, and the creak runs on as the view settles.

    python -P closet_sound.py      # sound/source/*.mp3 -> sound/closet.wav, the whole intro's length from its start

Needs ffmpeg to decode the MP3.
"""
import subprocess
from pathlib import Path

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt

HERE = Path(__file__).resolve().parent
SOURCE = HERE / "sound" / "source" / "389675__shamewap__closet-door-open-near.mp3"
OUT = HERE / "sound" / "closet.wav"

RATE = 48000
LENGTH = 4.2                  # s; the intro is 4.1 s, the video trims the rest
LATCH_IN_SOURCE = 1.609       # s, the latch letting go in the recording
LATCH_AT = 0.640              # s into the intro, just before the window opens
CUT_IN = 1.15                 # s into the recording, before the hand reaches the knob
FADE_IN = 0.1
FADE_OUT = 0.15
PEAK = 0.7                    # loudest sample, below full scale


def decode(path):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", str(path), "-f", "f32le", "-ac", "2", "-ar", str(RATE), "-"],
                         check=True, capture_output=True).stdout
    return np.frombuffer(raw, dtype=np.float32).reshape(-1, 2).astype(np.float64)


def main():
    door = decode(SOURCE)[int(CUT_IN * RATE):]
    # The room's rumble under the door is no part of it.
    door = sosfilt(butter(2, 60, btype="high", fs=RATE, output="sos"), door, axis=0)
    fade_in = int(FADE_IN * RATE)
    fade_out = int(FADE_OUT * RATE)
    door[:fade_in] *= np.linspace(0, 1, fade_in)[:, None]
    door[-fade_out:] *= np.linspace(1, 0, fade_out)[:, None]
    door *= PEAK / np.max(np.abs(door))

    track = np.zeros((int(LENGTH * RATE), 2))
    start = int(round((LATCH_AT - (LATCH_IN_SOURCE - CUT_IN)) * RATE))
    end = min(len(track), start + len(door))
    track[start:end] = door[: end - start]
    OUT.parent.mkdir(exist_ok=True)
    wavfile.write(OUT, RATE, (track * 32767).astype(np.int16))
    print(f"{OUT.relative_to(HERE)}: {LENGTH} s, the door from {start / RATE * 1000:.0f} to {end / RATE * 1000:.0f} ms")


if __name__ == "__main__":
    main()
