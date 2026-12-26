"""Rebuild BalloonParty's original mono sound effects and seamless ambience.

Run with Python, numpy and scipy. Existing Unity import settings are left intact.
Each take has its own seed: adding a sound never changes the rest of the bank.
"""
import hashlib
import re
import uuid
from pathlib import Path

import numpy as np
from scipy import signal
from scipy.io import wavfile

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets/Audio/Foley"
RATE = 24000
C = 261.625565
TAU = np.pi * 2


def band(rng, n, lo, hi):
    sos = signal.butter(2, (lo, hi), btype="bandpass", fs=RATE, output="sos")
    x = signal.sosfilt(sos, rng.normal(size=n))
    return x / x.std()


class Take:
    def __init__(self, name, seconds):
        seed = int.from_bytes(hashlib.sha256(name.encode()).digest()[:8], "little")
        self.rng = np.random.default_rng(seed)
        self.x = np.zeros(round(RATE * seconds))

    def add(self, at, y):
        start = round(at * RATE)
        end = min(start + len(y), len(self.x))
        if end > start:
            self.x[start:end] += y[:end-start]

    def hit(self, hz, decay, gain=1, at=0, bend=0, attack=.002, glide=.014):
        t = np.arange(round(RATE * decay * 8)) / RATE
        phase = TAU * hz * (t + bend * glide * (1 - np.exp(-t/glide)))
        self.add(at, gain * np.sin(phase) * np.exp(-t/decay) * (1 - np.exp(-t/attack)))

    def brush(self, at, length, lo, hi, gain, peak=.24):
        n = round(length * RATE)
        u = np.arange(n) / n
        shape = (u/peak)**1.4 * ((1-u)/(1-peak))**(1.4/peak - 1.4)
        self.add(at, gain * band(self.rng, n, lo, hi) * shape)

    def wood(self, at, hz, gain, decay=.027):
        for ratio, amp in [(1, 1), (1.51, .42), (2.76, .25), (4.11, .13)]:
            self.hit(hz*ratio, decay/np.sqrt(ratio), gain*amp, at, .06)
        self.brush(at, .038, 440, 2900, gain*.125, .1)

    def skin(self, hz, gain=1, at=0):
        # A tension drop, then a short outward rush of air.
        self.hit(hz, .026, gain, at, self.rng.uniform(.85, 1.55), glide=.006)
        self.hit(hz*1.78, .012, gain*.42, at+.002, .63)
        self.brush(at, self.rng.uniform(.036, .064), 400, 2800, .15*gain, .115)

    def ring(self, hz, decay, gain=1, at=0, metal=False):
        modes = (1, 2.013, 3.91, 5.38) if metal else (1, 2, 3, 4)
        for ratio, amp in zip(modes, (1, .32, .135, .055)):
            self.hit(hz*ratio, decay/ratio**.55, amp*gain, at, attack=.004)

    def render(self, name, loop=False):
        x = self.x
        if loop:
            # Overlap a half-second handle with the beginning; the seam itself
            # then joins adjacent samples of the same recording.
            n = RATE // 2
            angle = np.linspace(0, np.pi/2, n)
            x[:n] = np.sin(angle)*x[:n] + np.cos(angle)*x[-n:]
            x = x[:-n]
            x *= min(.11 / x.std(), .62 / abs(x).max())
        else:
            x = signal.sosfilt(signal.butter(3, 4600, fs=RATE, output="sos"), x)
            x[:24] *= np.linspace(0, 1, 24)
            x[-720:] *= np.linspace(1, 0, 720)**2
            x *= min(.52 / abs(x).max(), .14 / np.sqrt(np.mean(x[:2400]**2)))
        path = OUT / (name + ".wav")
        wavfile.write(path, RATE, np.rint(x * 32767).astype("<i2"))
        meta = path.with_suffix(".wav.meta")
        if not meta.exists():
            template = (OUT.parent / "Gameplay/lucky-wrap.wav.meta").read_text()
            guid = uuid.uuid5(uuid.NAMESPACE_URL, "balloonparty:foley/" + name).hex
            meta.write_text(re.sub(r"guid: \w+", "guid: " + guid, template), newline="\n")


def effect(key, name):
    a = Take(name, 1.6)
    r = a.rng.uniform
    j = r(.925, 1.075)
    if key in ("latex", "canvas", "hide", "ceramic", "prism"):
        hz, depth = {"latex": (245, 0), "canvas": (176, 1), "hide": (134, 2),
                     "ceramic": (117, 3), "prism": (286, 4)}[key]
        # A short pressure drop and a much less periodic flutter of torn rubber.
        # These takes play on their own throughout long cascades.
        a.hit(hz*j*.73, .011, .91, bend=r(1.3, 2.2), glide=.0038, attack=.0013)
        a.brush(0, r(.035, .053), 180, 950, .35, .14)
        a.brush(.002, r(.046, .075), 540, 2580, .118, .145)
        for _ in range(4):
            a.brush(r(.003, .03), r(.008, .022), 450, r(1250, 3300), r(.035, .105))
        if depth in (1, 2):
            a.wood(.009, (330 - depth*50)*j, .42, .019)
            a.brush(.004, .092, 500, 2200, .11)
        if depth == 3:
            a.wood(.005, 465*j, .59, .018)
            a.brush(.009, .067, 780, 3300, .11)
        if depth == 4:
            a.brush(.01, .083, 900, 3600, .084)
    elif key in ("resonance", "shell", "chink", "glint"):
        # The opening hit carries a muted, tuned body under the snap.
        decay = {"resonance": .031, "shell": .039, "chink": .045, "glint": .033}[key]
        a.hit(C/2, decay, .85, .004, .14, attack=.005)
        a.hit(C, decay*.68, .47, .006, -.06)
        a.brush(.002, .085, 170, 920, .145, .22)
        if key in ("chink", "glint"):
            a.hit(C*1.5, .021, .24, .011)
            a.brush(.008, .067, 880, 2300, .061)
        if key == "shell":
            a.wood(.009, 196, .36, .019)
    elif key in ("rubber", "leather", "cork", "cap"):
        hz = {"rubber": 227, "leather": 170, "cork": 140, "cap": 291}[key]*j
        a.hit(hz, .029, bend=.75, glide=.009)
        a.wood(.002, hz*1.6, .35)
        if key == "cap":
            a.hit(hz*1.45, .026, .56, .023, -.6)
    elif key in ("lead", "enamel", "brass", "glass", "latch"):
        hz = {"lead": 133, "enamel": 348, "brass": 523, "glass": 784, "latch": 227}[key]
        a.wood(0, 210*j, .82)
        a.ring(hz, .035 if key == "lead" else .067, .53, .003, True)
        a.hit(hz*2.39*j, .021, .24, .004)
        if key == "latch":
            a.wood(.053, 357, .52)
    elif key in ("rail", "pencil", "load", "press"):
        a.wood(0, {"rail": 299, "pencil": 366, "load": 227, "press": 435}[key]*j, 1)
        if key == "load":
            a.brush(.008, .16, 390, 2300, .13, .48)
            a.wood(.127, 364*j, .78)
        if key == "pencil":
            a.wood(.069, 316*j, .45)
            a.wood(.113, 292*j, .22)
        if key == "rail":
            a.hit(151*j, .037, .59, bend=.41)
    elif key in ("puff", "blast", "detonate"):
        size = {"puff": 1, "blast": 2, "detonate": 3}[key]
        a.hit(129/size**.55, .045*size, 1, bend=1.48)
        a.hit(220/size**.45, .035*size, .59, .004, .87)
        a.brush(0, .165*size, 125, 1630, .29, .09)
        a.brush(.01, .16*size**1.8, 54, 411, .21, .22)
        if size == 1:
            a.wood(.004, 303*j, .42)
        else:
            for _ in range(10*size):
                a.wood(r(.04, .16*size), r(120, 640), r(.03, .14))
        if key == "detonate":
            # The pressure wave needs a second edge above the phone speaker's bass rolloff.
            a.wood(.008, 315, .61, .043)
            a.brush(.068, .27, 290, 1900, .22, .1)
            a.hit(177, .104, .7, .084, .94, glide=.026)
    elif key in ("stroke", "felt", "rip", "static", "paint"):
        a.brush(0, .142, 380, 2400, .24)
        if key == "paint":
            for _ in range(12):
                a.hit(r(218, 711), .019, r(.1, .56), r(0, .118), -.55)
        elif key == "static":
            for _ in range(14):
                a.brush(r(.001, .152), r(.01, .036), 540, 4200, r(.06, .23))
            a.hit(C/2, .073, .68, bend=3.3, glide=.006)
        elif key == "felt":
            a.hit(149*j, .038, .9, bend=.45)
        else:
            for i in range(10):
                a.brush(i*.01, .019, 850, 3300, r(.04, .19))
            a.hit(400*j, .032, .37, bend=-.45 if key == "stroke" else .9)
    elif key in ("lift", "fall", "gust", "inhale", "turn", "lance", "beam", "spent"):
        length = {"lift": .85, "fall": .78, "gust": 1.41, "inhale": .65, "turn": .36,
                  "lance": .33, "beam": .23, "spent": .24}[key]
        up = key in ("lance", "lift", "inhale", "turn")
        a.brush(0, length, 110, 771, .22, .64 if up else .24)
        a.brush(.03, length*.84, 750, 2300, .073, .72 if up else .35)
        if key in ("lance", "beam", "spent"):
            a.hit(C, .074, .54, bend=-.58 if up else 2, glide=.07)
    elif key in ("pulse", "loss", "end"):
        a.hit(131, .068, bend=.43, attack=.005)
        a.hit(196 if key == "pulse" else 98, .086, .68, .132, .2, .01)
        if key == "end":
            a.wood(.023, 257, .46)
            a.ring(C/2, .23, .6, .21)
    elif key == "seed":
        # A small bundle of paper settles into the score bar. No pitched oscillator.
        a.brush(0, r(.064, .084), 130, 580, .49, .19)
        a.brush(.003, r(.071, .096), 490, 1970, .18, .28)
        for _ in range(9):
            a.brush(r(.008, .065), r(.009, .027), 740, r(1700, 3500), r(.018, .087))
    elif key in ("dew", "sight"):
        a.wood(0, 248*j, .93, .013)
        a.brush(.001, .039, 470, 2400, .19, .16)
        if key == "dew":
            a.hit(2*C, .022, .45, .004, -.48)
        else:
            a.ring(C, .069, .62, .006)
    elif key in ("shield", "charge", "crack"):
        # A spring clips into place, or snaps free on the last shield.
        release = key == "crack"
        a.brush(0, .058, 240, 1780, .28, .15)
        a.wood(.003, 347 if release else 213, .78, .012)
        a.brush(.007, .071, 790, 3100, .12)
        if not release:
            a.wood(.044, 363 if key == "charge" else 299, .48, .016)
            a.hit(151, .029, .58, .039, -.53)
    elif key == "tap":
        a.brush(0, .126, 145, 790, .38, .36)
        a.brush(.024, .106, 570, 1860, .15, .41)
    elif key == "streak":
        a.wood(0, C/2, .78, .048)
        a.hit(C, .063, .91, .004, -.32)
        a.ring(C*1.5, .114, .57, .058, True)
        a.brush(.006, .136, 650, 3100, .088, .4)
    elif key == "wave":
        # Soften the mallet attack so adjacent degrees blend into a single sweep.
        a.brush(0, .127, 560, 2180, .071, .35)
        for ratio, amp in [(1, 1), (2, .28), (3, .11)]:
            a.hit(C*ratio, .106, amp, attack=.018)
    elif key in ("clear", "complete", "level"):
        # A mechanical strike, a pocket of air, then the open resonators.
        landing = {"clear": .122, "complete": .088, "level": .185}[key]
        a.wood(0, 184, .79, .04)
        a.skin(141, .67)
        a.brush(.009, landing, 195, 1600, .112, .72)
        if key == "clear":
            for i, t in enumerate((.023, .063, .092)):
                a.wood(t, 290+i*71, .31, .018)
        if key == "complete":
            a.hit(C/2, .092, .86, .006, .68)
        a.ring(C, .27, .91, landing, key == "clear")
        a.ring(C*1.5, .232, .63, landing+.022)
        a.hit(C/2, .235, .74, landing, attack=.012)
        a.ring(C*2, .21, .46, landing+.081)
        if key == "level":
            a.ring(C*2.5, .213, .33, landing+.096)
            a.ring(C*3, .249, .23, landing+.164)
        for _ in range(23):
            at = landing + r(.015, .35)
            a.brush(at, r(.01, .034), 860, 3960, r(.015, .061))
    elif key in ("heart", "gold", "mirror", "silver", "foil"):
        hz, delay, decay = {
            "heart": (C, .108, .24), "gold": (C, .125, .235), "mirror": (C*2, .036, .125),
            "silver": (C*2, .044, .115), "foil": (C, .069, .131)
        }[key]
        if key in ("heart", "gold", "mirror"):
            a.skin(193, .9)
        a.ring(hz, decay, .78, .01, key in ("gold", "silver", "foil"))
        a.ring(hz*1.5, decay*.89, .54, delay)
        if key == "gold":
            a.wood(.014, 334, .67)
            a.ring(C*2, .194, .61, delay+.014, True)
            a.brush(.042, .18, 580, 2800, .1, .52)
        if key == "mirror":
            a.ring(hz*2, decay*.68, .35, 2*delay)
        if key in ("mirror", "silver", "foil"):
            for _ in range(15):
                a.brush(r(0, .135), .025, 1500, 3900, .051)
        if key == "heart":
            a.hit(C/2, .126, .78, .113, .32, .013)
    else:
        hz, decay = {
            "count": (C*2, .046),
            "bar": (C, .168), "fill": (C*2, .147)
        }[key]
        a.ring(hz, decay)
        a.wood(0, 380*j, .27)
        if key == "fill":
            a.ring(hz*2, decay*.65, .41, .042)
    # Keep a short fade beyond the last audible partial.
    end = np.flatnonzero(abs(a.x) > .003 * abs(a.x).max())[-1]
    a.x = a.x[:end + 840]
    a.render(name)


def surge(name):
    a = Take(name, 1.65)
    r = a.rng.uniform
    # Leave the initial attack to the explosion. The rim rises, then folds
    # back into the crater with a thinner, broken trail of bubbles.
    crest = r(.27, .39)
    a.brush(.04, 1.18, 115, r(420, 580), .75, .24)
    a.brush(.12, 1.24, 315, 1290, .54, crest)
    a.brush(crest, 1.21, 850, 3300, .18, .29)
    for _ in range(32):
        a.brush(r(.22, 1.12), r(.06, .31), 640, r(1350, 3600), r(.04, .16))
    for _ in range(155):
        at = r(crest, 1.47)
        a.hit(r(350, 1760), r(.006, .025), r(.12, .68)*(1.5-at), at, -.34)
    a.render(name)


def rustle(name):
    a = Take(name, 1.05)
    r = a.rng.uniform
    # A gust flattens the grass, then the stalks spring back in smaller clumps.
    bend = r(.12, .19)
    a.brush(.025, .67, 225, 870, .44, .24)
    a.brush(.055, .72, 730, 2750, .54, .32)
    for at, level in [(bend, 1), (bend + r(.24, .33), .48)]:
        for _ in range(38):
            start = at + r(-.06, .23)
            a.brush(start, r(.025, .15), r(900, 1460), r(2450, 4300), r(.11, .38)*level)
            a.brush(start, r(.015, .048), 400, r(620, 1290), .22*level)
    a.render(name)


def squall(name):
    a = Take(name, 1.24)
    r = a.rng.uniform
    # A broad push of air under a softer, higher trailing edge.
    a.brush(.045, 1.08, 128, r(365, 485), .72, .21)
    a.brush(.085, .88, 335, r(780, 1080), .43, .2)
    a.brush(.17, 1.04, 690, r(1700, 2160), .19, .29)
    a.brush(.34, .82, 195, 660, .27, .32)
    a.render(name)


def ambience(scene, night):
    name = scene + ("-dusk" if night else "-day")
    duration = {"sky": 29, "meadow": 31, "water": 27, "paper": 23}[scene]
    a = Take(name, duration + .5)
    r = a.rng.uniform
    t = np.arange(len(a.x))/RATE
    if scene in ("water", "paper"):
        for lo, hi, gain in [(88, 330, .42), (320, 910, .23), (900, 2450, .083)]:
            cycle = .78 + .17*np.sin(t*r(.32, .77)) + .12*np.cos(t*r(.81, 1.46))
            a.x += gain * band(a.rng, len(t), lo, hi*(.78 if night else 1)) * cycle
    if scene == "sky":
        a.x += band(a.rng, len(t), 120, 330 if night else 395)
        a.x += .26 * band(a.rng, len(t), 390, 870 if night else 1300)
    elif scene == "water":
        # A steady current softens the wind's swells. Only gameplay breaks the surface.
        a.x *= .38
        a.x += .29 * band(a.rng, len(t), 195, 510 if night else 690)
        for _ in range(48 if night else 78):
            at = r(0, duration)
            a.brush(at, r(.12, .48), 530, r(1050, 2180), .067, .41)
            for _ in range(7):
                a.hit(r(420, 1180), r(.005, .017), r(.05, .22), at+r(0, .32), -.29)
    elif scene == "meadow":
        # Still air between distant calls. Only an impact moves grass close to the ear.
        a.x += .19 * band(a.rng, len(t), 145, 385 if night else 475)
        a.x += .04 * band(a.rng, len(t), 550, 1080)
        for _ in range(9 if night else 4):
            at = r(0, duration)
            hz = r(2130, 2780) if night else r(1270, 2150)
            for i in range(5 if night else 2):
                a.hit(hz, .027 if night else .055, .23, at+i*(.07 if night else .18),
                      -.013 if night else r(-.4, .45), .012, .062)
    else:
        # A close, dry room with page edges lifting and faint graphite strokes.
        a.x *= .55
        for _ in range(13):
            at = r(0, duration)
            a.brush(at, r(.44, 1.1), 335, 1210, .26, .71)
            for _ in range(18):
                a.brush(at+r(.1, .81), r(.019, .13), 820, 2900, .084)
            if not night:
                a.wood(at+.88, r(271, 344), .33)
    a.render(name, True)


def sustained(key):
    a = Take(key, 6.5)
    t = np.arange(len(a.x))/RATE
    if key == "danger":
        for at in np.arange(.59, 6.5, 1.2):
            a.hit(116, .086, 1, at, .24, .009)
            a.hit(145, .063, .56, at+.19, .16, .008)
    else:
        lo, hi = {"wind": (120, 1100), "cruise": (312, 1560), "pierce": (546, 1830)}[key]
        a.x += band(a.rng, len(t), lo, hi) * (.8 + .17*np.sin(t*5))
        if key == "pierce":
            a.x += .55*np.sin(TAU*C*t + .32*np.sin(t*17))
    a.render(key, True)


TAKES = {
    "latex": 6, "canvas": 3, "hide": 3, "ceramic": 2, "prism": 3,
    "rubber": 3, "leather": 3, "cork": 3, "cap": 3, "rail": 4,
    "lead": 2, "enamel": 3, "brass": 3, "glass": 3, "pencil": 3,
    "load": 3, "puff": 3, "stroke": 3, "felt": 2, "seed": 3, "press": 2,
}
SINGLES = """resonance shell chink latch blast detonate rip static paint lift fall gust inhale turn lance beam spent
pulse loss end heart gold mirror silver foil clear complete level sight count glint shield
crack charge tap streak bar fill wave dew""".split()


if __name__ == "__main__":
    OUT.mkdir(exist_ok=True)
    for key, count in TAKES.items():
        for i in range(count):
            effect(key, f"{key}-{i+1}")
    for key in SINGLES:
        effect(key, key)
    for i in range(3):
        surge(f"surge-{i+1}")
        rustle(f"rustle-{i+1}")
        squall(f"squall-{i+1}")
    for scene in ("sky", "water", "meadow", "paper"):
        for night in (False, True):
            ambience(scene, night)
    for key in ("wind", "pierce", "cruise", "danger"):
        sustained(key)
