"""Makes unreal/Interface/Music/combat.ogg, two minutes that start over without a gap, from the 16 seconds of
"Battle Dance" by Tsorthan Grove (CC0, https://opengameart.org/content/battle-dance, battle_dance.flac).
Its four phrases of four seconds come back in another order, softer, brighter or thinner, so that the repeat is less obvious.

    python unreal/Tools/make_music.py battle_dance.flac      (needs numpy and ffmpeg)
"""
import subprocess
import sys
from pathlib import Path

import numpy as np

RATE, PHRASE, JOIN = 48000, 4 * 48000, 1200  # a phrase in samples, and how long one blends into the next
OUT = Path(__file__).parents[1] / "Interface" / "Music" / "combat.ogg"

# one row for each 16 seconds: which phrase and in which version. The first is the original
PLAN = [
    [(0, "full"), (1, "full"), (2, "full"), (3, "full")],
    [(0, "soft"), (1, "soft"), (2, "full"), (3, "full")],
    [(2, "full"), (1, "full"), (0, "bright"), (3, "bright")],
    [(0, "bright"), (1, "full"), (0, "full"), (3, "full")],
    [(2, "thin"), (3, "thin"), (2, "soft"), (3, "soft")],
    [(0, "full"), (3, "full"), (2, "bright"), (1, "bright")],
    [(0, "thin"), (1, "soft"), (0, "soft"), (3, "full")],
    [(2, "bright"), (1, "bright"), (2, "full"), (3, "full")],
]


def versions(loop):
    """The whole loop in every version. Filtered as a circle, so its end still fits its start."""
    tones, at = np.fft.rfft(loop, axis=0), np.fft.rfftfreq(len(loop), 1 / RATE)[:, None]
    high = at**2 / (at**2 + 180**2)  # 0 for the deep drums, 1 for what is above them
    shapes = {"full": 1 + 0 * at, "soft": 0.7 * (1 - 0.8 * high), "bright": 1 + 1.2 * high, "thin": 0.35 + 0.9 * high}
    return {name: np.fft.irfft(tones * shape, len(loop), axis=0) for name, shape in shapes.items()}


def main(source):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", source, "-f", "f32le", "-ac", "2", "-ar", str(RATE), "-"], capture_output=True, check=True).stdout
    loop = np.frombuffer(raw, "<f4").reshape(-1, 2).astype(float)
    if abs(len(loop) - 4 * PHRASE) > 100:
        sys.exit(f"This is not the loop of 16 seconds, it has {len(loop) / RATE:.2f}.")
    # a millisecond is missing where it starts over, and the first samples dip, which would click: a line across both
    loop = np.pad(loop, ((0, max(0, 4 * PHRASE - len(loop))), (0, 0)))[:4 * PHRASE]
    gap = np.arange(-60, 5)
    loop[gap] = np.linspace(loop[gap[0]], loop[gap[-1]], len(gap))
    ways, steps = versions(loop), [s for row in PLAN for s in row]
    out = np.zeros((len(steps) * PHRASE, 2))
    rise = np.sin(np.linspace(0, np.pi / 2, JOIN))[:, None] ** 2
    for i, (phrase, way) in enumerate(steps):
        # starts a little early, under the end of the one before, and the last one runs into the first
        take = np.arange(-JOIN, PHRASE)
        piece = ways[way][(phrase * PHRASE + take) % len(loop)]
        piece[:JOIN] *= rise
        piece[-JOIN:] *= 1 - rise
        out[(i * PHRASE + take) % len(out)] += piece
    out *= 0.9 / np.abs(out).max()
    OUT.parent.mkdir(exist_ok=True)
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ac", "2", "-ar", str(RATE), "-i", "-", "-map_metadata", "-1", "-c:a", "libvorbis", "-q:a", "5", str(OUT)], input=out.astype("<f4").tobytes(), check=True)
    print(f"{OUT}: {len(out) / RATE:.0f} s, {OUT.stat().st_size / 1e6:.1f} MB")


main(sys.argv[1])
