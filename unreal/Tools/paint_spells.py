# Paints unreal/Interface/Spells/<name>.jpg, the pictures of spells and talents, from the drawings in symbols.txt:
# puffed up, lit from the upper left, in the colours of their school and with what the school does to the air around it.
# The school comes from the rules in sim/. A spell without a picture keeps its plain drawing.
# So do the calls, orders, stats and habits (call/0 becomes call_0.jpg), with the colours in SIGNS.
#   pip install pillow numpy
#   python paint_spells.py [name ...]     such as fireball or stat/crit
import collections
import math
import pathlib
import random
import re
import sys
import zlib

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

HERE = pathlib.Path(__file__).resolve().parent.parent
N = 256        # painted at this size,
KEPT = 160     # kept at this one
FILLS = 0.60   # how much of the picture the drawing fills. The game shows a diamond of it, so the corners are lost.

# background, energy and the thing itself, each from dark to light
COLOURS = {
    'Fire': ('0d0404 3a0d06 8c2408', '200000 b02a02 ff8a14 fff0a0', '2a0804 a02a08 f0701a ffd070 fffbe0'),
    'Frost': ('03080f 0c2a48 1f5e8c', '021020 1668b0 6cd0ff f4ffff', '0a2440 2e78b8 86d0f4 e4faff ffffff'),
    'Holy': ('100a03 4a3210 9a7024', '201000 b07818 ffd860 fffce8', '4a2a08 b07a20 f0c860 fff2c0 ffffff'),
    'Nature': ('040a04 12300e 2c6420', '041004 2c8018 90e840 fcffc0', '0c2408 306818 78b830 d4f080 fcffe0'),
    'Shadow': ('08040e 261038 54206c', '0c0414 6a1c9c c868ff fce8ff', '1c0a2c 58248c a65ce0 e4b8ff ffffff'),
    'Storm': ('030612 0e2058 2a48a4', '020818 2850d8 78b0ff f8fcff', '0c1a48 3058c0 80b0ff d8eaff ffffff'),
    'Arcane': ('0b0412 3a1048 7c2878', '100418 b030a8 ff88e8 fff0ff', '340c40 9c2c90 f078d0 ffd0f4 ffffff'),
    'Physical': ('0a0807 2c221c 5e4030', '140804 a03a18 ff9a50 fff4e0', '1c1a1c 5c5a60 a4a2a8 e4e0dc ffffff'),
    'Blood': ('0c0304 380a10 7a1420', '1c0002 98101c ff4a48 ffe4d8', '2a0408 881420 d83a3c ff9a88 fff0e8'),
    'Poison': ('050a03 20330a 4a6a10', '081002 5c8c08 c4f020 fdffc0', '142004 4c7010 a0c828 e8f888 fffff0'),
}
# what the rules have no school for, or a wider one
OWN = [('Poison', re.compile('poison|venom|toxic|serpent|leaky_flask')), ('Blood', re.compile('(?<!cold_)blood|crimson|wound|red_mist|eviscerate|deep_cuts|siphon|endless_feast')),
       ('Fire', re.compile('burn|grenade')), ('Storm', re.compile('interrupt')), ('Shadow', re.compile('the_last_toll|vanish'))]

# what is no spell, and what it looks like if not Physical
SIGNS = re.compile('(call|order|stat|trait|habit|lead)/')
LIKE = {'call/2': 'Storm', 'call/3': 'Shadow', 'call/4': 'Nature', 'order/5': 'Blood', 'order/7': 'Holy', 'order/8': 'Blood', 'order/21': 'Fire', 'order/22': 'Holy', 'order/23': 'Nature', 'order/24': 'Holy', 'order/26': 'Holy',
        'stat/haste': 'Storm', 'stat/main/3': 'Arcane', 'stat/spirit': 'Frost', 'stat/power': 'Holy', 'trait/rotation': 'Arcane', 'trait/footwork': 'Nature', 'trait/awareness': 'Holy', 'trait/composure': 'Frost', 'trait/greed': 'Holy',
        'habit/mood': 'Blood', 'lead/attention': 'Holy', 'lead/late': 'Storm', 'lead/cool': 'Frost',
        'high_standards': 'Holy', 'clean_bandages': 'Nature', 'a_proper_breakfast': 'Fire', 'indoor_voice': 'Frost', 'good_enough': 'Holy',
        'honest_books': 'Holy', 'flea_market': 'Holy', 'the_usual,_please': 'Holy', 'a_good_name': 'Holy', 'scouts': 'Frost', 'waiting_list': 'Arcane', 'eyes_on_the_field': 'Storm', 'crash_course': 'Nature',
        'smouldering': 'Fire', 'cinderlings': 'Fire', 'bonelings': 'Shadow', 'spore_rot': 'Nature', 'the_drowned': 'Frost'}

Y, X = np.mgrid[0:N, 0:N].astype(np.float32)
ACROSS, DOWN = X / N - 0.5, Y / N - 0.5
FAR, TURN = np.hypot(ACROSS, DOWN), np.arctan2(DOWN, ACROSS)
PX = N / 384   # lengths below are for a picture of 384


def drawings():
    found = {}
    for line in (HERE / 'Interface' / 'symbols.txt').read_text(encoding='utf-8').splitlines():
        names, *rounds = line.split('|')
        for name in names.split(' '):
            name = name.removeprefix('spell/')  # has the name of a piece of gear, and a drawing of its own
            if (sign := SIGNS.match(name)): name = name.split(':')[0]
            if ('/' in name or ':' in name) and not sign: continue  # gear and signs have their own look
            found[name] = [list(zip(*[iter(map(int, one.split()))] * 2)) for one in rounds]
    return found


def schools():
    """By the names in the rules. A talent or a defence takes after most of the spells of its class."""
    found, one = {}, '|'.join(k for k in COLOURS if k not in ('Poison', 'Blood'))
    for file in sorted((HERE.parent / 'sim').rglob('*.cs')):
        if {'bin', 'obj'} & set(file.parts): continue
        text = file.read_text(encoding='utf-8')
        said = [(m.start(), m[1], m[2]) for m in re.finditer(rf'"([^"\n]+)",\s*(?:School\.)?({one})\b', text)]
        for _, name, school in said: found.setdefault(filed(name), school)
        starts = [m.start() for m in re.finditer(r'ClassDef \w+ = new\(', text)]
        for start, end in zip(starts, starts[1:] + [len(text)]):
            its = collections.Counter(school for at, _, school in said if start < at < end)
            if not its: continue
            for m in re.finditer(r'new\("[a-z_0-9]+",\s*"([^"\n]+)",\s*"|Defence = "([^"]+)"', text[start:end]):
                found.setdefault('?' + filed(m[1] or m[2]), its.most_common(1)[0][0])
    return found


def filed(name): return name.lower().replace(' ', '_')


def noise(seed, base=3, octaves=5, sx=1., sy=1.):
    dice, out = np.random.default_rng(seed), np.zeros((N, N), np.float32)
    for o in range(octaves):
        grid = dice.random((max(2, int(base * sy * 2 ** o) + 1), max(2, int(base * sx * 2 ** o) + 1))).astype(np.float32)
        out += np.asarray(Image.fromarray(grid).resize((N, N), Image.BICUBIC)) / 1.8 ** o
    return (out - out.min()) / (out.max() - out.min())


def boxed(a, reach, before, after):
    """The mean over a square, by sums, so that its size costs nothing."""
    size = before + after + 1
    for axis in (0, 1):
        padded = np.pad(a, [(before + 1, after) if i == axis else (0, 0) for i in range(a.ndim)], 'edge').cumsum(axis, dtype=np.float64)
        a = (np.take(padded, range(size, padded.shape[axis]), axis) - np.take(padded, range(padded.shape[axis] - size), axis)) / size
    return a.astype(np.float32)


def blur(a, reach):
    reach = max(1, round(reach * PX))
    for _ in range(3): a = boxed(a, reach, reach, reach)
    return a


def ramp(values, colours):
    steps = [[int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)] for c in colours]
    return np.stack([np.interp(np.clip(values, 0, 1), np.linspace(0, 1, len(steps)), [s[i] for s in steps]) for i in range(3)], -1).astype(np.float32)


def moved(a, dx, dy): return a[np.clip(Y + dy * PX, 0, N - 1).astype(int), np.clip(X + dx * PX, 0, N - 1).astype(int)]


def covered(rounds, fills):
    fine = N * 3
    mask = Image.new('1', (fine, fine))
    for one in rounds:
        part = Image.new('1', mask.size)
        ImageDraw.Draw(part).polygon([((x / 512 - 0.5) * fills * fine + fine / 2, (y / 512 - 0.5) * fills * fine + fine / 2) for x, y in one], fill=1)
        mask = ImageChops.logical_xor(mask, part)
    return np.asarray(mask.convert('L').resize((N, N), Image.LANCZOS), np.float32) / 255


def brushed(picture, r=1):
    """Flat patches with firm borders, as if laid down with a brush: each spot takes the calmest of the four squares around it."""
    a = np.asarray(picture, np.float32)
    grey = a.mean(2)
    best = low = None
    for up, left in ((r, r), (0, r), (r, 0), (0, 0)):
        def mean(v):
            for axis, before in ((0, up), (1, left)):
                v = sum(np.roll(v, before - i, axis) for i in range(r + 1)) / (r + 1)
            return v
        colour, spread = mean(a), mean(grey * grey) - mean(grey) ** 2
        if best is None: best, low = colour, spread
        else:
            calmer = spread < low
            best[calmer], low[calmer] = colour[calmer], spread[calmer]
    return best


def air(school, mask, seed, dice, fog, fog2, wx, wy):
    """What the school does around the thing, from 0 to about 1."""
    if school == 'Fire':
        trail = np.zeros((N, N), np.float32)
        for i in range(1, 26): trail = np.maximum(trail, moved(mask, wx * i * 5, i * 5 + wy * i * 3) * (1 - i / 26) ** 0.8)
        return trail * (0.35 + 0.9 * noise(seed + 4, 5, 5, 1.6, 0.7))
    if school in ('Shadow', 'Poison', 'Blood'):
        trail = np.zeros((N, N), np.float32)
        for i in range(1, 24): trail = np.maximum(trail, moved(mask, wx * i * 11, wy * i * 11 + i * (2.2 if school == 'Shadow' else -2)) * (1 - i / 24))
        return trail * (0.25 + 0.75 * fog) + np.exp(-abs(moved(fog2, wx * 90, wy * 90) - 0.5) / 0.035) * blur(mask, 40) * 0.9
    if school == 'Frost':
        spots = [(dice.random() * N, dice.random() * N) for _ in range(60)]
        near = np.sort(np.stack([np.hypot(X - x + wx * 14, (Y - y) * 0.75) for x, y in spots]), 0)
        return np.exp(-(near[1] - near[0]) / 1.6) * blur(mask, 44) * 1.3 + np.clip(blur(mask, 14) - 0.1, 0, 1) * 0.4
    if school == 'Storm':
        sheet = Image.new('L', (N, N))
        pen = ImageDraw.Draw(sheet)
        ys, xs = np.nonzero(mask > 0.5)
        for _ in range(9):
            at = dice.randrange(len(xs))
            x, y = xs[at], ys[at]
            way = math.atan2(y - N / 2, x - N / 2) + dice.uniform(-0.6, 0.6)
            for step in range(dice.randint(6, 13)):
                now = way + dice.uniform(-1.1, 1.1)
                to = x + math.cos(now) * 17 * PX, y + math.sin(now) * 17 * PX
                pen.line([x, y, *to], fill=255 - step * 14, width=max(1, 3 - step // 3))
                x, y = to
        bolts = np.asarray(sheet, np.float32) / 255
        return np.maximum(bolts, blur(bolts, 7) * 2.4) + blur(mask, 16) * 0.4
    if school == 'Holy':
        rays = np.interp((TURN + math.pi) / (2 * math.pi) * 96, np.arange(97), [dice.random() ** 2 for _ in range(96)] + [0])
        return rays * np.clip(1.1 - FAR * 1.7, 0, 1) * 0.95 + blur(mask, 18) * 0.6
    if school == 'Nature':
        return np.clip(np.sin(TURN * 3 + FAR * 22 + wx * 7), 0, 1) ** 3 * np.exp(-((FAR - 0.33) / 0.11) ** 2) * (0.3 + fog) + blur(mask, 16) * 0.5
    if school == 'Arcane':
        return np.clip(np.sin(TURN * 2 - FAR * 30 + wx * 5), 0, 1) ** 4 * np.clip(1 - FAR * 1.5, 0, 1) * 0.9 + blur(mask, 16) * 0.5
    cuts = np.asarray(Image.fromarray(noise(seed + 5, 2, 4, 0.4, 14)).rotate(38, Image.BICUBIC))
    return np.clip((cuts - 0.55) * 4, 0, 1) * np.clip(1.15 - FAR * 2, 0, 1) * 0.7 + blur(mask, 14) * 0.35


def paint(name, rounds, school, fills=FILLS):
    seed = zlib.crc32(name.encode())
    back, energy, thing = (c.split() for c in COLOURS[school])
    mask, dice = covered(rounds, fills), random.Random(seed)
    fog, fog2, wx, wy = noise(seed), noise(seed + 1, 5), noise(seed + 2) - 0.5, noise(seed + 3) - 0.5
    even = lambda v: ramp(np.full((N, N), v, np.float32), energy)

    out = ramp(np.clip(0.75 - FAR * 1.05, 0, 1) * (0.45 + 0.8 * fog) + blur(mask, 46) * 0.32, back)
    glow = np.clip(air(school, mask, seed, dice, fog, fog2, wx, wy), 0, 1.2)
    part = np.clip(glow * 1.5, 0, 1)[..., None]
    out = out * (1 - part) + ramp(glow, energy) * part
    out *= (1 - 0.6 * np.roll(blur(mask, 6), (6, 3), (0, 1)))[..., None]

    high = np.clip(blur(mask, 3) * 0.4 + blur(mask, 8) * 0.7 + blur(mask, 18) * 0.6, 0, 2) * mask
    gy, gx = np.gradient(blur(high, 2) * 38 * PX + fog2 * 2.2 * PX)
    gy, gx = gy / PX, gx / PX
    lit = (gx * 0.52 + gy * 0.62 + 0.58) / np.sqrt(gx * gx + gy * gy + 1)
    tone = 0.18 + 0.52 * lit + (fog - 0.5) * 0.42 + (fog2 - 0.5) * 0.24 - DOWN * 0.4
    if school in ('Fire', 'Holy'): tone += blur(mask, 12) * 0.18
    if school == 'Frost': tone += np.sign(np.sin((X + Y * 0.6 + wx * 40) / (13 * PX))) * 0.05
    body = ramp(tone + np.clip(lit - 0.88, 0, 1) * 3.6, thing)
    body += np.clip(mask - np.roll(blur(mask, 2), (-2, -2), (0, 1)), 0, 1)[..., None] * 0.5 * even(0.8)
    out = out * (1 - mask[..., None]) + body * mask[..., None]
    out += np.clip(blur(mask, 2) - mask, 0, 1)[..., None] * 0.77 * even(0.7)

    sheet = Image.new('L', (N, N))
    pen = ImageDraw.Draw(sheet)
    for _ in range(20):
        way, far, long = dice.uniform(0, 2 * math.pi), dice.uniform(0.2, 0.42) * N, dice.uniform(1, 5)
        x, y = N / 2 + math.cos(way) * far, N / 2 + math.sin(way) * far
        pen.line([x, y, x + math.cos(way) * long, y + math.sin(way) * long], fill=dice.randint(120, 255), width=dice.choice((1, 1, 2)))
    sparks = np.asarray(sheet, np.float32) / 255
    out += (sparks + blur(sparks, 3) * 1.6)[..., None] * even(0.72)

    done = brushed((np.clip(out, 0, 1) * 255))
    return Image.fromarray(np.clip(done, 0, 255).astype('uint8')).resize((KEPT, KEPT), Image.LANCZOS).filter(ImageFilter.UnsharpMask(1, 80, 2))


def main():
    of, all_of_them, into = schools(), drawings(), HERE / 'Interface' / 'Spells'
    into.mkdir(exist_ok=True)
    unknown = []
    for name, rounds in all_of_them.items():
        if len(sys.argv) > 1 and name not in sys.argv[1:]: continue
        school = of.get(name) or of.get('?' + name)
        if (sign := SIGNS.match(name)):
            fills = FILLS if sign[1] in ('call', 'order') else 0.78  # the others are small squares
            paint(name, rounds, LIKE.get(name, 'Physical'), fills).save(into / f"{name.replace('/', '_')}.jpg", quality=92, subsampling=0)
            continue
        if not school: unknown.append(name)
        school = LIKE.get(name) or next((own for own, words in OWN if words.search(name)), school or 'Physical')
        paint(name, rounds, school).save(into / f'{name}.jpg', quality=92, subsampling=0)
    print(len(list(into.glob('*.jpg'))), 'pictures.', 'Not in the rules, taken as physical: ' + ', '.join(unknown) if unknown else '')


if __name__ == '__main__': main()
