"""Synthesizes the logo's sound, a closet's doors opening, timed to the window opening in logo.html.

The window opens from the middle outward like a pair of doors: from T.scene (650 ms) it widens by the cubic ease-in
of easeInOut until it is fully open at about 943 ms, still speeding up. So the catch clicks just before it moves,
each door's hinge creaks with its speed (the slip rate, which is the creak's pitch, rising with it), the doors swish
the air, and they bump against their stops as the window reaches its width, with a little rattle after.

    python -P closet_sound.py      # -> sound/closet.wav, the whole intro's length from its start

Every part is made from numbers alone (pulses and noise rung through resonators tuned like wood and a brass
hinge), seeded, so it comes out the same each time.
"""
from pathlib import Path

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, lfilter, sosfilt

HERE = Path(__file__).resolve().parent
OUT = HERE / "sound" / "closet.wav"

RATE = 48000
LENGTH = 4.2                  # s; the intro is 4.1 s, the video trims the rest
OPEN_START = 0.650            # T.scene
OPEN_SPAN = 0.650             # the window's opening segment
OPEN_FULL = 0.451             # the share of that segment by which the window is fully open (4u³ = 330 / 900)
CATCH_AT = OPEN_START - 0.012
PEAK = 0.7                    # loudest sample, below full scale

rng = np.random.default_rng(100)


def seconds(t):
    return int(round(t * RATE))


def resonate(x, modes):
    """Rings x through two-pole resonators, one per (frequency, bandwidth, gain)."""
    out = np.zeros_like(x)
    for freq, width, gain in modes:
        r = np.exp(-np.pi * width / RATE)
        w = 2 * np.pi * freq / RATE
        out += gain * lfilter([1 - r], [1, -2 * r * np.cos(w), r * r], x)
    return out


def knock(length, modes, decay):
    """A struck piece of wood: a short soft burst rung through its modes, dying away."""
    n = seconds(length)
    t = np.arange(n) / RATE
    burst = rng.standard_normal(n) * np.exp(-t / 0.0015)
    return resonate(burst, modes) * np.exp(-t / decay)


def door_speed(t):
    """How fast the doors swing (0 to 1) at time t, from the window's opening ease."""
    u = np.clip((t - OPEN_START) / OPEN_SPAN, 0, OPEN_FULL)
    speed = 12 * u * u
    speed[(t < OPEN_START) | (u >= OPEN_FULL)] = 0
    return speed / (12 * OPEN_FULL * OPEN_FULL)


def creak(t, low, high, modes, lag):
    """A hinge's stick and slip: a pulse each time it lets go, faster the faster the door swings."""
    speed = door_speed(t - lag)
    rate = (low + (high - low) * speed) * (1 + 0.06 * rng.standard_normal(t.size))
    phase = np.cumsum(rate / RATE)
    pulses = np.diff(np.floor(phase), prepend=0.0)
    pulses *= 0.6 + 0.4 * rng.random(t.size)
    # It grabs and lets go unevenly: the creak swells and catches rather than running steady.
    grip = np.convolve(rng.random(t.size), np.ones(seconds(0.02)) / seconds(0.02), mode="same")
    envelope = np.sqrt(speed) * (0.55 + 0.9 * grip)
    return resonate(pulses * envelope, modes)


def swish(t):
    """The air the doors push aside: low noise swelling with their speed."""
    sos = butter(2, [120, 900], btype="band", fs=RATE, output="sos")
    return sosfilt(sos, rng.standard_normal(t.size)) * door_speed(t) ** 1.5


def room(x):
    """A small room's reverb: the sound convolved with a short decaying noise tail."""
    n = seconds(0.22)
    tail = rng.standard_normal(n) * np.exp(-np.arange(n) / RATE / 0.05)
    tail = sosfilt(butter(1, 2500, fs=RATE, output="sos"), tail)
    wet = np.convolve(x, tail)[: x.size]
    return x + 0.12 * wet / np.max(np.abs(tail))


def place(track, sound, at, gain):
    start = seconds(at)
    end = min(track.size, start + sound.size)
    track[start:end] += gain * sound[: end - start]


def main():
    n = seconds(LENGTH)
    t = np.arange(n) / RATE
    left = np.zeros(n)
    right = np.zeros(n)

    # The catch: a small brass click and the door's wood knocking with it, twice as it lets go.
    click = knock(0.05, [(3400, 500, 1.0), (5200, 700, 0.6)], 0.006)
    catch = 0.8 * knock(0.12, [(420, 60, 1.0), (980, 120, 0.5), (1900, 260, 0.25)], 0.03)
    catch[: click.size] += click
    for at, gain in ((CATCH_AT, 1.0), (CATCH_AT + 0.016, 0.6)):
        place(left, catch, at, 0.7 * gain)
        place(right, catch, at, 0.6 * gain)

    # Each door's hinge creaks to its own pitch, the right a touch behind the left.
    hinge_left = [(820, 90, 1.0), (1640, 140, 0.55), (2500, 220, 0.35), (3900, 380, 0.2)]
    hinge_right = [(910, 90, 1.0), (1760, 140, 0.5), (2700, 220, 0.35), (4100, 380, 0.2)]
    creak_left = creak(t, 38, 150, hinge_left, 0.0)
    creak_right = creak(t, 44, 170, hinge_right, 0.012)
    left += 2.0 * creak_left + 0.8 * creak_right
    right += 0.8 * creak_left + 2.0 * creak_right

    air = swish(t)
    left += 0.25 * air
    right += 0.25 * air

    # The doors reach their stops: a soft wooden bump each, and the rattle of them settling.
    full = OPEN_START + OPEN_FULL * OPEN_SPAN
    bump = knock(0.4, [(110, 25, 1.0), (240, 40, 0.6), (530, 80, 0.3), (1150, 160, 0.12)], 0.09)
    place(left, bump, full, 0.3)
    place(right, bump, full + 0.008, 0.27)
    rattle = knock(0.08, [(640, 90, 1.0), (1400, 200, 0.4)], 0.012)
    for i, (at, gain) in enumerate(((0.07, 0.35), (0.12, 0.2), (0.155, 0.1))):
        place(left if i % 2 == 0 else right, rattle, full + at, gain)

    stereo = np.stack([room(left), room(right)], axis=1)
    stereo *= PEAK / np.max(np.abs(stereo))
    OUT.parent.mkdir(exist_ok=True)
    wavfile.write(OUT, RATE, (stereo * 32767).astype(np.int16))
    print(f"{OUT.relative_to(HERE)}: {LENGTH} s, door bump at {full * 1000:.0f} ms")


if __name__ == "__main__":
    main()
