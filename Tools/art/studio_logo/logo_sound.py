"""Makes the logo's sound: a cupboard door opening in three beats, timed to the doors opening in logo.html, and the
shop's name said a syllable at a time as its signs turn.

The recording is "opening-cupboard.wav" by Mickael_Leroi on Freesound (https://freesound.org/s/402141/, CC0), its
high-quality preview kept as sound/source/. Its three beats: the magnet catch lets go with a click (loudest at
0.131 s), the door creaks open, and it bumps (from 0.5705 s). The shop's doors open from T.scene (650 ms) until
they reach the wall at 943 ms, so the click goes just before they move, at 640 ms, and the bump on 943; the creak
between is sped up, keeping its pitch, to fit. Both hits keep their own speed.

The syllables, bǎi, yuán and diàn (voice_syllables.py's clips), each start a little after their sign begins to turn
and their character drops (logo.html's T.signs, 950 ms, and T.syllable, 400 ms apart): at SYLLABLE_AT.

    python -P logo_sound.py      # sound/source/*.mp3 -> sound/logo.wav, the whole intro's length from its start

Needs ffmpeg, to decode the MP3s and speed up the creak.
"""
import subprocess
from pathlib import Path

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt

HERE = Path(__file__).resolve().parent
SOURCE = HERE / "sound" / "source" / "402141__mickael-leroi__opening-cupboard.mp3"
VOICE = [HERE / "sound" / "source" / f"voice_{name}.mp3" for name in ("bai", "yuan", "dian")]
OUT = HERE / "sound" / "logo.wav"

RATE = 48000
LENGTH = 3.1                  # s; the intro is 3 s, the video trims the rest
CLICK_IN_SOURCE = 0.131       # s, the catch letting go in the recording
CREAK_FROM = 0.16             # s, where the click has died and the creak takes over
BUMP_IN_SOURCE = 0.5705       # s, the door's bump
END_IN_SOURCE = 1.0           # s, after the bump has rung out
CLICK_AT = 0.640              # s into the intro, just before the window opens
BUMP_AT = 0.943               # s into the intro, the window fully open
JOIN = 0.004                  # s of crossfade at each join
FADE_IN = 0.03                # s; the recording starts on the room's noise
FADE_OUT = 0.2
PEAK = 0.7                    # loudest sample, below full scale
SYLLABLE_AT = [1.130, 1.530, 1.930]  # s into the intro, where each syllable's voice begins
VOICE_ONSET = 0.02            # loudness (of full scale) taken as the voice beginning in each clip
VOICE_PEAK = 0.6              # the loudest syllable's loudest sample


def ffmpeg(args, data=None):
    return subprocess.run(["ffmpeg", "-v", "error", *args], input=data, check=True, capture_output=True).stdout


def decode(path):
    raw = ffmpeg(["-i", str(path), "-f", "f32le", "-ac", "2", "-ar", str(RATE), "-"])
    return np.frombuffer(raw, dtype=np.float32).reshape(-1, 2).astype(np.float64)


def faster(x, tempo):
    """x played faster by tempo, at the same pitch (ffmpeg's atempo)."""
    raw = ffmpeg(["-f", "f32le", "-ac", "2", "-ar", str(RATE), "-i", "-", "-filter:a", f"atempo={tempo:.5f}",
                  "-f", "f32le", "-"], x.astype(np.float32).tobytes())
    return np.frombuffer(raw, dtype=np.float32).reshape(-1, 2).astype(np.float64)


def join(a, b):
    n = int(JOIN * RATE)
    ramp = np.linspace(0, 1, n)[:, None]
    return np.concatenate([a[:-n], a[-n:] * (1 - ramp) + b[:n] * ramp, b[n:]])


def syllables():
    """Each syllable's clip from where its voice begins, all scaled together so they keep their balance."""
    clips = []
    for path in VOICE:
        clip = decode(path)
        clips.append(clip[np.argmax(np.max(np.abs(clip), axis=1) > VOICE_ONSET):])
    loudest = max(np.max(np.abs(c)) for c in clips)
    return [c * VOICE_PEAK / loudest for c in clips]


def main():
    source = decode(SOURCE)
    at = lambda s: int(round(s * RATE))
    click = source[: at(CREAK_FROM)]
    creak = source[at(CREAK_FROM): at(BUMP_IN_SOURCE)]
    bump = source[at(BUMP_IN_SOURCE): at(END_IN_SOURCE)]
    # The creak fills what is left between the click and the bump once both keep their own timing.
    room = BUMP_AT - CLICK_AT - (CREAK_FROM - CLICK_IN_SOURCE)
    creak = faster(creak, (BUMP_IN_SOURCE - CREAK_FROM) / room)[: at(room) + at(JOIN)]
    door = join(join(click, creak), bump)
    door = sosfilt(butter(2, 60, btype="high", fs=RATE, output="sos"), door, axis=0)
    door[: at(FADE_IN)] *= np.linspace(0, 1, at(FADE_IN))[:, None]
    fade = at(FADE_OUT)
    door[-fade:] *= np.linspace(1, 0, fade)[:, None]
    door *= PEAK / np.max(np.abs(door))

    track = np.zeros((at(LENGTH), 2))
    start = at(CLICK_AT - CLICK_IN_SOURCE)
    track[start: start + len(door)] = door
    for when, clip in zip(SYLLABLE_AT, syllables()):
        begin = at(when)
        clip = clip[: len(track) - begin]
        track[begin: begin + len(clip)] += clip
    track = np.clip(track, -1, 1)
    OUT.parent.mkdir(exist_ok=True)
    wavfile.write(OUT, RATE, (track * 32767).astype(np.int16))
    print(f"{OUT.relative_to(HERE)}: {LENGTH} s, click at {CLICK_AT * 1000:.0f} ms, creak sped up "
          f"{(BUMP_IN_SOURCE - CREAK_FROM) / room:.2f}x, bump at {BUMP_AT * 1000:.0f} ms, syllables at "
          f"{', '.join(f'{s * 1000:.0f}' for s in SYLLABLE_AT)} ms")


if __name__ == "__main__":
    main()
