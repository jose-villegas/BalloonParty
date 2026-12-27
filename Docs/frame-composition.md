# How a frame is made

One frame of BalloonParty, layer by layer: the small textures worked out first, then what is drawn over what.

| The frame this page takes apart | The whole shot |
|---|---|
| <img src="frame/frame.jpg" width="300"> | <img src="frame/frame.webp" width="300"> |

Unity's 2D renderer (URP) draws every sprite unlit. The light is the game's own: small textures laid over the
board, filled in each frame and read by the shaders.

## 1. The fields

The game writes into these as things move, pop and light up. A shader looks up its own world position in them.

|  | Size | In this frame | Its alpha | Through the shot | Its alpha, through the shot |
|---|---|---|---|---|---|
| **Disturbance field** | 43 x 77 | <img src="frame/map-disturbance-field.jpg" width="150"> | <img src="frame/map-disturbance-field-alpha.jpg" width="150"> | <img src="frame/map-disturbance-field.webp" width="150"> | <img src="frame/map-disturbance-field-alpha.webp" width="150"> |
| **Light field** | 86 x 154 | <img src="frame/map-scene-light-field.jpg" width="150"> | <img src="frame/map-scene-light-field-alpha.jpg" width="150"> | <img src="frame/map-scene-light-field.webp" width="150"> | <img src="frame/map-scene-light-field-alpha.webp" width="150"> |
| **Light colour** | 43 x 77 | <img src="frame/map-scene-light-colour.jpg" width="150"> | <img src="frame/map-scene-light-colour-alpha.jpg" width="150"> | <img src="frame/map-scene-light-colour.webp" width="150"> | <img src="frame/map-scene-light-colour-alpha.webp" width="150"> |
| **Background field** | 86 x 154 | <img src="frame/map-background-field.jpg" width="150"> |  | <img src="frame/map-background-field.webp" width="150"> |  |
| **Smoke field** | 86 x 154 | <img src="frame/map-smoke-field.jpg" width="150"> | <img src="frame/map-smoke-field-alpha.jpg" width="150"> | <img src="frame/map-smoke-field.webp" width="150"> | <img src="frame/map-smoke-field-alpha.webp" width="150"> |

Some grounds add buffers of their own, such as grass wakes and water ripples. They are not shown here.

## 2. The frame looks at itself

|  | Size | In this frame | Its alpha | Through the shot | Its alpha, through the shot |
|---|---|---|---|---|---|
| **Scene capture** | 154 x 274 | <img src="frame/map-scene-capture.jpg" width="150"> | <img src="frame/map-scene-capture-alpha.jpg" width="150"> | <img src="frame/map-scene-capture.webp" width="150"> | <img src="frame/map-scene-capture-alpha.webp" width="150"> |
| **GI light buffer** | 77 x 137 | <img src="frame/map-gi-light-buffer.jpg" width="150"> | <img src="frame/map-gi-light-buffer-alpha.jpg" width="150"> | <img src="frame/map-gi-light-buffer.webp" width="150"> | <img src="frame/map-gi-light-buffer-alpha.webp" width="150"> |

The **scene capture** is a small copy of the board, also used for reflections. The **GI light buffer** is
worked out from the previous frame's copy: its colour is what nearby sprites *bounce* onto each point, its
alpha the *shadow* they cast there. [The GI light buffer](gi-light-buffer.md) explains how.

## 3. Drawing, back to front

Each row adds one layer to the row above. *What it adds* is the difference, three times brighter.

1. **Backdrop:** sky colour, ground, smoke and clouds.
2. **Specks:** dust and pollen, under every balloon.
3. **Shadows:** one sprite per balloon, slid away from the light.
4. **Bodies:** the balloons themselves.
5. **Shines:** highlight sprites, turned to face the light.
6. **Board:** the cannon, the ball, obstacles and the frame's soft edges.
7. **Effects:** particles.
8. **Light:** one full-screen quad that lays the GI light buffer over everything so far.
9. **Post-processing:** bloom, colour grading and the tone map.
10. **HUD:** a second camera, so post-processing never touches it.

| Layer | The frame so far | What it adds | Through the shot | What it adds, through the shot |
|---|---|---|---|---|
| 1. Backdrop | <img src="frame/step-backdrop.jpg" width="165"> | all of it | <img src="frame/step-backdrop.webp" width="165"> | all of it |
| 2. Specks | <img src="frame/step-specks.jpg" width="165"> | <img src="frame/added-specks.jpg" width="165"> | <img src="frame/step-specks.webp" width="165"> | <img src="frame/added-specks.webp" width="165"> |
| 3. Shadows | <img src="frame/step-shadows.jpg" width="165"> | <img src="frame/added-shadows.jpg" width="165"> | <img src="frame/step-shadows.webp" width="165"> | <img src="frame/added-shadows.webp" width="165"> |
| 4. Bodies | <img src="frame/step-bodies.jpg" width="165"> | <img src="frame/added-bodies.jpg" width="165"> | <img src="frame/step-bodies.webp" width="165"> | <img src="frame/added-bodies.webp" width="165"> |
| 5. Shines | <img src="frame/step-shines.jpg" width="165"> | <img src="frame/added-shines.jpg" width="165"> | <img src="frame/step-shines.webp" width="165"> | <img src="frame/added-shines.webp" width="165"> |
| 6. Board | <img src="frame/step-board.jpg" width="165"> | <img src="frame/added-board.jpg" width="165"> | <img src="frame/step-board.webp" width="165"> | <img src="frame/added-board.webp" width="165"> |
| 7. Effects | <img src="frame/step-effects.jpg" width="165"> | <img src="frame/added-effects.jpg" width="165"> | <img src="frame/step-effects.webp" width="165"> | <img src="frame/added-effects.webp" width="165"> |
| 8. Light | <img src="frame/step-light.jpg" width="165"> | <img src="frame/added-light.jpg" width="165"> | <img src="frame/step-light.webp" width="165"> | <img src="frame/added-light.webp" width="165"> |
| 9. Post-processing | <img src="frame/step-post.jpg" width="165"> | <img src="frame/added-post.jpg" width="165"> | <img src="frame/step-post.webp" width="165"> | <img src="frame/added-post.webp" width="165"> |
| 10. HUD | <img src="frame/frame.jpg" width="165"> | <img src="frame/added-hud.jpg" width="165"> | <img src="frame/frame.webp" width="165"> | <img src="frame/added-hud.webp" width="165"> |

Layers 1 to 8 are shown before the tone map, so anything brighter than white looks flat until layer 9.

### The light, laid over

| Before the light | The scene capture | The bounce (the buffer's colour) | The shadow (the buffer's alpha) | After it |
|---|---|---|---|---|
| <img src="frame/step-effects.jpg" width="150"> | <img src="frame/map-scene-capture.jpg" width="150"> | <img src="frame/map-gi-light-buffer.jpg" width="150"> | <img src="frame/map-gi-light-buffer-alpha.jpg" width="150"> | <img src="frame/step-light.jpg" width="150"> |

The quad multiplies the frame: mid grey leaves it alone, darker shades it, brighter lifts it. The lift is
capped so the bounce never makes a balloon bloom. The shadow is masked off whatever casts it, so only the ground darkens.

### Post-processing

| Before post-processing | After it |
|---|---|
| <img src="frame/step-light.jpg" width="320"> | <img src="frame/step-post.jpg" width="320"> |

- **Bloom** spreads light from anything brighter than 1.4 times white.
- **Grading** adds a little contrast and takes away a little saturation.
- **The tone map** (Khronos PBR Neutral) rolls off the brightest colours without bending their hue.

## 4. The lens layer

| The frame in flight | Without the effects | The lens mask | The effects, through the lens |
|---|---|---|---|
| <img src="frame/flight.jpg" width="200"> | <img src="frame/lens-board.jpg" width="200"> | <img src="frame/lens-mask.jpg" width="200"> | <img src="frame/lens-effects.jpg" width="200"> |

While a ball flies, the effects become a layer of their own. They are drawn into a full-size texture, the
**effects map**, then laid back over the frame through the **lens mask**: a soft disc wherever a ball is or
just was. Inside it they bend, fade and catch a glint.

| The effects map | Its alpha | The HUD effects map | Its alpha |
|---|---|---|---|
| <img src="frame/lens-effects-map.jpg" width="200"> | <img src="frame/lens-effects-map-alpha.jpg" width="200"> | <img src="frame/lens-hud-map.jpg" width="200"> | <img src="frame/lens-hud-map-alpha.jpg" width="200"> |

The HUD's effects have their own map and go through the same mask. With no ball in flight all of these are
empty, and the effects are drawn straight in.

| Lens mask | Effects map | Its alpha | HUD effects map | Its alpha |
|---|---|---|---|---|
| <img src="frame/map-effects-clearing-mask.webp" width="150"> | <img src="frame/map-main-effects-map.webp" width="150"> | <img src="frame/map-main-effects-map-alpha.webp" width="150"> | <img src="frame/map-hud-effects-map.webp" width="150"> | <img src="frame/map-hud-effects-map-alpha.webp" width="150"> |

## 5. The layers of one balloon

A plain balloon is five sprites. Four of them read the light once, at the balloon's centre.

| Sprite | Reads | Does |
|---|---|---|
| Shadow | Light direction and strength | Slides away from the light and fades with it, or where nothing is below to catch it |
| Knot | Nothing | Stays as drawn |
| Body | Time of day colour | Takes the tint, less of it at night |
| Shine | Light direction and strength | Turns to the lit side, takes the light's colour, fades at night |
| Second shine | Nearby local light | Fades in on that light's side, in its colour |

One light going round:

<img src="frame/balloon-turning.webp" width="300">

The same layers at four times of day:

|  | The art, under white light | + shadow | + body | + shine | The finished frame |
|---|---|---|---|---|---|
| **Dawn** | <img src="frame/balloon-dawn-flat.jpg" width="140"> | <img src="frame/balloon-dawn-shadows.jpg" width="140"> | <img src="frame/balloon-dawn-bodies.jpg" width="140"> | <img src="frame/balloon-dawn-shines.jpg" width="140"> | <img src="frame/balloon-dawn-post.jpg" width="140"> |
| **Day** | <img src="frame/balloon-day-flat.jpg" width="140"> | <img src="frame/balloon-day-shadows.jpg" width="140"> | <img src="frame/balloon-day-bodies.jpg" width="140"> | <img src="frame/balloon-day-shines.jpg" width="140"> | <img src="frame/balloon-day-post.jpg" width="140"> |
| **Dusk** | <img src="frame/balloon-dusk-flat.jpg" width="140"> | <img src="frame/balloon-dusk-shadows.jpg" width="140"> | <img src="frame/balloon-dusk-bodies.jpg" width="140"> | <img src="frame/balloon-dusk-shines.jpg" width="140"> | <img src="frame/balloon-dusk-post.jpg" width="140"> |
| **Night** | <img src="frame/balloon-night-flat.jpg" width="140"> | <img src="frame/balloon-night-shadows.jpg" width="140"> | <img src="frame/balloon-night-bodies.jpg" width="140"> | <img src="frame/balloon-night-shines.jpg" width="140"> | <img src="frame/balloon-night-post.jpg" width="140"> |

And next to a strong local light. The shadows and shines now follow it instead of the sun:

| The art, under white light | 1 Backdrop | 2 + specks | 3 + shadows | 4 + bodies |
|---|---|---|---|---|
| <img src="frame/balloon-flat.jpg" width="150"> | <img src="frame/balloon-backdrop.jpg" width="150"> | <img src="frame/balloon-specks.jpg" width="150"> | <img src="frame/balloon-shadows.jpg" width="150"> | <img src="frame/balloon-bodies.jpg" width="150"> |

| 5 + shines | 6 + board | 7 + effects | 8 + the light | 9 + post-processing |
|---|---|---|---|---|
| <img src="frame/balloon-shines.jpg" width="150"> | <img src="frame/balloon-board.jpg" width="150"> | <img src="frame/balloon-effects.jpg" width="150"> | <img src="frame/balloon-light.jpg" width="150"> | <img src="frame/balloon-post.jpg" width="150"> |

Some special balloons swap the body sprite for a shader that works out its own highlight.

## 6. The order

1. The time of day sets the main light.
2. The fields update.
3. The GI light buffer is made from the last frame's scene capture.
4. The scene capture is drawn for the next frame.
5. While a ball flies, the effects are drawn into their map.
6. The main camera draws layers 1 to 8, then post-processing.
7. The HUD camera draws on top.

## Retaking the pictures

The scene is a text file, `Tools/frame/glory.json`. With the Unity Editor open:

```bash
python3 Tools/frame/frame_doc.py Tools/frame/glory.json --preview 400   # a sheet of the shot, to choose the frame by
python3 Tools/frame/frame_doc.py Tools/frame/glory.json --publish       # capture, compose, copy to Docs/frame/
```

See the [tool's README](../Tools/frame/README.md).
