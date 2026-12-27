# Draws what stands on the screens of the hub, in the look of the interface (docs/interface.md):  python screens.py <folder>
# Needs Pillow. The drawings come from Interface/symbols.txt.
import os, random, re, sys
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
FACE = HERE + '/../../Interface/'
OUT = sys.argv[1]
NIGHT, PLATE, WHITE, GREY, BRASS, BRONZE, GLINT = '#101114', '#27282b', '#e9e6df', '#b0aeaa', '#d0ad70', '#8f7850', '#f2ddb0'
SYMBOLS = {}
for line in open(FACE + 'symbols.txt', encoding='utf8'):
    name = re.match(r'[a-z_/0-9]+', line).group(0) if re.match(r'[a-z_/0-9]+', line) else ''
    # name, sometimes what it is made of, then corner points, one outline after the other
    rounds = [[int(v) for v in re.findall(r'-?\d+', r)] for r in re.sub(r'^[^ ]*?(?=[ |])', '', line).split('|')]
    SYMBOLS[name] = [r for r in rounds if len(r) > 5]

def font(size, name='Jost-500'): return ImageFont.truetype(f'{FACE}Fonts/{name}.ttf', size)

def symbol(im, name, x, y, size, colour):
    big = 3
    mask = Image.new('1', (size * big, size * big))
    for r in SYMBOLS.get(name, []):
        pts = [(r[i] / 512 * size * big, r[i + 1] / 512 * size * big) for i in range(0, len(r) - 1, 2)]
        if len(pts) < 3: continue
        one = Image.new('1', mask.size); ImageDraw.Draw(one).polygon(pts, fill=1)
        mask = ImageChops.logical_xor(mask, one)
    im.paste(Image.new('RGB', (size, size), colour), (int(x), int(y)), mask.convert('L').resize((size, size), Image.LANCZOS))

def cut(d, x, y, w, h, c, fill=None, line=None, width=2, every=False):
    P = [(x + c, y), (x + w - (c if every else 0), y)] + ([(x + w, y + c)] if every else []) + [(x + w, y + h - c), (x + w - c, y + h), (x + (c if every else 0), y + h)] + ([(x, y + h - c)] if every else []) + [(x, y + c)]
    if fill: d.polygon(P, fill=fill)
    if line: d.line(P + [P[0], P[1]], fill=line, width=width, joint='curve')

def spaced(d, x, y, text, f, fill, gap=4):
    for ch in text: d.text((x, y), ch, font=f, fill=fill); x += d.textlength(ch, font=f) + gap
    return x

def ground(w, h):
    im = Image.new('RGB', (w, h), NIGHT)
    glow = Image.new('L', (w // 8, h // 8)); ImageDraw.Draw(glow).ellipse((w // 40, h // 60, w // 8 - w // 40, h // 8), fill=70)
    im.paste(Image.new('RGB', (w, h), '#3a3b40'), (0, 0), glow.filter(ImageFilter.GaussianBlur(w // 50)).resize((w, h)))
    return im, ImageDraw.Draw(im)

def lines(d, x, y, w, rows, r, colour='#6f6e6b'):
    for i in range(rows): d.rectangle((x, y + i * 22, x + w * (r.uniform(.75, 1) if i < rows - 1 else r.uniform(.35, .6)), y + i * 22 + 7), fill=colour)

def keep(im, name, size):
    """In sizes the engine makes smaller copies of. Without those, thin lines flicker from far away."""
    im.resize(size, Image.LANCZOS).save(f'{OUT}/screen_{name}.png')

def quests():
    im, d = ground(1536, 1024); r = random.Random(4)
    symbol(im, 'key/board', 60, 44, 74, BRASS); spaced(d, 156, 46, 'QUESTS', font(58), WHITE, 8)
    d.line((60, 140, 1476, 140), fill=BRASS, width=8)
    names = [n for n in SYMBOLS if n.startswith('quest/')]
    for i, n in enumerate((names + ['boss/halvard', 'boss/krag'])[:6]):
        x, y, on = 60 + i % 3 * 480, 180 + i // 3 * 405, i == 1
        cut(d, x, y, 456, 380, 34, '#3a342a' if on else PLATE, BRASS if on else None, 7)
        cut(d, x + 128, y + 34, 200, 170, 26, '#17181b', BRONZE, 7)
        symbol(im, n, x + 156, y + 47, 144, GLINT if on else BRASS)
        lines(d, x + 48, y + 232, 360, 3, r, '#a59a84' if on else '#74736f')
        for k in range(5): d.rectangle((x + 48 + k * 74, y + 326, x + 48 + k * 74 + 64, y + 336), fill=BRASS if k < (i * 2 + 1) % 6 else '#45464a')
    keep(im, 'quests', (1024, 1024))

CLASSES = dict(warden='#a9bacb', dawnguard='#f0c04a', nightfang='#e8486a', ranger='#45d6c8', pyromancer='#ff7a45', stormkeeper='#7d8cff', lightbringer='#fff4d0', wildkeeper='#6fdc5a', hexweaver='#b9d048', reaver='#cf8f5c')

def roster():
    im, d = ground(1536, 768)
    symbol(im, 'key/roster', 50, 30, 60, BRASS); spaced(d, 130, 32, 'ROSTER', font(46), WHITE, 7); d.line((50, 106, 1486, 106), fill=BRASS, width=6)
    for i, (n, c) in enumerate(list(CLASSES.items())[:10]):
        x, y, on = 50 + i // 5 * 730, 132 + i % 5 * 122, i == 2
        cut(d, x, y, 706, 108, 18, '#3a342a' if on else PLATE, BRASS if on else None, 5)
        q = 38; cx, cy = x + 70, y + 54
        d.polygon([(cx, cy - q), (cx + q, cy), (cx, cy + q), (cx - q, cy)], fill='#17181b', outline=c)
        symbol(im, 'class/' + n, cx - 21, cy - 21, 42, c)
        r = random.Random(i); good = r.randint(9, 18); d.rectangle((x + 136, y + 30, x + 136 + r.randint(130, 230), y + 42), fill=WHITE if on else GREY)
        for k in range(20): d.rectangle((x + 136 + k * 21, y + 64, x + 136 + k * 21 + 16, y + 76), fill=c if k < good else '#3d3e42')
        d.text((x + 620, y + 26), str(r.randint(12, 24)), font=font(46), fill=GLINT if on else GREY)
    keep(im, 'roster', (1024, 512))

def cards():
    """Five glass cards with the signs of the classes, side by side."""
    im, d = ground(1600, 512)
    for i, (n, c) in enumerate(list(CLASSES.items())[:5]):
        x = i * 320
        cut(d, x + 8, 8, 304, 496, 44, '#1b1c20', BRASS, 5)
        symbol(im, 'class/' + n, x + 60, 90, 200, c)
        d.rectangle((x + 60, 350, x + 260, 362), fill=WHITE)
        for k in range(10): d.rectangle((x + 60 + k * 20, 392, x + 75 + k * 20, 406), fill=c if k < 5 + i else '#3d3e42')
    keep(im, 'cards', (1024, 512))

def ledger():
    im, d = ground(768, 512)
    symbol(im, 'key/purse', 40, 30, 60, BRASS); spaced(d, 120, 34, 'STORES', font(44), WHITE, 6); d.line((40, 104, 728, 104), fill=BRASS, width=6)
    for i, n in enumerate(n for n in SYMBOLS if n.startswith('offer/')):
        if i > 4: break
        x, y = 40 + i % 3 * 234, 130 + i // 3 * 182
        cut(d, x, y, 220, 168, 20, PLATE, BRONZE, 4); symbol(im, n, x + 62, y + 20, 96, BRASS); d.rectangle((x + 60, y + 134, x + 160, y + 142), fill=GLINT)
    keep(im, 'ledger', (512, 512))

for draw in (quests, roster, cards, ledger): draw()
