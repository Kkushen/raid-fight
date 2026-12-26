# The workbench for hub.py: shapes with rubbed edges, and materials to look at them with. Metres, back wall towards +y.
# The colour of every corner says: red, an edge that gets rubbed. Green, a number of its own for each piece, so that no two look the same.
import bpy, bmesh, math, random, os, sys
from mathutils import Vector as V, Matrix as M
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from looks import SOLID, LIGHT, SCREEN
FETCH = os.path.abspath(HERE + '/../../../fetch') + '/'
pi = math.pi
rnd = random.Random(7)
PARTS = {}
part = ['Room']

def lin(h): return tuple((lambda x: x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4)(int(h[i:i + 2], 16) / 255) for i in (0, 2, 4))

def to(name):
    """Everything made from now on belongs to this part."""
    part[0] = name

MATERIALS = {}
def paint(name):
    if name in MATERIALS: return MATERIALS[name]
    m = MATERIALS[name] = bpy.data.materials.new(name); m.use_nodes = True
    n, L = m.node_tree.nodes, m.node_tree.links.new
    b = n['Principled BSDF']
    def node(kind, **k):
        x = n.new('ShaderNode' + kind)
        for a, v in k.items(): setattr(x, a, v)
        return x
    def math_(op, a, c):
        x = node('Math', operation=op, use_clamp=True)
        for i, v in enumerate((a, c)): L(v, x.inputs[i]) if hasattr(v, 'links') else setattr(x.inputs[i], 'default_value', v)
        return x.outputs[0]
    def mix(f, a, c, kind='MIX'):
        x = node('Mix', data_type='RGBA', blend_type=kind)
        for i, v in ((0, f), (6, a), (7, c)): L(v, x.inputs[i]) if hasattr(v, 'links') else setattr(x.inputs[i], 'default_value', v if i == 0 else tuple(v) + (1,))
        return x.outputs[2]
    if name in LIGHT:
        c, power = LIGHT[name]; b.inputs['Base Color'].default_value = (0, 0, 0, 1); b.inputs['Emission Color'].default_value = lin(c) + (1,); b.inputs['Emission Strength'].default_value = power
    elif name in SCREEN:
        t = node('TexImage'); t.image = bpy.data.images.load(FETCH + 'hub/' + SCREEN[name][0]); L(t.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = SCREEN[name][1]
        b.inputs['Base Color'].default_value = (.01, .01, .01, 1); b.inputs['Roughness'].default_value = .15
    elif name == 'holo': b.inputs['Emission Color'].default_value = (.1, .6, 1, 1); b.inputs['Emission Strength'].default_value = .25; b.inputs['Alpha'].default_value = .5
    elif name == 'fire': b.inputs['Emission Color'].default_value = (1, .3, .05, 1); b.inputs['Emission Strength'].default_value = 14
    elif name == 'coal': b.inputs['Base Color'].default_value = (.02, .015, .01, 1); b.inputs['Emission Color'].default_value = (1, .2, .03, 1); b.inputs['Emission Strength'].default_value = 1.5
    elif name == 'far': b.inputs['Base Color'].default_value = (.03, .045, .08, 1); b.inputs['Emission Color'].default_value = (.03, .06, .12, 1); b.inputs['Emission Strength'].default_value = 1
    else:
        k = SOLID[name]; uv = node('UVMap'); uv.uv_map = 'UVMap'; mp = node('Mapping'); mp.inputs['Scale'].default_value = (1 / k['size'],) * 3; L(uv.outputs[0], mp.inputs[0])
        d = FETCH + 'polyhaven/' + k['picture'] + '/' + k['picture']
        pics = []
        for kind in ('diffuse', 'arm', 'nor_dx'):
            t = node('TexImage'); f = next(d + '_' + kind + e for e in ('.jpg', '.png') if os.path.exists(d + '_' + kind + e)); t.image = bpy.data.images.load(f, check_existing=True)
            if kind != 'diffuse': t.image.colorspace_settings.name = 'Non-Color'
            L(mp.outputs[0], t.inputs[0]); pics.append(t.outputs[0])
        vc = node('VertexColor'); vc.layer_name = 'Col'; sp = node('SeparateColor'); L(vc.outputs[0], sp.inputs[0])
        bw = node('RGBToBW'); L(pics[0], bw.inputs[0]); sa = node('SeparateColor'); L(pics[1], sa.inputs[0])
        lum = math_('MULTIPLY', bw.outputs[0], 2.4); grey = node('CombineColor'); [L(lum, grey.inputs[i]) for i in range(3)]
        own = mix(1.0, pics[0], (2.0, 2.0, 2.0), 'MULTIPLY')
        tint = lin(k['tint'])
        base = mix(k['keep'], mix(1.0, tint, grey.outputs[0], 'MULTIPLY'), mix(1.0, tuple(min(1, x * 1.6) for x in tint), own, 'MULTIPLY'))
        own_ = math_('ADD', math_('MULTIPLY', sp.outputs[1], .35), .72); g2 = node('CombineColor'); [L(own_, g2.inputs[i]) for i in range(3)]
        base = mix(1.0, base, g2.outputs[0], 'MULTIPLY')
        worn = math_('MULTIPLY', math_('MULTIPLY', sp.outputs[0], k['wear']), math_('ADD', bw.outputs[0], .55))
        L(mix(worn, base, lin(k['edge'])), b.inputs['Base Color'])
        r = node('MapRange'); L(sa.outputs[1], r.inputs[0]); r.inputs[1].default_value = .2; r.inputs[2].default_value = .9; r.inputs[3].default_value, r.inputs[4].default_value = k['rough']
        L(r.outputs[0], b.inputs['Roughness']); b.inputs['Metallic'].default_value = k['metal']
        nm = node('NormalMap'); nm.uv_map = 'UVMap'; nm.inputs['Strength'].default_value = k['bump']; fl = node('RGBCurve') if False else None; L(pics[2], nm.inputs['Color']); L(nm.outputs[0], b.inputs['Normal'])
    return m

def pictured(bm):
    """Where the pictures lie. The name has to be the one the materials above ask for."""
    u = bm.loops.layers.uv; return u.active or u.new('UVMap')

def add(bm, mat, bevel=.008, seg=2, mw=None, angle=28, turn=False, flat=True, uv=None, smooth=True):
    """Rounds the edges, marks them, lays the pictures on and puts the piece into the room. uv: 'keep' if the piece has its own."""
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    col = bm.loops.layers.color.new('Col'); lay = pictured(bm)
    own = rnd.random(); shift = V((rnd.random() * 7, rnd.random() * 7))
    rubbed = set()
    if bevel:
        E = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(angle)]
        if E: rubbed = set(bmesh.ops.bevel(bm, geom=E, offset=bevel, segments=seg, profile=.5, affect='EDGES', clamp_overlap=True)['faces'])
    bm.normal_update()
    for f in bm.faces:
        f.smooth = smooth
        n = f.normal; a = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            l[col] = (1 if f in rubbed else 0, own, 0, 1)
            if uv != 'keep':
                p = l.vert.co; q = V((p.y, p.z)) if a == 0 else V((p.x, p.z)) if a == 1 else V((p.x, p.y))
                l[lay].uv = (V((q.y, q.x)) if turn else q) + shift
    if mw: bm.transform(mw)
    if mw and mw.determinant() < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    me = bpy.data.meshes.new(mat); bm.to_mesh(me); bm.free(); me.materials.append(paint(mat))
    o = bpy.data.objects.new(part[0], me); bpy.context.scene.collection.objects.link(o)
    if flat and smooth: w = o.modifiers.new('w', 'WEIGHTED_NORMAL'); w.keep_sharp = False; w.weight = 80
    PARTS.setdefault(part[0], []).append(o)
    return o

def at(x=0, y=0, z=0, yaw=0, tilt=0, roll=0): return M.Translation((x, y, z)) @ M.Rotation(math.radians(yaw), 4, 'Z') @ M.Rotation(math.radians(tilt), 4, 'X') @ M.Rotation(math.radians(roll), 4, 'Y')
WALL = M.Rotation(pi / 2, 4, 'X')       # a drawing on the ground becomes one on a wall that looks towards -y
def on_wall(x, y, z, yaw=0): return at(x, y, z, yaw) @ WALL

def area(P): return sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(P, P[1:] + P[:1])) / 2
def inset(P, d):
    if abs(d) < 1e-9: return [tuple(p) for p in P]
    s = 1 if area(P) > 0 else -1; out = []; n = len(P)
    for i in range(n):
        a, b, c = V(P[i - 1]), V(P[i]), V(P[(i + 1) % n]); u, v = (b - a).normalized(), (c - b).normalized()
        n1, n2 = V((-u.y, u.x)) * s, V((-v.y, v.x)) * s; k = n1 + n2; k = k / max(.15, k.dot(n1)); out.append(tuple(b + k * d))
    return out
def cut(w, h, c, every=True, mid=(0, 0)):
    """A rectangle with cut corners: all four, or the upper left and the lower right."""
    x, y = w / 2, h / 2; e = c if every else 0
    P = [(-x + e, -y), (x - c, -y), (x, -y + c), (x, y - e), (x - e, y), (-x + c, y), (-x, y - c), (-x, -y + e)]
    Q = []
    for p in P:
        p = (p[0] + mid[0], p[1] + mid[1])
        if not Q or (V(p) - V(Q[-1])).length > 1e-5: Q.append(p)
    if (V(Q[0]) - V(Q[-1])).length < 1e-5: Q.pop()
    return Q
def ngon(r, n=8, turn=None): t = pi / n if turn is None else math.radians(turn); return [(math.cos(t + 2 * pi * i / n) * r, math.sin(t + 2 * pi * i / n) * r) for i in range(n)]

def stack(P, levels, mat, mw=None, **k):
    """An outline that rises in steps. levels: (how far in, how high)"""
    bm = bmesh.new(); G = [[bm.verts.new((p[0], p[1], h)) for p in inset(P, i)] for i, h in levels]; n = len(P)
    for a, b in zip(G, G[1:]):
        for j in range(n): bm.faces.new((a[j], a[(j + 1) % n], b[(j + 1) % n], b[j]))
    bm.faces.new(G[0][::-1]); bm.faces.new(G[-1])
    return add(bm, mat, mw=mw, **k)
def plate(P, lo, hi, mat, mw=None, **k): return stack(P, [(0, lo), (0, hi)], mat, mw, **k)
def block(x, y, z, w, d, h, mat, bevel=.008, mw=None, **k):
    X, Y = w / 2, d / 2
    return stack([(x - X, y - Y), (x + X, y - Y), (x + X, y + Y), (x - X, y + Y)], [(0, z), (0, z + h)], mat, mw, bevel=min(bevel, w * .3, d * .3, h * .3), **k)
def frame(P, wide, lo, hi, mat, mw=None, **k):
    """A ring along an outline."""
    bm = bmesh.new(); Q = inset(P, wide); n = len(P)
    r = [[bm.verts.new((p[0], p[1], h)) for p in S] for S, h in ((P, lo), (P, hi), (Q, hi), (Q, lo))]
    for a in range(4):
        for j in range(n): bm.faces.new((r[a][j], r[a][(j + 1) % n], r[(a + 1) % 4][(j + 1) % n], r[(a + 1) % 4][j]))
    return add(bm, mat, mw=mw, **k)
def turned(prof, mat, mw=None, n=32, bevel=.004, **k):
    bm = bmesh.new(); G = [[bm.verts.new((math.cos(2 * pi * i / n) * r, math.sin(2 * pi * i / n) * r, z)) for i in range(n)] for r, z in prof]
    for a, b in zip(G, G[1:]):
        for j in range(n): bm.faces.new((a[j], a[(j + 1) % n], b[(j + 1) % n], b[j]))
    bm.faces.new(G[0][::-1]); bm.faces.new(G[-1])
    return add(bm, mat, mw=mw, bevel=bevel, angle=35, **k)
def pipe(P, r, mat, n=10, close=False, mw=None, thin=None):
    P = [V(p) for p in P]; bm = bmesh.new(); G = []; N = len(P); up = None
    for i, p in enumerate(P):
        a = P[i - 1] if i or close else p; b = P[(i + 1) % N] if i < N - 1 or close else p; d = (b - a).normalized()
        s = d.orthogonal().normalized() if up is None else (up - d * up.dot(d)).normalized(); up = s; t = d.cross(s); q = r * (thin(i / (N - 1)) if thin else 1)
        G.append([bm.verts.new(p + (s * math.cos(w) + t * math.sin(w)) * q) for w in [2 * pi * j / n for j in range(n)]])
    for i in range(N if close else N - 1):
        for j in range(n): bm.faces.new((G[i][j], G[i][(j + 1) % n], G[(i + 1) % N][(j + 1) % n], G[(i + 1) % N][j]))
    if not close: bm.faces.new(G[0]); bm.faces.new(G[-1])
    return add(bm, mat, mw=mw, bevel=0, flat=False)
def cushion(w, d, h, mat, mw=None, soft=.35, puff=.12):
    """A cushion: a box that is full in the middle, with a seam around it."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=2); bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=9, use_grid_fill=True)
    e = 2 / max(.05, soft)
    for v in bm.verts:
        c = v.co; s = max(abs(c.x), abs(c.y), abs(c.z)); q = c.copy(); l = (abs(q.x) ** e + abs(q.y) ** e + abs(q.z) ** e) ** (1 / e); q = q * (s / l)
        full = 1 + puff * (1 - (c.x * c.x)) * (1 - (c.y * c.y)); v.co = V((q.x * w / 2, q.y * d / 2, q.z * h / 2 * full))
    o = add(bm, mat, mw=mw, bevel=0, flat=False)
    e = 2 / max(.05, soft); ring = []
    for i in range(48):
        a = 2 * pi * i / 48; x, y = math.cos(a), math.sin(a); l = (abs(x) ** e + abs(y) ** e) ** (1 / e); ring.append((x / l * w / 2 * 1.004, y / l * d / 2 * 1.004, 0))
    pipe(ring, .010, mat, 6, True, mw)
    return o
def picture(w, h, mat, mw, u=(0, 1), v=(0, 1), thick=.012):
    """A flat picture, upright on its own plane."""
    bm = bmesh.new(); lay = pictured(bm); q = [bm.verts.new(p) for p in ((-w / 2, -h / 2, 0), (w / 2, -h / 2, 0), (w / 2, h / 2, 0), (-w / 2, h / 2, 0))]; f = bm.faces.new(q)
    for l, c in zip(f.loops, ((u[0], v[0]), (u[1], v[0]), (u[1], v[1]), (u[0], v[1]))): l[lay].uv = c
    bm2 = bm; col = None
    return add_flat(bm2, mat, mw)
def add_flat(bm, mat, mw):
    col = bm.loops.layers.color.new('Col'); bm.transform(mw); me = bpy.data.meshes.new(mat); bm.to_mesh(me); bm.free(); me.materials.append(paint(mat))
    o = bpy.data.objects.new(part[0], me); bpy.context.scene.collection.objects.link(o); PARTS.setdefault(part[0], []).append(o); return o

PLACES = []
def haven(name, x, y, z=0, yaw=0, size=1, tag='Furniture'):
    """Something from polyhaven.com: it stands here in the preview, and the game puts its own copy there. tag: what the player can click with it."""
    PLACES.append(dict(name=name, x=x, y=-y, z=z, yaw=-yaw, size=size, tag=tag))
    if name not in HAVEN:
        old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{FETCH}polyhaven/{name}/{name}.fbx'); new = [o for o in bpy.data.objects if o not in old and o.type == 'MESH']
        for o in new:
            me = o.data; me.transform(o.matrix_world); o.parent = None; o.matrix_world = M.Identity(4)
        lo = [min(v.co[i] for o in new for v in o.data.vertices) for i in range(3)]; hi = [max(v.co[i] for o in new for v in o.data.vertices) for i in range(3)]
        for o in new: o.data.transform(M.Translation((-(lo[0] + hi[0]) / 2, -(lo[1] + hi[1]) / 2, -lo[2]))); o.hide_render = True; o.hide_viewport = True
        print('HAVEN', name, [round(b - a, 2) for a, b in zip(lo, hi)]); HAVEN[name] = [o.data for o in new]
    for me in HAVEN[name]:
        o = bpy.data.objects.new('haven', me); bpy.context.scene.collection.objects.link(o); o.matrix_world = at(x, y, z, yaw) @ M.Scale(size, 4)
HAVEN = {}
LAMPS = []
def lamp(name, x, y, z, colour, power, reach, size=.12, shadow=False, spot=None):
    """power in candela as in the game"""
    LAMPS.append(dict(name=name, x=x, y=-y, z=z, colour=colour, power=power, reach=reach, size=size, shadow=shadow, spot=spot and dict(to=(spot[0], -spot[1], spot[2]), angle=spot[3])))
    l = bpy.data.lights.new(name, 'SPOT' if spot else 'POINT'); l.color = lin(colour); l.shadow_soft_size = size; l.energy = power * 4 * pi / 683 * 60
    if spot: l.spot_size = math.radians(spot[3] * 2); l.spot_blend = .8
    o = bpy.data.objects.new(name, l); bpy.context.scene.collection.objects.link(o); o.location = (x, y, z)
    if spot: o.rotation_euler = (V(spot[:3]) - V((x, y, z))).to_track_quat('-Z', 'Y').to_euler()
