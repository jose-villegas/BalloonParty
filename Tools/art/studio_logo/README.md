# Studio logo

The studio's animated logo, 百元店 (bǎiyuándiàn): a capybara shopkeeper pops up behind a Venezuelan-style
storefront as it builds itself around him, fruit dropping onto its counter and bouncing to rest all the while, the shop's back doors behind him swing open onto a beach at sunset
whose palms swing in and settle while the sun sets and the sea keeps moving, the signs BǍI, YUÁN and DIÀN flip
round a syllable apart, 百, 元 and 店 dropping in to hang over the view with them as a girl's voice says each, he holds up a price tag of 100 as TODO A 100 drops in above him and a glint runs round his
glasses, and a macaw flies in and perches on the counter's ledge. It plays as the game opens, over the launch screen (`Game/StudioIntroView`), from a copy of the baked video at
`Assets/Art/StudioLogo/StudioLogo.mp4`.

Every element is a piece of its own, traced to an SVG, and `logo.html` animates them.

| Path | What it is |
|---|---|
| `pieces/*.png` | The pieces as images with transparent backgrounds, one element each (how they were made is below) |
| `svg/*.svg` | The pieces traced to vectors by `trace_pieces.py`; what `logo.html` draws |
| `refs/` | The reference images: the composed look (`composed_reference.jpg`), the sheet of elements (`sprite_sheet_reference.png`), and the capybara at twice size (`capybara_reference.png`) |
| `logo.html` | The animation: the scene, where each piece sits, and the timeline (`T`, in ms). `at(ms)` in the console holds it at one moment |
| `logo_standalone.html` | `logo.html` with every piece packed in, so it opens on its own anywhere. Built, not kept in git |
| `sound/logo.wav` | The logo's sound, placed by `logo_sound.py`: a cupboard door opening in three beats as the window does, and the shop's name said a syllable at a time with its signs |
| `sound/source/` | The recording and the voiced syllables the sound is made from (below) |
| `baked/studio_logo.mp4` | The logo baked by the intro package's `bake.js`: 1080×1920 at 60 fps (a phone held upright, the frame across it in the middle of the black page) with the sound, the intro's 3 s. Its frames, `baked/frames/`, are not kept in git |

```bash
BAKE=$(ls -d ../../../Library/PackageCache/com.sharedkit.introvideo@*)/Tools~/bake.js   # the intro package's
python -P close_shoulder.py      # pieces/capybara_body_open.png -> pieces/capybara_body.png
python -P make_hand.py           # refs/capybara_reference.png  -> pieces/capybara_hand.png
python -P split_palms.py         # pieces/window_scene_palms.png -> pieces/window_scene.png, palm_left.png, palm_right.png, sun.png
python -P split_counter.py       # pieces/counter_dian.png -> pieces/counter.png, counter_sign.png
python -P trace_pieces.py        # pieces/*.png -> svg/*.svg (or name pieces: trace_pieces.py capybara_hand)
node build_standalone.js         # logo.html + svg/ -> logo_standalone.html
python -P voice_syllables.py     # -> sound/source/voice_bai.mp3, voice_yuan.mp3, voice_dian.mp3 (over the network)
python -P logo_sound.py          # sound/source/*.mp3 -> sound/logo.wav
node $BAKE logo_standalone.html --out baked --name studio_logo --sound sound/logo.wav        # -> baked/frames/*.png, baked/studio_logo.mp4
node $BAKE logo_standalone.html --out baked --name studio_logo --sound sound/logo.wav --mux  # the frames already baked, with the sound again
```

The Python scripts need Pillow, NumPy, SciPy and vtracer (`pip install vtracer`). `-P` keeps Python
from importing modules out of the folder it runs in; `-I` would also hide the user's site packages,
where vtracer installs. To watch the animation, serve the folder (`python -m http.server`) and open
`logo.html`, or open `logo_standalone.html` directly. The bake is the intro package's (`com.sharedkit.introvideo`,
`Tools~/bake.js`): it needs Chrome (`CHROME` says where, if not in Program Files) and ffmpeg, drives Chrome
headless over its DevTools protocol with Node's own WebSocket, so it needs no packages, and holds the page at
each frame's time through `window.bake` in `logo.html` (at the video's width, without the Replay button), capturing
it.

## The pieces

The image generator drew each piece on its own, complete, on a transparent background with hard
edges, with the composed reference as its style guide and the element sheet for what each element is:

- `window_scene_palms`: the window's view only: an orange sunset sky, a low sun, a turquoise sea, pale sand and two palms.
- `characters`: 百 元 店 in cream with dark red-brown lettering and a thick brown outline. `split_characters.py`
  cuts its traced SVG into one per character (`characters_bai`, `characters_yuan`, `characters_dian`), each
  showing its own part of the drawing through its viewBox, so each can hang and swing on its own.
- `capybara_body`: the capybara facing right from head to feet, with glasses, the red-orange work shirt, white collar, blank badge, and the near hand resting on his belly; no tag arm.
- `left_column`, `right_column`, `top_beam`, `arch_frame`: the mint-green storefront's columns, the beam under the arch, and the arched roof frame, with bevels and worn wood grain.
- `top_sign`: the hanging arched sign reading TODO A 100, with the attachments it swings from.
- `left_sign`, `right_sign`: the vertical signs reading BǍI and YUÁN.
- `counter_dian`: the counter and shelf top reading DIÀN.
- `mango`: one ripe mango with its leaf.
- `pineapple`, `bananas`, `papaya` (cut in half), `coconut`, `passion_fruit` (one whole, one cut open), `guava` (one
  whole, one cut): the fruit on the counter's ledge, in the mango's style. `FRUIT` in `logo.html` heaps them, with
  mangoes and repeats (some flipped or turned), in overlapping lumps between the pillars' signs and either side of
  the macaw's perch, low under the shopkeeper's badge. One at a time, in a mixed-up order (`FRUIT_ORDER`), from when the counter comes in
  until the end, each fades in above its place, at a height of its own, falls to it and bounces as a ball does, every hop
  lower and shorter than the last (`FRUIT_DROP`); the first come slowly, and the pace picks up (`FRUIT_PACE`). Each casts a soft shadow on the ledge that
  gathers as it comes down, and the macaw casts one too: once it is over the counter its shadow falls on the ledge and the fruit under it, wide and faint while it
  is high, gathering under its talons as it lands (`BIRD_SHADOW`).
- `macaw_body`, `macaw_wing_near`, `macaw_wing_far`: the flying macaw without its wings, and each wing spread with a clean root to turn about.
- `macaw_perched`: the macaw perched with its wings folded.

Some pieces are made from others here:

- `close_shoulder.py` closes the sleeve opening the generated body has on its right shoulder. It cuts the
  stub back to a rounded shoulder running into the body's side and outlines it again, so the tag arm can
  sit behind the body and come out from under it.
- `split_palms.py` takes the two palms and the sun out of the window's view, so the palms can swing and the sun
  can set: whatever the palms'
  dark outlines enclose is palm, with the grass at their feet, and the view behind them is filled again row
  by row from the sky, sea and sand either side, then widened past its painted edges by mirroring them, so
  it fills the storefront's opening. The sky behind the sun is filled again from the sky either side, mirrored
  across the sun's edge so its streaks run on, and the sun becomes a whole disc, its hidden part tiled from its
  own paint. The pieces keep where they were in the picture, which
  `logo.html` places them by.
- `split_counter.py` takes the DIÀN panel off the counter as a sign of its own (`counter_sign`), so it can flip
  in after the side signs, and leaves the counter's panel blank (`counter`): the band the letters stand in is
  filled from the grain of the same rows to either side of it, feathered at its edges.
- `make_hand.py` cuts the tag hand out of the reference: the hand seen from the palm with the thumb up in
  front of the tag, its cuff, and the tag. It trims the cut back to the cuff's edge, mirrors the cutout to
  the right-facing body, and sets "100" on the tag again so it reads the right way round.

The tag arm's sleeve is not a piece: `logo.html` draws it, sized to the cuff, as one rigid bent arm turning
about the shoulder behind the body. Nor are the shop's back doors, which `logo.html` draws in the storefront's wood
(green stiles, cream panels with their corners cut in, the dark outline) and shades dark, being inside, behind him;
the window shows only the gap between them as they open. Nor is the glint on the glasses: a short stroke that runs
once round each frame's rim, the near lens and then the far one, as the tag reaches the top of its lift. Nor is
the thatch under the arch: dried palm, as a palapa's roof, in courses of overlapping leaf blades (`THATCH`), cut to
the roof's outline, behind the arch and the signs; the lowest course ends on the beam's top edge, so only its leaf
tips hang down over the beam, some past it into the window. The same thatch roofs the arch (`ROOF`): a mat laid
along its top, its upper edge in tufts and its leaves hanging over the top of the wood, which shows under them,
with the top sign hanging in front. Both spring in with the arch.

The sea moves, drawn by `logo.html` over the window's view and running on after the rest has settled.
Three bands of the painted sea, from the horizon to the shore, sway side to side, the nearer ones farther,
so the water has depth. Over them sit glints on the sun's path, twinkling speckles, small white crests
that come and go, and two lines of foam washing up the wet sand; each drifts with the band at its depth.
The sun's path runs down the water from the sun to the shore, a soft glow broken into ripples that shimmer
and widen towards the viewer.

The sun sets over the intro, from high in the sky to where it was painted, and the colours follow it: the sky
is tinted in colour alone (keeping the paint's light and streaks) as a sky over the sea goes through an afternoon:
deep blue paling to haze at the horizon, softer with cream low down, blue-grey over peach and gold, then the
painted sunset. The sea takes the sky's colour the same way (deep blue under the high sun, gold and then the
sunset's orange near the horizon, its own turquoise nearer the shore), and its sparkle goes from white to warm.
`SKY`, `SEA_TINT` and `SPARKLE` in `logo.html` hold those colours.

The light is drawn again on a canvas over the whole page: the sun, its path, the glints and the speckles, as they
show through the window, with every shape standing in front of the view (palms, characters, shopkeeper and tag,
storefront, macaw) cut out of it in black as it stands that frame. Halved four times and laid back up (a mip
chain), it glows round the glints and the sun; the sun alone, each point averaging the light on its way to the sun,
makes shafts in the air that pass between those shapes, are broken by them, and run on past the storefront. The
shafts are worked out in floating point, their faint ends lifted, and the light is laid on as a haze of its own
colour (its brightest channel is how much it covers), so it shows over the pale wood and the black page as well
as the dark window. It stays near the logo: it is laid on through the logo's own shape as it stands that frame,
scaled up a little and blurred (`LIGHT.mask`), so it ends in a soft border a little larger than the logo, and it fades
out before the page's edges, so it never ends in a line, whatever the page's shape. It is slow (a fifth of a second a frame) because the logo is baked to frames rather than run live;
`LIGHT` in `logo.html` holds its settings.

## The sound

The window opens as the shop's back doors swing apart, so the sound is a cupboard door opening, in three
beats: "opening-cupboard.wav" by Mickael_Leroi on Freesound ([402141](https://freesound.org/s/402141/), CC0, so it
needs no credit), its high-quality preview kept in `sound/source/`. Its magnet catch lets go with a click, the door
creaks open, and it bumps. `logo_sound.py` puts the click at 640 ms, just before the doors start to open at 650,
and the bump at 943 ms, as they reach the wall (`DOORS.swing` in `logo.html`); the creak between is sped up (1.5 times, keeping its
pitch) to fit, the hits keeping their own speed. It cuts the room's rumble and fades the cut in and out. The file
runs from the intro's start, so it plays alongside the frames as it is. Needs ffmpeg to decode the MP3s and speed up
the creak.

Over it, a girl's voice says the shop's name a syllable at a time, bǎi, yuán, diàn, each beginning a little after its
sign starts to turn and its character drops: at 1130, 1530 and 1930 ms (`SYLLABLE_AT`; the signs turn from 950 ms,
400 ms apart). `voice_syllables.py` voices each character alone, so each keeps its tone, with Microsoft's Xiaoyi
(zh-CN-XiaoyiNeural, a young woman's cartoon voice) raised 25 Hz to sound younger, through edge-tts
(`pip install edge-tts`), which asks Edge's read-aloud service; the clips are kept in `sound/source/`. That service
is not licensed for a shipped game, so a release needs the three clips again from Azure Speech under a licence, or
recorded, saved over the same files.
