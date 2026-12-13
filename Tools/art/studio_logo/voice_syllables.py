"""Voices the shop's name, one syllable a clip, for logo_sound.py to place with the signs: 百 bǎi, 元 yuán, 店 diàn.

A young woman's cartoon voice, Microsoft's Xiaoyi (zh-CN-XiaoyiNeural), raised a little in pitch to sound younger,
through edge-tts (pip install edge-tts), which asks Edge's read-aloud service over the network. Each character is
voiced alone so each keeps its own tone. The clips are kept in sound/source/, so baking needs no network.

    python -P voice_syllables.py      # -> sound/source/voice_bai.mp3, voice_yuan.mp3, voice_dian.mp3
"""
import asyncio
from pathlib import Path

import edge_tts

HERE = Path(__file__).resolve().parent
OUT = HERE / "sound" / "source"
VOICE = "zh-CN-XiaoyiNeural"
PITCH = "+25Hz"
RATE = "-5%"
SYLLABLES = [("bai", "百"), ("yuan", "元"), ("dian", "店")]


async def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for name, character in SYLLABLES:
        path = OUT / f"voice_{name}.mp3"
        await edge_tts.Communicate(character, VOICE, pitch=PITCH, rate=RATE).save(str(path))
        print(path.relative_to(HERE))


if __name__ == "__main__":
    asyncio.run(main())
