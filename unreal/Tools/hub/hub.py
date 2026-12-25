# The guild's headquarters, modelled in Blender. Dark stone, walnut, steel and old gold, in the shapes of the interface: cut corners and thin gold lines.
#   blender -b --factory-startup -P hub.py -- look out.png [samples] [part]     a picture from where the player looks, or close to one part
#   blender -b --factory-startup -P hub.py -- mirror <folder>/mirror.hdr           what steel and gold mirror
#   blender -b --factory-startup -P hub.py -- out <folder>                      the parts as .fbx and what stands where as places.json, for import_hub.py
# Before that: get_furniture.py, and screens.py into fetch/hub. Metres, the back wall is at y = 6, the player looks from -y.
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bench import *
bpy.ops.wm.read_factory_settings(use_empty=True)
W, BACK, FRONT, TALL = 8.5, 6.0, -7.4, 5.2

# ---------------------------------------------------------------- the floor
to('Floor')
T = 1.25
for i in range(-7, 8):
    for j in range(-6, 6):
        plate([(i * T - T / 2 + .004, j * T + .004), (i * T + T / 2 - .004, j * T + .004), (i * T + T / 2 - .004, j * T + T - .004), (i * T - T / 2 + .004, j * T + T - .004)], -.06, 0, 'stone', bevel=.006, seg=1)
block(0, -.7, -.12, 19, 15, .055, 'black', 0)
# the ring around the war table, let into the floor
TX, TY = 0, -.75
plate(ngon(3.02), -.02, .012, 'black', at(TX, TY), bevel=.006)
for k in range(8):
    a, b = [ngon(r) for r in (2.86, 1.2)]
    P = [a[k], a[(k + 1) % 8], b[(k + 1) % 8], b[k]]
    plate(inset(P, .018), 0, .022, 'slab', at(TX, TY), bevel=.006)
frame(ngon(3.02), .035, 0, .026, 'gold', at(TX, TY), bevel=.005)
frame(ngon(2.93), .022, 0, .019, 'seam', at(TX, TY), bevel=0)
# wood where people sit
LY = 3.55
plate(cut(7.6, 3.5, .45), -.02, .014, 'parquet', at(0, LY), bevel=.004)
frame(cut(7.6, 3.5, .45), .035, 0, .024, 'gold', at(0, LY), bevel=.005)

to('Rug')
plate(cut(3.3, 2.5, .35), .012, .034, 'wool', at(0, LY - .1), bevel=.01)
frame(inset(cut(3.3, 2.5, .35), .16), .022, .03, .0375, 'pale', at(0, LY - .1), bevel=0)
frame(inset(cut(3.3, 2.5, .35), .24), .008, .03, .0375, 'pale', at(0, LY - .1), bevel=0)

# ---------------------------------------------------------------- the walls
to('Walls')
block(0, BACK + .5, 0, 18.6, .1, TALL + .6, 'black', 0) if False else None
for s in (-1, 1): block(s * (W + .35), -.7, -.1, .3, 15, TALL + .6, 'slab', 0)

def rib(x, y, yaw):
    """What carries the roof: a steel fin, wide at the foot, with light in its middle."""
    m = at(x, y, 0, yaw)
    side = [(0, 0), (.62, 0), (.62, .34), (.40, .95), (.34, 2.6), (.40, 4.0), (.78, 5.2), (0, 5.2)]   # away from the wall, up
    for s in (-1, 1):
        plate(side, -.055, .055, 'black', m @ M.Translation((s * .17, 0, 0)) @ M(((0, 0, 1, 0), (-1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1))), bevel=.012)
        edge = [(.62, .34), (.40, .95), (.34, 2.6), (.40, 4.0), (.78, 5.2)]
        pipe([m @ V((s * .17, -a - .004, b)) for a, b in edge], .017, 'gold', 8)
    plate([(0, 0), (.50, 0), (.50, .30), (.30, .95), (.25, 2.6), (.30, 4.0), (.66, 5.2), (0, 5.2)], -.12, .12, 'graph', m @ M(((0, 0, 1, 0), (-1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1))), bevel=.01)
    pipe([m @ V((0, -a - .012, b)) for a, b in ((.30, .98), (.25, 2.6), (.30, 3.95))], .016, 'warm', 8)
    stack(cut(.52, .30, .06), [(0, 0), (0, .20), (.03, .24)], 'steel', m @ at(0, -.55, 0), bevel=.008)

def bay(x0, x1, z0, z1, m, wood=True):
    """One field of the wall between two ribs: a dark plate below, slats of walnut above."""
    w, c = x1 - x0, (x0 + x1) / 2
    plate(cut(w, z1 - z0, .01), -.10, 0, 'black', m @ at(c, 0, (z0 + z1) / 2) @ WALL, bevel=.004)
    P = cut(w - .16, .74, .14); stack(P, [(0, 0), (0, .035), (.012, .045), (.07, .045), (.08, .032)], 'graph', m @ at(c, 0, .62) @ WALL, bevel=.004)
    frame(inset(P, .035), .012, .04, .052, 'gold', m @ at(c, 0, .62) @ WALL, bevel=.003)
    block(c, -.05, 1.08, w, .12, .06, 'graph', .008, m); block(c, -.112, 1.10, w, .012, .02, 'gold', .003, m)
    if wood:
        n = int((w - .1) / .095); s = (w - .1) / n
        for i in range(n): block(x0 + .05 + s * (i + .5), -.03, 1.16, .060, .06, z1 - 1.75, 'walnut', .008, m, turn=False)
    block(c, -.06, z1 - .55, w, .16, .07, 'graph', .008, m); block(c, -.10, z1 - .585, w - .1, .05, .03, 'warm', 0, m)

RIBS = (5.55, 2.55, -.45, -3.45, -6.45)
for s in (-1, 1):
    for y in RIBS: rib(s * (W + .12), y, 90 * s * -1)
    for a, b in zip(RIBS, RIBS[1:]):
        m = at(s * (W + .1), 0, 0, -90 * s); lo, hi = sorted((s * -a, s * -b)); bay(lo + .24, hi - .24, 0, TALL, m)

# the back: field, window, chimney, window, field
for s in (-1, 1): 
    m = at(0, BACK, 0); bay(*(sorted((s * 5.45, s * 8.5))), 0, TALL, m)
    rib(s * 5.35, BACK + .05, 0); rib(s * 2.45, BACK + .05, 0)
block(0, BACK + .10, TALL - .42, 17.4, .5, .6, 'black', .02); block(0, BACK - .16, TALL - .40, 17.4, .03, .05, 'gold', .006)
for s in (-1, 1): block(s * (W + .02), -.7, TALL - .42, .5, 14.4, .6, 'black', .02); block(s * (W - .24), -.7, TALL - .40, .03, 14.4, .05, 'gold', .006)

to('Windows')
for s in (-1, 1):
    c, w = s * 3.9, 2.55
    block(c, BACK + .05, 0, w, .42, .42, 'black', .02); block(c, BACK - .10, .42, w + .04, .62, .06, 'slab', .012); block(c, BACK - .42, .435, w, .014, .03, 'gold', .004)
    for x in (-w / 2 + .05, w / 2 - .05): block(c + x, BACK + .12, .48, .10, .16, 4.3, 'black', .012)
    for x in (-.42, .42): block(c + x, BACK + .12, .48, .055, .12, 4.3, 'black', .01)
    for z in (1.15, 3.55): block(c, BACK + .12, z, w, .10, .055, 'black', .01)
    frame(cut(w - .22, 4.25, .02), .016, 0, .02, 'gold', on_wall(c, BACK + .035, 2.63), bevel=.004)

# ---------------------------------------------------------------- the fire
to('Hearth')
F = BACK - .75   # the front of the chimney
H0, H1, HW = .62, 1.62, 1.55
for s in (-1, 1): plate(cut(.55, .9, .06), .0, TALL, 'slab', at(s * (HW + .275), F + .45), bevel=.015)
block(0, F + .45, 0, HW * 2, .9, H0, 'slab', .015)
z = H1
for h in (1.0, 1.25, 1.27):
    for x in (-1, 0, 1): block(x * (HW * 2 / 3), F + .45 + (.0 if x else -.0), z + .004, HW * 2 / 3 - .008, .9, h - .008, 'slab', .012)
    z += h
block(0, F + .80, H0, HW * 2, .1, H1 - H0, 'coal', 0)
P = cut(HW * 2 + .22, H1 - H0 + .22, .20); m = on_wall(0, F, (H0 + H1) / 2)
frame(P, .14, -.05, .07, 'black', m, bevel=.012); frame(inset(P, -.012), .022, .02, .085, 'gold', m, bevel=.005); frame(inset(P, .125), .014, .02, .08, 'gold', m, bevel=.004)
# the ledge in front of it
stack(cut(5.0, .95, .20), [(0, 0), (0, .34)], 'black', at(0, F - .30), bevel=.015); stack(cut(5.12, 1.05, .22), [(0, .35), (0, .43)], 'slab', at(0, F - .30), bevel=.014)
frame(inset(cut(5.0, .95, .20), -.006), .02, .26, .285, 'gold', at(0, F - .30), bevel=.004); frame(inset(cut(5.0, .95, .20), -.004), .02, .02, .05, 'warm', at(0, F - .30), bevel=0)
# fire on a bed of black stones
stack(cut(HW * 2 - .3, .5, .08), [(0, H0), (.02, H0 + .09), (.05, H0 + .09), (.06, H0 + .05)], 'black', at(0, F + .42), bevel=.006)
for i in range(70):
    r = rnd.uniform(.035, .075); q = at(rnd.uniform(-1.28, 1.28), F + .42 + rnd.uniform(-.17, .17), H0 + .07 + rnd.uniform(0, .05), rnd.uniform(0, 360), rnd.uniform(-40, 40))
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=1, radius=r)
    for v in bm.verts: v.co *= rnd.uniform(.75, 1.15)
    add(bm, 'coal' if i % 3 == 0 else 'black', 0, mw=q, flat=False, smooth=False)

# the sign of the guild over the fire: a sword in a diamond, between two wings
to('Banner')
cz = 3.32; m = on_wall(0, F - .02, cz)
dia = [(0, -1.02), (.80, 0), (0, 1.02), (-.80, 0)]
stack(dia, [(0, -.02), (0, .05), (.02, .07), (.10, .07), (.115, .045)], 'black', m, bevel=.006)
frame(inset(dia, -.014), .034, .01, .095, 'gold', m, bevel=.008); frame(inset(dia, .115), .016, .04, .082, 'gold', m, bevel=.004)
frame(inset(dia, .16), .012, .04, .056, 'seam', m, bevel=0)
def shape(P, levels, mat, mm, **k): return stack(P, levels, mat, mm, **k)
blade = [(0, -.90), (.075, -.74), (.075, .28), (-.075, .28), (-.075, -.74)]
bm = bmesh.new(); lo = [bm.verts.new((x, y, .06)) for x, y in blade]; ridge = [bm.verts.new((0, y, .125)) for y in (-.80, .28)]
for a, b in ((0, 1), ): bm.faces.new((lo[0], lo[1], ridge[0]))
bm.faces.new((lo[1], lo[2], ridge[1], ridge[0])); bm.faces.new((lo[2], lo[3], ridge[1])); bm.faces.new((lo[3], lo[4], ridge[0], ridge[1])); bm.faces.new((lo[4], lo[0], ridge[0])); bm.faces.new(lo[::-1])
add(bm, 'steel', .004, mw=m)
shape([(-.34, .30), (-.28, .25), (0, .29), (.28, .25), (.34, .30), (.30, .40), (.10, .37), (-.10, .37), (-.30, .40)], [(0, .05), (0, .13), (.012, .145)], 'gold', m, bevel=.006)
pipe([(0, .38, .10), (0, .64, .10)], .038, 'hide', 12, mw=m)
for k in range(6): pipe([(math.cos(t) * .041, .40 + k * .04 + t * .003, .10 + math.sin(t) * .041) for t in [2 * pi * i / 14 for i in range(14)]], .006, 'gold', 6, True, m)
turned([(.02, 0), (.062, .02), (.075, .05), (.062, .085), (.02, .10)], 'gold', m @ at(0, .63, .10) @ M.Rotation(-pi / 2, 4, 'X'), 8)
def feather(x, y, l, w, a, h, mat, s):
    """One steel feather: a swept plate with a ridge, gold on its edge."""
    P = []; n = 12
    for i in range(n + 1): t = i / n; P.append((l * t, -w * .5 * math.sin(pi * min(1, t * .9 + .12)) ** .8 + .20 * l * t * t))
    for i in range(n + 1): t = 1 - i / n; P.append((l * t * .97, w * .42 * math.sin(pi * min(1, t * .9 + .12)) ** .8 + .20 * l * t * t + .004))
    mm = m @ M.Diagonal((s, 1, 1, 1)) @ M.Translation((x, y, 0)) @ M.Rotation(math.radians(a), 4, 'Z')
    bm = bmesh.new(); N = n + 1
    A = [bm.verts.new((*P[i], h)) for i in range(N)]; B = [bm.verts.new((*P[2 * n + 1 - i], h)) for i in range(N)]; C = [bm.verts.new(((P[i][0] + P[2 * n + 1 - i][0]) / 2, (P[i][1] + P[2 * n + 1 - i][1]) / 2, h + .045 * math.sin(pi * min(1, i / n * .9 + .1)))) for i in range(N)]
    A0 = [bm.verts.new((v.co.x, v.co.y, h - .03)) for v in A]; B0 = [bm.verts.new((v.co.x, v.co.y, h - .03)) for v in B]
    for i in range(n):
        for q in ((A[i], A[i + 1], C[i + 1], C[i]), (C[i], C[i + 1], B[i + 1], B[i]), (A0[i], A[i], A[i + 1], A0[i + 1]) , (B[i], B0[i], B0[i + 1], B[i + 1]), (A0[i], A0[i + 1], B0[i + 1], B0[i])): bm.faces.new(q)
    add(bm, mat, 0, mw=mm, flat=True)
    pipe([(p[0], p[1], h + .004) for p in P[1:n + 1]], .009, 'gold', 6, mw=mm)
for s in (-1, 1):
    for row, (l0, y0, x0, h, mat) in enumerate(((1.05, .20, .50, .03, 'graph'), (.78, .02, .50, .075, 'steel'))):
        for i in range(5): feather(.80 * (1 - abs(y0 - i * .15) / 1.02) - .16, y0 - i * .15, l0 * (1 - .13 * i), .20 - .012 * i, 34 - i * 11, h - i * .006, mat, s)
    turned([(.02, 0), (.13, 0), (.13, .05), (.10, .08), (.05, .10)], 'gold', m @ at(s * .77, 0, .06), 8)

# ---------------------------------------------------------------- the war table
to('Table')
m = at(TX, TY)
stack(ngon(1.02), [(0, .02), (0, .10), (.05, .13), (.20, .16), (.30, .30), (.33, .46)], 'black', m, bevel=.01)
frame(ngon(1.03), .03, .05, .075, 'gold', m, bevel=.004); frame(ngon(.985), .02, .115, .135, 'seam', m, bevel=0)
stack(ngon(1.42), [(.72, .42), (.60, .52), (.16, .70), (.0, .76), (0, .90), (.02, .92), (.16, .92), (.17, .895)], 'graph', m, bevel=.01)
frame(ngon(1.45), .05, .80, .86, 'gold', m, bevel=.008); frame(ngon(1.27), .024, .90, .932, 'gold', m, bevel=.005)
frame(ngon(1.425), .012, .775, .79, 'seam', m, bevel=0)
plate(ngon(1.25), .88, .90, 'black', m, bevel=0)
for k in range(8):
    q = m @ at(yaw=45 * k + 22.5)
    # a steel bracket on every corner
    P = [(1.50, .70), (1.55, .78), (1.55, .90), (1.50, .955), (1.24, .955), (1.24, .925), (1.40, .925), (1.40, .74), (.90, .54), (.80, .40), (.86, .18), (1.05, .02), (1.16, .02), (1.16, .06), (.98, .22), (.92, .40), (.98, .48)]
    plate(P, -.045, .045, 'steel', q @ M(((1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1))), bevel=.007)
    pipe([q @ V((x, 0, z)) for x, z in ((1.553, .80), (1.553, .90))], .012, 'gold', 8)
    q2 = m @ at(yaw=45 * k); P = [(-.30, 0), (.30, 0), (.40, .20), (-.40, .20)]
    mm = q2 @ M(((0, 0, 1, .985), (1, 0, 0, 0), (0, 1, 0, .545), (0, 0, 0, 1))) @ M.Rotation(math.radians(52), 4, 'X')
    # buttons on the rim
    for i in range(3): block(1.335 - .0, -.10 + i * .10, .915, .045, .06, .014, 'gold' if i == 1 else 'black', .004, q2)
to('Map')
import mathutils.noise as noise
def land(x, y):
    p = V((x * 1.7 + 3.1, y * 1.7 - 1.3, .4)); h = noise.fractal(p, 1.0, 2.1, 5) * .5 + .28 - .30 * (x * x + y * y) ** 1.5
    peak = max(0, 1 - math.hypot(x - .35, y - .30) * 1.9) ** 1.5 * .9; return max(0, h + peak)
bm = bmesh.new(); lay = bm.loops.layers.uv.verify(); R, S = 90, 28; G = []
for i in range(S + 1): r = 1.15 * i / S; G.append([bm.verts.new((math.cos(2 * pi * j / R) * r, math.sin(2 * pi * j / R) * r, .955 + land(math.cos(2 * pi * j / R) * r, math.sin(2 * pi * j / R) * r) * .30)) for j in range(R)] if i else [bm.verts.new((0, 0, .955 + land(0, 0) * .30))])
for j in range(R): bm.faces.new((G[0][0], G[1][j], G[1][(j + 1) % R]))
for i in range(1, S):
    for j in range(R): bm.faces.new((G[i][j], G[i + 1][j], G[i + 1][(j + 1) % R], G[i][(j + 1) % R]))
for f in bm.faces:
    f.smooth = True
    for l in f.loops: l[lay].uv = (l.vert.co.x / 2.3 + .5, (l.vert.co.z - .955) / .30)
add_flat(bm, 'holo', m)

# ---------------------------------------------------------------- the roster: a desk with a screen, and five cards of glass
to('Book')
m = at(-5.35, -1.0, 0, 14)
for s in (-1, 1):
    P = [(.36, 0), (.42, .06), (.12, .50), (.34, .93), (.26, .97), (.02, .56), (-.04, .50), (-.36, .06), (-.42, .06), (-.42, 0)]
    plate(P, -.05, .05, 'black', m @ M.Translation((s * .78, 0, 0)) @ M(((0, 0, 1, 0), (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1))), bevel=.01)
    pipe([m @ V((s * .78 + s * .0, y, z + .004)) for y, z in ((.44, .06), (.13, .50))], .012, 'gold', 8)
block(0, .02, .30, 1.56, .10, .10, 'graph', .012, m)
t = m @ at(0, -.02, .92, 0, 24)
stack(cut(2.10, 1.10, .14), [(0, -.09), (0, -.01), (.015, .0), (.05, .0), (.06, -.015)], 'graph', t, bevel=.007); frame(inset(cut(2.10, 1.10, .14), -.008), .03, -.05, -.02, 'gold', t, bevel=.006); frame(inset(cut(2.10, 1.10, .14), .052), .012, -.02, .006, 'gold', t, bevel=.003)
picture(1.94, .97, 'roster', t @ M.Translation((0, 0, -.004)))
b = m @ at(0, .62, 0)
stack(cut(2.3, .34, .08), [(0, .0), (0, .10), (.02, .12)], 'black', b, bevel=.008); frame(inset(cut(2.3, .34, .08), -.006), .016, .06, .08, 'gold', b, bevel=.003); block(0, 0, .115, 2.05, .05, .02, 'warm', 0, b)
for i in range(5):
    q = b @ at((i - 2) * .44, 0, 1.02 + .0, 0) @ WALL; frame(cut(.40, .74, .07), .012, -.008, .012, 'gold', q, bevel=.003)
    picture(.385, .725, 'cards', q @ M.Translation((0, 0, .004)), (i / 5 + .004, i / 5 + .196)); block((i - 2) * .44, 0, .12, .05, .03, .54, 'steel', .006, b)

# ---------------------------------------------------------------- quests, on the wall
to('Board')
m = on_wall(-6.95, BACK - .16, 2.28); P = cut(2.55, 1.74, .22)
stack(P, [(0, -.10), (0, .03), (.02, .05), (.07, .05), (.08, .03)], 'black', m, bevel=.008); frame(inset(P, -.012), .032, -.02, .035, 'gold', m, bevel=.007); frame(inset(P, .075), .012, .02, .058, 'gold', m, bevel=.003)
bm = bmesh.new(); lay = bm.loops.layers.uv.verify(); f = bm.faces.new([bm.verts.new((x, y, .034)) for x, y in inset(P, .08)])
for l in f.loops: l[lay].uv = (l.vert.co.x / 2.39 + .5, l.vert.co.y / 1.593 + .5)
add_flat(bm, 'quests', m)
for s in (-1, 1): block(-6.95 + s * .8, BACK - .06, 1.0, .12, .10, 2.6, 'graph', .01)

# ---------------------------------------------------------------- the strongbox
to('Chest')
m = at(6.75, 4.15, 0, -16)
stack(cut(2.5, 1.65, .28), [(0, 0), (0, .13), (.02, .15)], 'black', m, bevel=.01); frame(inset(cut(2.5, 1.65, .28), -.006), .02, .09, .115, 'gold', m, bevel=.004); frame(inset(cut(2.5, 1.65, .28), .09), .018, .14, .156, 'seam', m, bevel=0)
# seen from the side: six corners, the lid begins at .72
def side(P, x0, x1, mat, mm=m, **k): return plate(P, x0, x1, mat, mm @ M(((0, 0, 1, 0), (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1))), **k)
body = [(-.46, .17), (.46, .17), (.54, .30), (.54, .72), (-.54, .72), (-.54, .30)]; lid = [(-.55, .745), (.55, .745), (.55, .90), (.36, 1.14), (-.36, 1.14), (-.55, .90)]
side(body, -.88, .88, 'graph', bevel=.014); side(lid, -.89, .89, 'graph', bevel=.014); side(inset(body, .02), -.86, .86, 'seam', m @ at(0, 0, .015), bevel=0)
for x in (-.90, -.42, .42, .90):
    w = .075 if abs(x) > .8 else .06
    side(inset(body, -.03), x - w, x + w, 'black', bevel=.01); side(inset(lid, -.03), x - w, x + w, 'black', bevel=.01)
    for q in (body, lid):
        for e in (-w, w): 
            R_ = inset(q, -.032); pipe([m @ V((x + e, p[0], p[1])) for p in (R_ if q is lid else R_)], .010, 'gold', 6, True)
for x in (-.66, .66):   # plates between the bands
    P = cut(.30, .34, .06); mm = m @ at(x, -.54, .51) @ WALL; stack(P, [(0, 0), (0, .02), (.01, .03)], 'steel', mm, bevel=.004); frame(inset(P, .04), .008, .02, .036, 'gold', mm, bevel=.002)
P = cut(.58, .50, .12); mm = m @ at(0, -.55, .70) @ WALL; stack(P, [(0, -.02), (0, .05), (.02, .07)], 'black', mm, bevel=.008); frame(inset(P, .03), .018, .04, .082, 'gold', mm, bevel=.004)
dd = [(0, -.13), (.13, 0), (0, .13), (-.13, 0)]; stack(dd, [(0, .06), (0, .09), (.03, .11)], 'gold', mm, bevel=.004); stack(inset(dd, .035), [(0, .09), (.03, .125)], 'warm', mm, bevel=0)
for s in (-1, 1): pipe([m @ V((s * (.98 + .10 * math.sin(pi * i / 10)), -.20 + .40 * i / 10, .58)) for i in range(11)], .026, 'steel', 10); [block(s * .98, y, .53, .07, .08, .10, 'gold', .01, m) for y in (-.2, .2)]
P = cut(.62, 1.0, .1); 

# ---------------------------------------------------------------- the quartermaster: a counter, and weapons on the wall
to('Stall')
m = at(5.55, -1.35, 0, -14)
P = cut(2.75, .84, .20)
stack(P, [(.05, 0), (.05, .10), (0, .12), (0, .92)], 'black', m, bevel=.012); stack(inset(P, -.06), [(0, .93), (0, .985), (.012, .995)], 'walnut', m, bevel=.008); frame(inset(P, -.068), .014, .945, .965, 'gold', m, bevel=.003)
frame(inset(P, .046), .012, .03, .06, 'warm', m, bevel=0)
for i in range(3):
    mm = m @ at((i - 1) * .78, -.42, .53) @ WALL; Q = cut(.70, .62, .12); stack(Q, [(0, 0), (0, .022), (.012, .032), (.06, .032), (.07, .02)], 'graph', mm, bevel=.004); frame(inset(Q, .03), .010, .028, .040, 'gold', mm, bevel=.002)
dd = [(0, -.17), (.17, 0), (0, .17), (-.17, 0)]; mm = m @ at(0, -.42, .53) @ WALL; frame(dd, .025, .02, .05, 'gold', mm, bevel=.004); stack(inset(dd, .06), [(0, .02), (.03, .05)], 'gold', mm, bevel=.003)
top = m @ at(0, 0, .995)
q = top @ at(-.85, .02, .17, 6, 58); stack(cut(.66, .46, .06), [(0, -.03), (0, 0), (.02, .005)], 'graph', q, bevel=.005); frame(inset(cut(.66, .46, .06), .02), .008, 0, .012, 'gold', q, bevel=.002); picture(.60, .40, 'ledger', q @ M.Translation((0, 0, .008))); block(-.85, .10, 0, .22, .20, .06, 'black', .008, top)
def bottle(x, y, r, h, light, mm):
    q = mm @ at(x, y); turned([(r * .7, 0), (r, .015), (r, h * .42), (r * .75, h * .58), (r * .34, h * .68)], light, q, 12, .002); turned([(r * .40, h * .66), (r * .40, h * .86), (r * .52, h * .88), (r * .52, h), (r * .2, h * 1.02)], 'gold', q, 12, .002)
    for w in (0, 1, 2, 3): pipe([q @ V((math.cos(w * pi / 2) * a, math.sin(w * pi / 2) * a, z)) for a, z in ((r * 1.04, 0), (r * 1.04, h * .42), (r * .8, h * .58), (r * .4, h * .68))], .006, 'gold', 6)
stack(cut(.86, .30, .05), [(0, 0), (0, .03)], 'black', top @ at(.05, .12), bevel=.005)
for i, c in enumerate(('red', 'blue', 'green', 'violet', 'red')): bottle(-.27 + i * .16, .12, .062, .27, c, top @ at(0, 0, .03))
r2 = random.Random(3)
for i in range(46):   # gold, in small towers and a few loose ones
    k = i // 7; q = top @ at(.72 + (k % 3) * .10 + r2.uniform(-.006, .006), -.14 + (k // 3) * .11, (i % 7) * .0125) if i < 40 else top @ at(.62 + r2.random() * .4, -.28 + r2.random() * .1, 0)
    turned([(.040, 0), (.043, .003), (.043, .009), (.040, .012)], 'gold', q, 14, 0)
stack(cut(.44, .30, .05), [(0, 0), (0, .17), (.02, .19)], 'graph', top @ at(1.02, .18, 0, 8), bevel=.008); frame(cut(.45, .31, .05), .02, .10, .125, 'gold', top @ at(1.02, .18, 0, 8), bevel=.003)

to('Rack')
m = at(6.97, BACK - .12)
P = cut(2.6, 2.35, .2); mm = m @ at(0, -.02, 2.86) @ WALL
stack(P, [(0, 0), (0, .06), (.02, .08), (.08, .08), (.09, .05)], 'black', mm, bevel=.008); frame(inset(P, -.01), .03, .02, .07, 'gold', mm, bevel=.006); frame(inset(P, .10), .014, .05, .062, 'warm', mm, bevel=0)
def sword(mm, l=1.5, w=.055):
    P = [(0, 0), (w, .14), (w * 1.05, l), (-w * 1.05, l), (-w, .14)]; stack(P, [(0, 0), (w * .5, .022)], 'steel', mm, bevel=.002); stack([(-.17, l), (0, l - .02), (.17, l), (.14, l + .06), (-.14, l + .06)], [(0, -.02), (0, .04)], 'gold', mm, bevel=.006)
    pipe([(0, l + .05, .01), (0, l + .30, .01)], .022, 'hide', 8, mw=mm); turned([(.015, 0), (.042, .015), (.042, .045), (.015, .06)], 'gold', mm @ at(0, l + .29, .01) @ M.Rotation(-pi / 2, 4, 'X'), 8)
def axe(mm):
    pipe([(0, -.85, .02), (0, .85, .02)], .026, 'walnut', 8, mw=mm)
    for s in (-1, 1):
        P = [(s * .02, .48), (s * .14, .50), (s * .30, .30), (s * .37, .52), (s * .37, .72), (s * .30, .92), (s * .14, .74), (s * .02, .76)]; P = P if s > 0 else P[::-1]; stack(P, [(0, -.02), (0, .035), (.035, .055)], 'steel', mm, bevel=.004)
    stack(cut(.13, .36, .03, mid=(0, .62)), [(0, -.03), (0, .07)], 'gold', mm, bevel=.006); turned([(.02, 0), (.04, .02), (.02, .07)], 'gold', mm @ at(0, .84, .02) @ M.Rotation(-pi / 2, 4, 'X'), 8)
def shield(mm):
    P = [(0, -.62), (.22, -.44), (.40, -.10), (.42, .34), (.24, .42), (0, .52), (-.24, .42), (-.42, .34), (-.40, -.10), (-.22, -.44)]
    stack(P, [(0, 0), (0, .03), (.03, .05), (.06, .05), (.07, .035), (.26, .10)], 'graph', mm, bevel=.006); frame(inset(P, -.01), .035, 0, .062, 'gold', mm, bevel=.008); stack([(0, -.18), (.12, .02), (0, .22), (-.12, .02)], [(0, .08), (0, .11), (.04, .14)], 'gold', mm, bevel=.005)
q = mm @ M.Translation((0, 0, .11))
sword(q @ at(-.92, -.95)); sword(q @ at(-.62, -.88), 1.35, .05); shield(q @ at(.02, .40)); axe(q @ at(.80, .0)); 
for y in (-.75, -.35): sword(q @ at(-.36, y, 0) @ M.Rotation(-pi / 2, 4, 'Z'), .52, .035)

# ---------------------------------------------------------------- where people sit
def sofa(m, w=2.25):
    stack(cut(w, .92, .10), [(0, .10), (0, .20)], 'black', m, bevel=.01); frame(inset(cut(w, .92, .10), -.006), .014, .145, .165, 'gold', m, bevel=.003)
    for x in (-1, 1):
        for y in (-1, 1): block(x * (w / 2 - .16), y * .34, 0, .05, .05, .11, 'gold', .006, m)
    cushion(w - .02, .26, .62, 'leather', m @ at(0, .36, .50, 0, -7), .22, .03)
    for s in (-1, 1): cushion(.24, .88, .46, 'leather', m @ at(s * (w / 2 - .12), -.01, .42), .25, .04)
    n = 2; c = (w - .50) / n
    for i in range(n): cushion(c - .01, .66, .24, 'leather', m @ at((i - (n - 1) / 2) * c, -.09, .33), .28, .22); cushion(c - .03, .19, .44, 'leather', m @ at((i - (n - 1) / 2) * c, .20, .62, 0, -12) , .32, .06)
to('Sofas')
for s in (-1, 1): sofa(at(s * 2.55, LY - .15, .014, -90 * s))
to('Lounge')
m = at(0, LY - .1, .036)
stack(cut(1.45, .82, .14), [(0, .30), (0, .345), (.01, .355)], 'slab', m, bevel=.007); frame(cut(1.47, .84, .145), .016, .305, .33, 'gold', m, bevel=.003); stack(cut(.95, .42, .09), [(0, 0), (.04, .30)], 'black', m, bevel=.01)
haven('chess_set', .30, LY - .08, .39, 25, 1); haven('brass_goblets', -.42, LY - .02, .39, 0, 1)

# lamps on a foot, to the left and right of the windows' ribs
to('Lamps')
def stand(x, y, h=1.75):
    m = at(x, y); stack(ngon(.17), [(0, 0), (0, .03), (.06, .05)], 'black', m, bevel=.004); pipe([(0, 0, .04), (0, 0, h)], .016, 'gold', 8, mw=m)
    for k in range(4): q = m @ at(yaw=45 + 90 * k); pipe([q @ V((r, 0, z)) for r, z in ((.02, h - .42), (.13, h - .30), (.13, h + .06), (.02, h + .16))], .010, 'gold', 6)
    turned([(.06, h - .30), (.085, h - .26), (.085, h), (.06, h + .04)], 'warm', m, 16, .01); turned([(.03, h + .13), (.05, h + .15), (.02, h + .20)], 'gold', m, 12)
STANDS = ((-3.95, 4.95), (3.95, 4.95), (-7.75, -4.6), (7.75, -4.6))
for x, y in STANDS: stand(x, y)

# things around the edge
to('Edge')
def trough(x, y, w, d, yaw):
    m = at(x, y, 0, yaw); stack(cut(w, d, .10), [(0, 0), (0, .50), (.03, .50), (.03, .44)], 'black', m, bevel=.01); frame(inset(cut(w, d, .10), -.006), .014, .40, .42, 'gold', m, bevel=.003)
haven('steel_frame_shelves_03', -8.05, 1.55, 0, 90, 1.0)
for y, z in ((.95, 1.16), (2.1, .66), (2.1, 1.52)): haven('book_encyclopedia_set_01', -8.02, y, z, 90, 1.1)
haven('bronze_whale_statue', -8.02, 1.2, 2.31, 60, 1.05)
haven('modern_wooden_cabinet', 8.0, 1.35, 0, -90, 1.0)
haven('mid_century_lounge_chair', -5.9, -4.35, 0, 140, 1.15)
haven('mid_century_lounge_chair', 5.9, -4.35, 0, -140, 1.15)
haven('potted_plant_01', -7.9, 4.85, 0, 0, 1.0)
haven('potted_plant_02', 7.85, 2.75, 0, 40, 1.0)
haven('potted_plant_02', -7.75, -2.7, 0, 0, 1.0)

# ---------------------------------------------------------------- outside: mountains in the evening, far below
to('Far')
bm = bmesh.new(); NX, NY = 260, 130; G = []
for j in range(NY + 1):
    row = []
    for i in range(NX + 1):
        x, y = (i / NX - .5) * (180 + 420 * j / NY), 45 + (j / NY) ** 1.3 * 380; far = j / NY
        h = noise.ridged_multi_fractal(V((x * .0085 + 5, y * .0085, 3.3)), .95, 2.15, 7, 1.0, 2.0); row.append(bm.verts.new((x, y, -110 + h * 30 + far * 62)))
    G.append(row)
for j in range(NY):
    for i in range(NX): bm.faces.new((G[j][i], G[j][i + 1], G[j + 1][i + 1], G[j + 1][i]))
for f in bm.faces: f.smooth = True
add_flat(bm, 'far', M.Identity(4))

# ---------------------------------------------------------------- light
lamp('Fire', 0, F - .55, 1.15, 'ff9a50', 42, 11, .35, True)
lamp('TableLight', TX, TY, 1.6, '7cc8ff', 5, 4, .5)
for s in (-1, 1):
    for y in (4.05, 1.05, -1.95, -4.95): lamp('WallLight', s * (W - .45), y, 3.9, 'ffc48a', 9, 6.5, .4)
for x, y in STANDS: lamp('StandLight', x, y - .1, 1.75, 'ffbe82', 7, 4.5, .12)
lamp('Ceiling', TX, TY - .6, 7.6, 'fff0e2', 320, 14, .5, True, (TX, TY, 0, 30))
lamp('BoxLight', 5.9, 2.2, 5.0, 'ffd9a8', 130, 7, .3, True, (6.75, 4.15, .6, 24))
lamp('DeskLight', -5.6, -2.6, 5.0, 'ffd9a8', 110, 7, .3, True, (-5.75, -.9, .8, 26))
lamp('StallLight', 5.8, -3.1, 5.0, 'ffd9a8', 130, 7, .3, True, (6.05, -1.3, .9, 28))
lamp('RackLight', 6.8, 4.2, 5.0, 'ffe2bd', 190, 6, .3, False, (6.95, 6, 2.7, 36))
lamp('BoardLight', -6.9, 4.6, 4.9, 'ffd9a8', 25, 6, .3, False, (-6.95, 6, 2.2, 32))
lamp('SignLight', 0, 3.2, 5.1, 'ffe6c8', 210, 6, .3, False, (0, 5.3, 3.3, 24))

# ---------------------------------------------------------------- what to do with it
EYE, AIM, FOV = (0, -12.6, 7.7), (0, 1.0, 1.05), 60
def setup(samples):
    s = bpy.context.scene; s.render.engine = 'CYCLES'; c = bpy.context.preferences.addons['cycles'].preferences
    try: c.compute_device_type = 'HIP'; c.get_devices(); [setattr(d, 'use', d.type == 'HIP') for d in c.devices]; s.cycles.device = 'GPU'
    except Exception as e: print('no card', e)
    s.cycles.samples = samples; s.cycles.use_denoising = True; s.cycles.max_bounces = 5; s.render.resolution_x, s.render.resolution_y = 1600, 900
    w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.10, .14, .24, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 1.0
    s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'; s.view_settings.exposure = 1.7
    return s
def look(path, samples, close=None):
    s = setup(samples)
    eye, aim, fov = EYE, AIM, FOV
    if close:
        P = [o.matrix_world @ V(c) for o in PARTS[close] for c in o.bound_box]; lo = V([min(p[i] for p in P) for i in range(3)]); hi = V([max(p[i] for p in P) for i in range(3)]); aim = (lo + hi) / 2; d = (hi - lo).length * 1.25; eye = aim + V((-.25, -1, .62)).normalized() * d; fov = 40
    c = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', c); s.collection.objects.link(o); s.camera = o; c.angle = math.radians(fov); c.clip_end = 2000; o.location = eye; o.rotation_euler = (V(aim) - V(eye)).to_track_quat('-Z', 'Y').to_euler()
    for x, z, w_, h in ((-.7, 1.05, .7, .7), (0, 1.0, .9, .6), (.75, 1.1, .6, .9)):   # flames for the preview
        bm = bmesh.new(); P = [(-w_ / 2, 0), (w_ / 2, 0), (w_ * .3, h * .45), (0, h), (-w_ * .3, h * .4)]; bm.faces.new([bm.verts.new((x + a, F + .42, H0 + .1 + b)) for a, b in P]); to('Preview'); add_flat(bm, 'fire', M.Identity(4))
    s.render.filepath = path; bpy.ops.render.render(write_still=True)

def out(folder):
    tris = 0
    for name, L_ in PARTS.items():
        bpy.ops.object.select_all(action='DESELECT'); dep = bpy.context.evaluated_depsgraph_get()
        for o in L_: o.select_set(True)
        bpy.context.view_layer.objects.active = L_[0]; bpy.ops.object.convert(target='MESH'); bpy.ops.object.join(); o = bpy.context.view_layer.objects.active; o.name = 'SM_Hub_' + name
        o.data.calc_loop_triangles(); tris += len(o.data.loop_triangles); print('PART', name, len(o.data.loop_triangles), [m.name for m in o.data.materials])
        bpy.ops.export_scene.fbx(filepath=f'{folder}/SM_Hub_{name}.fbx', use_selection=True, object_types={'MESH'}, mesh_smooth_type='OFF', use_tspace=False, colors_type='LINEAR', bake_anim=False, axis_forward='-Z', axis_up='Y', apply_unit_scale=True, apply_scale_options='FBX_SCALE_NONE')
    json.dump(dict(places=PLACES, lamps=LAMPS, eye=EYE, aim=AIM, fov=FOV, fire=(0, -(F + .42), H0 + .1)), open(folder + '/places.json', 'w'), indent=1); print('ALL', tris)

def mirror(path):
    """The room as it looks around itself, with a roof the player never sees. Steel and gold mirror it in the game, and it is the light between the lamps."""
    to('Roof'); block(0, -.7, TALL + .5, 19, 15, .2, 'black', 0)
    for x in (-5.2, -2.6, 2.6, 5.2): block(x, -.7, TALL + .3, .16, 12, .2, 'warm', 0)
    for y in (-4.6, 3.2): block(0, y, TALL + .3, 15, .16, .2, 'warm', 0)
    block(0, FRONT - .6, -.1, 19, .2, TALL + .7, 'graph', 0); block(0, FRONT - .3, 1.6, 15, .1, 3.2, 'soft', 0)   # behind the player it is bright, or whatever faces them would be black
    s = setup(256); s.render.resolution_x, s.render.resolution_y = 1024, 512
    c = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', c); s.collection.objects.link(o); s.camera = o; c.type = 'PANO'; c.panorama_type = 'EQUIRECTANGULAR'; o.location = (0, -2.6, 1.7); o.rotation_euler = (pi / 2, 0, 0)
    s.render.image_settings.file_format = 'HDR'; s.render.filepath = path; bpy.ops.render.render(write_still=True)

args = sys.argv[sys.argv.index('--') + 1:]
if args[0] == 'look': look(args[1], int(args[2]) if len(args) > 2 else 64, args[3] if len(args) > 3 else None)
elif args[0] == 'mirror': mirror(args[1])
else: out(args[1])
