# Models what spells throw, in Blender. Everything flies along +X and is about a metre long.
# The last five stand or hang instead: bloom is a small plant, crag and thicket grow out of the ground (+Z) in a circle of one metre, chain is one metre of it, harpoon points along +X.
#   D:\Blender\blender.exe -b --factory-startup -P missiles.py -- OUTFOLDER [names]
# writes one .fbx for each and a picture of all of them. import_missiles.py then takes them into Unreal.
# The colour of the corners tells the material what to do: red is how much of the spell's own colour, green how bright it glows, blue how dark it is.
import bpy, bmesh, math, os, random, sys
from mathutils import Matrix, Vector, noise

args = sys.argv[sys.argv.index('--') + 1:]
OUT, ONLY = args[0], args[1:]
TAU = math.tau


def new(name, verts, faces):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.validate()
    thing = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(thing)
    return thing


def use(thing, kind, **values):
    m = thing.modifiers.new(kind, kind)
    for k, v in values.items(): setattr(m, k, v)
    bpy.context.view_layer.objects.active = thing
    bpy.ops.object.modifier_apply(modifier=m.name)
    return thing


def paint(thing, how):
    """how(point, normal) gives own colour, glow, dark for every corner."""
    mesh = thing.data
    layer = mesh.color_attributes.get('Col') or mesh.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
    normals = [Vector(n.vector) for n in mesh.corner_normals]
    for loop in mesh.loops:
        r, g, b = how(mesh.vertices[loop.vertex_index].co, normals[loop.index])
        layer.data[loop.index].color = (min(1, max(0, r)), min(1, max(0, g)), min(1, max(0, b)), 1)
    return thing


def smooth(thing, angle=None):
    for p in thing.data.polygons: p.use_smooth = angle is None
    if angle is not None:
        bpy.context.view_layer.objects.active = thing
        thing.select_set(True)
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(angle))
        for m in list(thing.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)
        thing.select_set(False)
    return thing


def move(thing, at=(0, 0, 0), turn=(0, 0, 0), size=(1, 1, 1)):
    if isinstance(size, (int, float)): size = (size,) * 3
    thing.data.transform(Matrix.Translation(at) @ Matrix.Rotation(turn[2], 4, 'Z') @ Matrix.Rotation(turn[1], 4, 'Y') @ Matrix.Rotation(turn[0], 4, 'X') @ Matrix.Diagonal((*size, 1)))
    thing.data.update()
    return thing


def join(name, parts):
    bpy.ops.object.select_all(action='DESELECT')
    for p in parts: p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1: bpy.ops.object.join()
    one = bpy.context.view_layer.objects.active
    one.name = one.data.name = name
    one.select_set(False)
    return one


def tube(path, radii, around=8, flat=1.0, close=True):
    """A skin around a path. flat squeezes it into a blade."""
    verts, faces = [], []
    side = None
    for i, p in enumerate(path):
        ahead = (Vector(path[min(i + 1, len(path) - 1)]) - Vector(path[max(i - 1, 0)])).normalized()
        if side is None: side = ahead.orthogonal().normalized()
        side = (side - ahead * side.dot(ahead)).normalized()
        up = ahead.cross(side)
        for k in range(around):
            a = k * TAU / around
            verts.append(Vector(p) + (side * math.cos(a) + up * math.sin(a) * flat) * radii[i])
    for i in range(len(path) - 1):
        for k in range(around):
            j = (k + 1) % around
            faces.append((i * around + k, i * around + j, (i + 1) * around + j, (i + 1) * around + k))
    if close: faces += [tuple(range(around - 1, -1, -1)), tuple((len(path) - 1) * around + k for k in range(around))]
    return new('tube', verts, faces)


def lathe(profile, around=24):
    """Turns a line of (x, radius) around the way it flies."""
    return tube([(x, 0, 0) for x, _ in profile], [r for _, r in profile], around)


def ball(size=1.0, detail=3):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=detail, radius=size)
    one = bpy.context.object
    one.select_set(False)
    return one


def tongue(start, turn, length, thick, twist, swell=0.30, steps=16, around=8, flat=0.55, spread=0.16):
    """A flame: it leaves the head, swells, twists around the way and runs out into a point."""
    path, radii = [], []
    for i in range(steps):
        t = i / (steps - 1)
        a = turn + twist * t ** 0.8
        out = spread * math.sin(min(1, t * 1.25 + 0.12) * math.pi * 0.62) * (1 - 0.55 * t) + 0.03 * math.sin(t * 9 + turn * 3) * t
        path.append((start - length * t, math.cos(a) * out, math.sin(a) * out))
        radii.append(max(0.002, thick * math.sin(math.pi * min(1, (t + 0.10) ** (swell * 2)) ) ** 0.9 * (1 - t) ** 0.45 + 0.002))
    return tube(path, radii, around, flat)


# ---- what flies ----

def flame():
    parts = []
    core = lathe([(0.30, 0.004), (0.285, 0.06), (0.24, 0.115), (0.16, 0.155), (0.06, 0.165), (-0.06, 0.14), (-0.20, 0.09), (-0.36, 0.045), (-0.52, 0.004)], 16)
    parts.append(paint(smooth(core), lambda p, n: (0.6, 0.95 + 0.2 * p.x, 0)))
    random.seed(4)
    for i in range(7):
        a = i * TAU / 7
        one = tongue(0.22 - 0.05 * (i % 2), a, 0.78 + 0.26 * (i % 3) / 2, 0.075 + 0.02 * (i % 2), 2.3, spread=0.19)
        parts.append(paint(smooth(one), lambda p, n: (0.7 + 0.5 * max(0, -p.x), 0.75 - 0.75 * max(0, -p.x - 0.05), max(0, -p.x - 0.35) * 0.9)))
    for i in range(4):   # torn off already
        a = i * TAU / 4 + 0.5
        bit = move(smooth(use(ball(1, 2), 'CAST', factor=0.2)), (-0.72 - 0.10 * i, math.cos(a) * 0.12, math.sin(a) * 0.12), (0, 0, 0), (0.075, 0.022, 0.022))
        parts.append(paint(bit, lambda p, n: (1, 0.5, 0.1)))
    return join('flame', parts)


def crystal(length, width, sides=6, seed=0, tip=0.34):
    random.seed(seed)
    rings = [(-0.5, 0.30), (-0.42, 0.72), (0.5 - tip, 1.0), (0.5 - tip * 0.35, 0.42)]
    verts, faces = [], []
    wobble = [random.uniform(0.78, 1.12) for _ in range(sides)]
    for x, r in rings:
        for k in range(sides):
            a = k * TAU / sides
            verts.append((x * length, math.cos(a) * r * width * wobble[k], math.sin(a) * r * width * wobble[k] * 0.82))
    verts += [(0.5 * length, 0, 0), (-0.52 * length, 0, 0)]
    n = len(rings)
    for i in range(n - 1):
        for k in range(sides): faces.append((i * sides + k, i * sides + (k + 1) % sides, (i + 1) * sides + (k + 1) % sides, (i + 1) * sides + k))
    for k in range(sides):
        faces.append(((n - 1) * sides + k, (n - 1) * sides + (k + 1) % sides, n * sides))
        faces.append(((k + 1) % sides, k, n * sides + 1))
    one = new('crystal', verts, faces)
    use(one, 'BEVEL', width=width * 0.07, segments=1, limit_method='ANGLE', angle_limit=math.radians(20))
    return one


def ice():
    def look(p, n): return (0.45 + 0.5 * noise.noise(p * 5), 0.18 + 0.55 * max(0, n.x) + 0.25 * max(0, noise.noise(p * 9)), 0.30 * max(0, -n.z))
    parts = [crystal(1.15, 0.105, 6, 1, 0.45)]
    for i in range(6):
        a = i * TAU / 6 + 0.3
        length = (0.52, 0.36, 0.44)[i % 3]
        one = crystal(length, 0.058, 5, i + 5, 0.5)
        move(one, (0.10, 0, 0))
        one.data.transform(Matrix.Rotation(a, 4, 'X') @ Matrix.Translation((-0.30 - 0.07 * (i % 2), 0.075, 0)) @ Matrix.Rotation(math.radians(20), 4, 'Z'))
        parts.append(one)
    return join('ice', [paint(p, look) for p in parts])


def leaf(length, width, curl=0.5, cup=0.35, across=6, along=12):
    """A leaf from its stem at 0 along +X, with a rib in the middle and a point."""
    verts, faces = [], []
    for i in range(along + 1):
        t = i / along
        half = width * (math.sin(math.pi * t ** 0.72) ** 0.9 if 0 < t < 1 else 0) + 0.004 * (1 - t)
        half *= 1 + 0.06 * math.sin(i * 2.7)
        for k in range(across + 1):
            s = k / across * 2 - 1
            verts.append((length * t * math.cos(curl * t * 0.7), half * s, length * math.sin(curl * t) * t * 0.8 + cup * half * s * s - 0.012 * (1 - abs(s)) ** 6))
    w = across + 1
    for i in range(along):
        for k in range(across): faces.append((i * w + k, i * w + k + 1, (i + 1) * w + k + 1, (i + 1) * w + k))
    one = new('leaf', verts, faces)
    use(one, 'SOLIDIFY', thickness=0.010, offset=0)
    return smooth(one)


def seed():
    parts = []
    nut = lathe([(0.34, 0.004), (0.31, 0.035), (0.25, 0.075), (0.15, 0.115), (0.02, 0.125), (-0.10, 0.10), (-0.20, 0.05), (-0.25, 0.004)], 18)
    for v in nut.data.vertices:   # ribs that wind around it
        a = math.atan2(v.co.z, v.co.y) + v.co.x * 5
        k = 1 + 0.10 * math.cos(a * 6)
        v.co.y *= k; v.co.z *= k
    parts.append(paint(smooth(nut), lambda p, n: (0.55, 0.85 + 0.15 * math.cos((math.atan2(p.z, p.y) + p.x * 5) * 6), 0)))
    for i in range(6):
        a, far = i * TAU / 6, i % 2
        one = leaf(0.62 + 0.14 * far, 0.095, 0.55, 0.5)
        one.data.transform(Matrix.Rotation(a, 4, 'X') @ Matrix.Translation((0.10 - 0.14 * far, 0, 0.095)) @ Matrix.Rotation(math.radians(24), 4, 'Z') @ Matrix.Rotation(math.pi, 4, 'Z') @ Matrix.Rotation(math.radians(-4), 4, 'Y'))
        parts.append(paint(one, lambda p, n: (0.85, 0.10 + 0.30 * max(0, 0.15 - p.x), 0.42 + 0.35 * noise.noise(p * 14))))
    return join('seed', parts)


def blossom():
    parts = []
    for ring, (count, length, width, open_, back) in enumerate([(5, 0.50, 0.17, 62, 0.0), (5, 0.40, 0.14, 38, 0.05), (4, 0.27, 0.10, 18, 0.09)]):
        for i in range(count):
            one = leaf(length, width, 0.75, 0.55, 8, 12)
            one.data.transform(Matrix.Rotation(i * TAU / count + ring * 0.6, 4, 'X') @ Matrix.Translation((back, 0, 0.03)) @ Matrix.Rotation(math.radians(-open_), 4, 'Y'))
            parts.append(paint(one, lambda p, n, g=ring: (0.75 + 0.12 * g, 0.16 + 0.18 * g + 0.5 * max(0, 0.12 - (p.y ** 2 + p.z ** 2) ** 0.5), 0.10)))
    random.seed(2)
    for i in range(9):
        a, r = i * 2.4, 0.022 * math.sqrt(i)
        end = (0.30 + random.uniform(-0.03, 0.03), math.cos(a) * r * 2.4, math.sin(a) * r * 2.4)
        parts.append(paint(smooth(tube([(0.05, math.cos(a) * r, math.sin(a) * r), end], [0.007, 0.005], 5)), lambda p, n: (0.3, 0.6, 0)))
        parts.append(paint(move(smooth(ball(0.021, 1)), end), lambda p, n: (0.2, 1, 0)))
    return join('blossom', parts)


def star():
    """The sun of the dawn: long rays ahead and back, short ones around, in a broken ring."""
    parts = []
    for i, (way, length, width) in enumerate([((1, 0, 0), 0.52, 0.075), ((-1, 0, 0), 0.72, 0.075)] + [((0, math.cos(a), math.sin(a)), 0.34 if k % 2 == 0 else 0.20, 0.055) for k, a in enumerate([j * TAU / 8 for j in range(8)])]):
        way = Vector(way)
        side = way.orthogonal().normalized()
        up = way.cross(side)
        base = [side * width, up * width * 0.8, -side * width, -up * width * 0.8]
        one = new('ray', [*[b + way * 0.03 for b in base], way * length, Vector((0, 0, 0))], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4), (1, 0, 5), (2, 1, 5), (3, 2, 5), (0, 3, 5)])
        parts.append(paint(one, lambda p, n, l=length: (0.5 + 0.5 * p.length / l, 0.78 - 0.45 * p.length / l, 0)))
    parts.append(paint(move(ball(0.105, 1), turn=(0.4, 0.3, 0)), lambda p, n: (0.15, 1, 0)))
    for i in range(3):
        a0 = i * TAU / 3 + 0.2
        arc = [(0, math.cos(a0 + 1.55 * t / 11) * 0.27, math.sin(a0 + 1.55 * t / 11) * 0.27) for t in range(12)]
        parts.append(paint(smooth(tube(arc, [0.022 * math.sin(math.pi * (t + 0.6) / 12.2) + 0.002 for t in range(12)], 6), 40), lambda p, n: (0.8, 0.5, 0.05)))
    return join('star', parts)


def skull():
    head = ball(0.2, 5)
    for v in head.data.vertices:
        p = v.co
        x, y, z = p.x / 0.2, p.y / 0.2, p.z / 0.2
        p.x *= 1.16; p.y *= 0.86 - 0.10 * max(0, -z); p.z *= 1.0
        if z < -0.1: p.x += 0.045 * min(1, -z) * (1 if x > 0 else 0.6); p.y *= 1 - 0.22 * min(1, -z)
        if x > 0:
            for s in (-1, 1):       # sockets, cheekbones
                d = math.hypot((y - s * 0.40) * 1.05, z + 0.02)
                p.x -= 0.115 * max(0, 1 - (d / 0.36) ** 2) ** 1.4
                c = math.hypot((y - s * 0.62), (z + 0.42) * 1.5)
                p.x += 0.030 * max(0, 1 - c / 0.34)
                b = math.hypot((y - s * 0.38) * 0.7, (z - 0.42) * 2.2)
                p.x += 0.026 * max(0, 1 - b / 0.4)
            d = math.hypot(y * 1.9, (z + 0.46) * 1.05)
            p.x -= 0.075 * max(0, 1 - (d / 0.23) ** 2)
    parts = []
    def bone(p, n):
        x, y, z = p.x / 0.2, p.y / 0.2, p.z / 0.2
        hollow = max([max(0, 1 - math.hypot((y - s * 0.34), z + 0.02) / 0.34) for s in (-1, 1)] + [0]) if x > 0 else 0
        return (0.35 + 0.6 * max(0, -p.x * 3), 0.16 + 1.6 * hollow + 0.5 * max(0, -p.x * 3), 0.10 + 0.2 * max(0, -n.z))
    parts.append(paint(smooth(head), bone))
    jaw = tube([(0.02, s * 0.125, -0.20) for s in (1,)] + [(0.12, 0.11, -0.255), (0.215, 0.06, -0.275), (0.235, 0, -0.28), (0.215, -0.06, -0.275), (0.12, -0.11, -0.255), (0.02, -0.125, -0.20)], [0.022, 0.032, 0.036, 0.038, 0.036, 0.032, 0.022], 8)
    use(jaw, 'SUBSURF', levels=1)
    move(jaw, (-0.055, 0, 0.055))
    parts.append(paint(smooth(jaw), bone))
    for row, z in ((0, -0.140), (1, -0.178)):
        for i in range(8):
            a = (i - 3.5) * 0.24
            tooth = move(ball(1, 1), size=(0.015, 0.017, 0.026))
            parts.append(paint(move(smooth(tooth), (0.19 * math.cos(a) - 0.01 * row, 0.13 * math.sin(a) * 1.35, z)), lambda p, n: (0.2, 0.22, 0)))
    for i in range(8):              # what is left of the rest of them
        a = i * TAU / 8
        one = tongue(-0.05, a, 0.72 + 0.18 * (i % 3), 0.055, 1.5, spread=0.17, flat=0.4)
        parts.append(paint(smooth(one), lambda p, n: (0.95, 0.62 - 0.6 * max(0, -p.x - 0.2), max(0, -p.x - 0.5))))
    return join('skull', parts)


def water():
    parts = []
    drop = lathe([(0.32, 0.004), (0.305, 0.055), (0.26, 0.105), (0.18, 0.145), (0.08, 0.155), (-0.04, 0.13), (-0.17, 0.085), (-0.32, 0.045), (-0.50, 0.016), (-0.62, 0.003)], 20)
    use(drop, 'SUBSURF', levels=1)
    for v in drop.data.vertices:
        t = max(0, 0.2 - v.co.x)
        v.co.y += math.sin(v.co.x * 9) * 0.05 * t; v.co.z += math.cos(v.co.x * 9) * 0.05 * t
        v.co += v.co.normalized() * noise.noise(v.co * 7) * 0.018
    parts.append(paint(smooth(drop), lambda p, n: (0.55, 0.30 + 0.55 * max(0, n.x) ** 2 + 0.3 * max(0, noise.noise(p * 12)), 0.12)))
    for i in range(3):              # ribbons of water winding around it
        one = tongue(0.20, i * TAU / 3, 0.92, 0.05, 6.2, spread=0.25, flat=0.35, steps=30, around=8)
        parts.append(paint(smooth(one), lambda p, n: (0.85, 0.35 + 0.3 * max(0, p.x), 0.18)))
    random.seed(9)
    for i in range(9):
        a, r = random.uniform(0, TAU), random.uniform(0.12, 0.27)
        parts.append(paint(move(smooth(ball(random.uniform(0.012, 0.034), 2)), (random.uniform(-0.75, 0.1), math.cos(a) * r, math.sin(a) * r)), lambda p, n: (0.4, 0.7, 0)))
    return join('water', parts)


def venom():
    random.seed(3)
    blob = ball(0.19, 4)
    for v in blob.data.vertices:
        p = v.co.copy()
        v.co *= 1 + 0.24 * noise.noise(p * 8) + 0.10 * noise.noise(p * 19)
        if p.x < 0: v.co.x *= 1.5
    parts = [paint(smooth(blob), lambda p, n: (0.9, 0.12 + 0.75 * max(0, noise.noise(p * 11)), 0.45 - 0.5 * noise.noise(p * 8)))]
    for i in range(11):
        w = Vector((random.uniform(-0.6, 1), random.uniform(-1, 1), random.uniform(-1, 1))).normalized()
        parts.append(paint(move(smooth(ball(random.uniform(0.024, 0.058), 2)), w * 0.185), lambda p, n: (0.55, 0.85, 0)))
    for i in range(6):
        one = tongue(-0.04, i * TAU / 6 + 0.3, 0.44 + 0.13 * (i % 3), 0.05, 0.7, spread=0.15, flat=0.9)
        parts.append(paint(smooth(one), lambda p, n: (0.95, 0.22, 0.4)))
        a = i * TAU / 6 + 1.0
        parts.append(paint(move(smooth(ball(0.026, 2)), (-0.55 - 0.05 * (i % 3), math.cos(a) * 0.08, math.sin(a) * 0.08), size=(1.5, 1, 1)), lambda p, n: (0.8, 0.5, 0.1)))
    return join('venom', parts)


def thorn():
    path = [(0.62 - 1.2 * i / 15, 0.045 * math.sin(i * 0.55), 0.045 * math.cos(i * 0.55)) for i in range(16)]
    stem = tube(path, [0.003 + 0.058 * min(1, i / 6) * (1 - 0.6 * max(0, i - 9) / 6) for i in range(16)], 7)
    parts = [stem]
    for i in range(9):
        k = 4 + i
        a = i * 2.4
        at = Vector(path[min(15, k)])
        out = Vector((0, math.cos(a), math.sin(a)))
        parts.append(tube([at, at + out * 0.075 + Vector((-0.035, 0, 0)), at + out * 0.125 + Vector((-0.13, 0, 0))], [0.026, 0.014, 0.001], 5))
    parts = [paint(smooth(p, 35), lambda p, n: (0.8, 0.10 + 0.9 * max(0, p.x - 0.1) + 0.25 * max(0, (p.y ** 2 + p.z ** 2) ** 0.5 - 0.07) * 9, 0.62 - 0.7 * max(0, p.x))) for p in parts]
    for i in range(3):
        one = leaf(0.34, 0.06, 0.4, 0.4, 4, 8)
        one.data.transform(Matrix.Rotation(i * TAU / 3, 4, 'X') @ Matrix.Translation((-0.40, 0, 0.03)) @ Matrix.Rotation(math.pi, 4, 'Z') @ Matrix.Rotation(math.radians(-16), 4, 'Y'))
        parts.append(paint(one, lambda p, n: (0.9, 0.12, 0.42)))
    return join('thorn', parts)


def plate(outline, thick, bevel):
    """A flat shape in X and Y with an edge ground down."""
    n = len(outline)
    one = new('plate', [(x, y, -thick / 2) for x, y in outline] + [(x, y, thick / 2) for x, y in outline], [tuple(range(n - 1, -1, -1)), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)])
    if bevel: use(one, 'BEVEL', width=bevel, segments=2, limit_method='ANGLE', angle_limit=math.radians(40))
    return one


def axe():
    """Lies flat and turns around Z while it flies."""
    parts = []
    wood = lambda p, n: (0, 0, 0.72 + 0.2 * noise.noise(Vector((p.x * 3, p.y * 30, p.z * 30))))
    grip = tube([(-0.50 + 0.98 * i / 12, 0.03 * math.sin(i / 12 * math.pi * 1.4), 0) for i in range(13)], [0.030 + 0.007 * math.cos(i * 1.1) for i in range(13)], 10, 0.75)
    parts.append(paint(smooth(grip, 60), wood))
    for i in range(6):
        parts.append(paint(smooth(tube([(-0.40 + i * 0.045, 0.045 * math.cos(k * TAU / 10), 0.036 * math.sin(k * TAU / 10)) for k in range(11)], [0.011] * 11, 5)), lambda p, n: (0.25, 0, 0.55)))
    # the blade: a beard on one side and a spike on the other
    def arc(cx, cy, r, a, b, n): return [(cx + r * math.cos(math.radians(a + (b - a) * i / n)), cy + r * math.sin(math.radians(a + (b - a) * i / n))) for i in range(n + 1)]
    outline = [(0.30, 0.03)] + [(0.27, 0.10), (0.20, 0.17), (0.10, 0.23)] + arc(0.33, 0.13, 0.29, 158, 28, 14) + [(0.50, 0.17), (0.45, 0.10), (0.44, 0.03)] + [(0.44, -0.05), (0.41, -0.10), (0.38, -0.27), (0.33, -0.10), (0.30, -0.05)]
    blade = plate(outline, 0.050, 0.022)
    for v in blade.data.vertices:   # thin towards the edge
        far = max(0, v.co.y - 0.10) / 0.32
        v.co.z *= max(0.10, 1 - far * 0.95)
    def steel(p, n):
        edge = max(0, math.hypot(p.x - 0.33, p.y - 0.13) - 0.225) * 14 if p.y > 0.14 else 0
        return (0.10 + edge, 0.05 + edge, 0.38 + 0.16 * noise.noise(p * 16) - edge)
    parts.append(paint(smooth(blade, 25), steel))
    parts.append(paint(smooth(use(plate([(0.28, -0.065), (0.46, -0.065), (0.46, 0.065), (0.28, 0.065)], 0.105, 0), 'BEVEL', width=0.02, segments=2), 30), lambda p, n: (0, 0, 0.5)))
    for s in (-1, 1):               # a rune cut into the blade, glowing
        for a, b in (((0.35, 0.13), (0.35, 0.33)), ((0.35, 0.26), (0.43, 0.32)), ((0.35, 0.20), (0.43, 0.26)), ((0.35, 0.26), (0.27, 0.30))):
            parts.append(paint(tube([(*a, s * 0.021), (*b, s * 0.017)], [0.009, 0.009], 4), lambda p, n: (1, 1, 0)))
    parts.append(paint(move(smooth(ball(0.045, 2)), (-0.52, 0, 0)), lambda p, n: (0.3, 0.1, 0.4)))
    return join('axe', parts)


def shield():
    """A round shield with a sun on it. Lies flat and turns around Z."""
    parts = []
    dome = [(0.0, 0.115), (0.07, 0.112), (0.075, 0.088), (0.20, 0.075), (0.33, 0.048), (0.40, 0.022), (0.405, 0.042), (0.455, 0.032), (0.47, 0.0), (0.455, -0.022), (0.39, -0.012), (0.20, 0.035), (0.0, 0.05)]
    around, verts, faces = 40, [], []
    for r, z in dome:
        for k in range(around): verts.append((r * math.cos(k * TAU / around), r * math.sin(k * TAU / around), z))
    for i in range(len(dome) - 1):
        for k in range(around): faces.append((i * around + k, i * around + (k + 1) % around, (i + 1) * around + (k + 1) % around, (i + 1) * around + k)[::-1])
    body = new('body', verts, faces)
    use(body, 'WELD', merge_threshold=0.0005)
    def metal(p, n):
        r = math.hypot(p.x, p.y)
        return (0.9 if r > 0.395 else 0.75, 0.9 if r < 0.06 else 0.30 if r > 0.42 else 0.05, 0.08 if r > 0.395 or r < 0.08 else 0.55 + 0.12 * noise.noise(p * 12))
    parts.append(paint(smooth(body, 32), metal))
    for i in range(12):
        long = i % 2 == 0
        r0, r1, w = 0.095, 0.365 if long else 0.255, 0.034 if long else 0.024
        h = lambda r: 0.094 - 0.165 * max(0, r - 0.075) ** 1.18 / 0.9
        ray = new('ray', [(r0, -w * 0.6, h(r0)), (r0, w * 0.6, h(r0)), (r0 + 0.07, w, h(r0 + 0.07)), (r1, 0, h(r1) - 0.004), (r0 + 0.07, -w, h(r0 + 0.07)), (r0 + 0.05, 0, h(r0) + 0.016)], [(0, 1, 5)[::-1], (1, 2, 5)[::-1], (2, 3, 5)[::-1], (3, 4, 5)[::-1], (4, 0, 5)[::-1]])
        parts.append(paint(move(ray, turn=(0, 0, i * TAU / 12)), lambda p, n: (0.6, 0.95 if long else 0.6, 0)))
    return join('shield', parts)


def gem():
    """What somebody has saved up, circling them. Stands upright."""
    outer = crystal(0.9, 0.24, 6, 11, 0.42)
    move(outer, turn=(0, -math.pi / 2, 0))
    return join('gem', [paint(outer, lambda p, n: (0.7, 0.30 + 0.6 * abs(n.x) + 0.2 * noise.noise(p * 5), 0.05))])


def crag():
    """Ice that closed around somebody: a broken crown of crystals leaning outwards, small ones between the large."""
    random.seed(21)
    def look(p, n): return (0.40 + 0.45 * noise.noise(p * 3), 0.10 + 0.45 * max(0, p.z - 0.35) + 0.30 * max(0, noise.noise(p * 6)), 0.34 * max(0, 0.45 - p.z))
    parts = []
    for i in range(24):
        big = i % 3 == 0
        a = i * TAU / 24 + random.uniform(-0.09, 0.09)
        length = random.uniform(0.95, 1.35) if big else random.uniform(0.35, 0.72)
        one = crystal(length, random.uniform(0.13, 0.17) if big else random.uniform(0.06, 0.10), 6 if big else 5, 40 + i, 0.4)
        lean = math.radians(random.uniform(10, 20) if big else random.uniform(24, 44))
        far = 0.90 if big else random.uniform(0.94, 1.10)
        one.data.transform(Matrix.Rotation(a, 4, 'Z') @ Matrix.Translation((far, 0, -0.06)) @ Matrix.Rotation(lean, 4, 'Y') @ Matrix.Translation((0, 0, length * 0.45)) @ Matrix.Rotation(-math.pi / 2, 4, 'Y') @ Matrix.Rotation(random.uniform(0, TAU), 4, 'X'))
        parts.append(paint(one, look))
    return join('crag', parts)


def thicket():
    """Brambles that arch over each other, with thorns on them and a few leaves."""
    random.seed(8)
    parts = []
    for i in range(11):
        a, b = i * TAU / 11 + random.uniform(-0.2, 0.2), random.uniform(1.5, 2.6)
        start, end = Vector((math.cos(a), math.sin(a), 0)) * random.uniform(0.55, 0.95), Vector((math.cos(a + b), math.sin(a + b), 0)) * random.uniform(0.35, 0.9)
        high, steps = random.uniform(0.30, 0.58), 15
        path = []
        for k in range(steps):
            t = k / (steps - 1)
            p = start.lerp(end, t) + Vector((0, 0, high * math.sin(math.pi * t ** 0.85) - 0.03))
            path.append(p + Vector((noise.noise(p * 3 + Vector((i, 0, 0))), noise.noise(p * 3 + Vector((0, i, 0))), 0)) * 0.14)
        thick = random.uniform(0.026, 0.042)
        stem = smooth(tube(path, [thick * (1 - 0.72 * k / (steps - 1)) for k in range(steps)], 6))
        parts.append(paint(stem, lambda p, n: (0.25, 0, 0.80 - 0.35 * p.z + 0.25 * noise.noise(p * 13))))
        for k in range(1, steps - 1):
            turn = k * 2.4 + i
            ahead = (path[k + 1] - path[k]).normalized()
            side = ahead.orthogonal().normalized()
            out = (side * math.cos(turn) + ahead.cross(side) * math.sin(turn)).normalized()
            parts.append(paint(tube([path[k], path[k] + out * 0.06 - ahead * 0.01, path[k] + out * 0.125 - ahead * 0.05], [0.020, 0.011, 0.001], 4), lambda p, n: (0.10, 0.12, 0.30)))
        for k in (3, 5, 7, 9, 11, 12):
            one = leaf(random.uniform(0.09, 0.17), random.uniform(0.022, 0.036), 0.6, 0.5, 4, 6)
            one.data.transform(Matrix.Translation(path[k]) @ Matrix.Rotation(random.uniform(0, TAU), 4, 'Z') @ Matrix.Rotation(-random.uniform(0.1, 0.7), 4, 'Y'))
            parts.append(paint(one, lambda p, n: (0.9, 0.05, 0.42 + 0.45 * noise.noise(p * 6))))
    return join('thicket', parts)


def bloom():
    """A small plant that says: here you are healed. Three open flowers of different height over a rosette of leaves."""
    parts = []
    def blade(length, width, up, turn, at, how, curl=0.5, cup=0.35):
        one = leaf(length, width, curl, cup, 4, 6)
        one.data.transform(Matrix.Translation(at) @ Matrix.Rotation(turn, 4, 'Z') @ Matrix.Rotation(-up, 4, 'Y'))
        parts.append(paint(one, how))
    green = lambda p, n: (0, 0.02 + 0.10 * max(0, p.z), 0.25 * max(0, 0.12 - p.z) / 0.12)
    for i in range(6): blade(0.30 + 0.05 * (i % 2), 0.055, math.radians(12 + 16 * (i % 2)), i * TAU / 6 + 0.2, (0, 0, 0.0), green, 0.3, 1.2)
    for k, (turn, lean, high, wide) in enumerate([(0.3, 0.09, 0.50, 0.21), (2.5, 0.17, 0.36, 0.17), (4.5, 0.19, 0.27, 0.15)]):
        top = Vector((math.cos(turn) * lean, math.sin(turn) * lean, high))
        parts.append(paint(smooth(tube([(0, 0, 0), (top.x * 0.35, top.y * 0.35, high * 0.55), top], [0.016, 0.013, 0.011], 5)), green))
        for i in range(6): blade(wide, wide * 0.36, math.radians(22), i * TAU / 6 + k, top, lambda p, n, t=top, w=wide: (1, 0.10 + 0.22 * min(1, (p - t).length / w), 0), 0.45, 0.3)
        parts.append(paint(move(smooth(ball(wide * 0.26, 1)), top + Vector((0, 0, wide * 0.10)), size=(1, 1, 0.7)), lambda p, n: (0.55, 1, 0)))
    return join('bloom', parts)


def steel(p, n): return (0.12, 0.10, 0.34 + 0.30 * noise.noise(p * 11) - 0.12 * n.z)


def chain():
    """One metre of it, five links. The next metre goes on where this one ends."""
    parts, pitch, thick, half = [], 0.2, 0.026, 0.066
    for i in range(5):
        path = []
        for k in range(20):         # a long ring that is nearly closed, the skin closes it
            a = k * TAU / 20
            path.append(((i + 0.5) * pitch - 0.5 + math.cos(a) * half + math.copysign(0.062, math.cos(a)) * min(1, abs(math.cos(a)) * 4), math.sin(a) * half, 0))
        verts, faces = [], []
        for k, p in enumerate(path):
            ahead = (Vector(path[(k + 1) % 20]) - Vector(path[k - 1])).normalized()
            out = ahead.cross(Vector((0, 0, 1)))
            for j in range(7): verts.append(Vector(p) + (out * math.cos(j * TAU / 7) + Vector((0, 0, 1)) * math.sin(j * TAU / 7)) * thick)
        for k in range(20):
            for j in range(7): faces.append((k * 7 + j, k * 7 + (j + 1) % 7, (k + 1) % 20 * 7 + (j + 1) % 7, (k + 1) % 20 * 7 + j)[::-1])
        ring = smooth(new('link', verts, faces))
        parts.append(paint(move(ring, turn=(math.radians(45 + 90 * (i % 2)), 0, 0)), steel))
    return join('chain', parts)


def harpoon():
    """Its point is at +X, an eye for the chain at the other end."""
    wood = lambda p, n: (0, 0, 0.74 + 0.2 * noise.noise(Vector((p.x * 3, p.y * 30, p.z * 30))))
    parts = [paint(smooth(tube([(x, 0, 0) for x in (-0.46, -0.2, 0.05, 0.2)], [0.030, 0.034, 0.034, 0.030], 10), 50), wood)]
    parts.append(paint(smooth(lathe([(0.14, 0.036), (0.16, 0.046), (0.28, 0.040), (0.30, 0.026), (0.42, 0.022)], 12), 40), steel))
    parts.append(paint(smooth(lathe([(-0.50, 0.024), (-0.49, 0.042), (-0.41, 0.042), (-0.40, 0.034)], 12), 40), steel))
    head = plate([(0.62, 0), (0.44, 0.058), (0.30, 0.150), (0.375, 0.034), (0.36, 0), (0.375, -0.034), (0.30, -0.150), (0.44, -0.058)], 0.040, 0.012)
    for v in head.data.vertices: v.co.z *= max(0.15, 1 - abs(v.co.y) * 6)
    parts.append(paint(smooth(head, 30), lambda p, n: (0.15, 0.25 * max(0, p.x - 0.4) * 4, 0.24 + 0.25 * noise.noise(p * 14))))
    for i in range(5):              # rope around the shaft
        parts.append(paint(smooth(tube([(0.02 + i * 0.022, 0.040 * math.cos(k * TAU / 10), 0.040 * math.sin(k * TAU / 10)) for k in range(11)], [0.012] * 11, 5)), lambda p, n: (0.05, 0, 0.55)))
    parts.append(paint(smooth(tube([(-0.545 + 0.055 * math.cos(k * TAU / 14), 0.055 * math.sin(k * TAU / 14), 0) for k in range(15)], [0.015] * 15, 7)), steel))
    return join('harpoon', parts)


ALL = [flame, ice, seed, blossom, star, skull, water, venom, thorn, axe, shield, gem, crag, thicket, chain, harpoon, bloom]


def picture(things):
    """A sheet of all of them, for looking at."""
    scene = bpy.context.scene
    engines = [e.identifier for e in type(scene.render).bl_rna.properties['engine'].enum_items]
    scene.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in engines else 'BLENDER_EEVEE'
    m = bpy.data.materials.new('look')
    m.use_nodes = True
    t = m.node_tree
    b = t.nodes['Principled BSDF']
    c = t.nodes.new('ShaderNodeVertexColor'); c.layer_name = 'Col'
    s = t.nodes.new('ShaderNodeSeparateColor'); t.links.new(c.outputs['Color'], s.inputs['Color'])
    mix = t.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'
    a, own, res = [i for i in mix.inputs if i.type == 'RGBA'][0], [i for i in mix.inputs if i.type == 'RGBA'][1], [o for o in mix.outputs if o.type == 'RGBA'][0]
    a.default_value = (0.8, 0.8, 0.8, 1); own.default_value = (1, 0.35, 0.05, 1)
    t.links.new(s.outputs['Red'], mix.inputs[0])
    dark = t.nodes.new('ShaderNodeMix'); dark.data_type = 'RGBA'
    d = [i for i in dark.inputs if i.type == 'RGBA']
    t.links.new(s.outputs['Blue'], dark.inputs[0]); t.links.new(res, d[0]); d[1].default_value = (0.02, 0.015, 0.012, 1)
    t.links.new([o for o in dark.outputs if o.type == 'RGBA'][0], b.inputs['Base Color'])
    t.links.new(res, b.inputs['Emission Color']); t.links.new(s.outputs['Green'], b.inputs['Emission Strength'])
    b.inputs['Roughness'].default_value = 0.4
    for i, one in enumerate(things):
        one.data.materials.clear(); one.data.materials.append(m)
        flat = one.name in ('axe', 'shield')
        one.location = ((i % 4) * 1.5, -(i // 4) * 1.0, 0)
        one.rotation_euler = (0.5, 0, -0.35) if flat else (0.35, 0, -0.35)
        if one.name in ('crag', 'thicket'): one.rotation_euler, one.scale = (-0.95, 0, 0.3), (0.55,) * 3
        if one.name == 'bloom': one.rotation_euler, one.location.y = (-0.95, 0, 0.3), one.location.y - 0.6
        if one.name == 'gem': one.rotation_euler = (-1.2, 0, 0.3)
        if one.name in ('skull', 'blossom', 'shield'): one.rotation_euler = (0, -0.95, -0.55) if one.name != 'shield' else (0.4, 0, 0)
    world = bpy.data.worlds.new('w'); scene.world = world; world.use_nodes = True
    world.node_tree.nodes['Background'].inputs[0].default_value = (0.05, 0.06, 0.08, 1)
    for at, power in (((2, -5, 6), 500), ((-3, 3, 3), 250)):
        light = bpy.data.objects.new('l', bpy.data.lights.new('l', 'AREA')); light.data.energy = power; light.data.size = 3
        light.location = at; bpy.context.collection.objects.link(light)
        light.rotation_euler = (Vector((2.2, -1, 0)) - light.location).to_track_quat('-Z', 'Y').to_euler()
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); bpy.context.collection.objects.link(cam)
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = 6.2; cam.location = (2.2, -1.0, 6)
    scene.camera = cam
    scene.render.resolution_x, scene.render.resolution_y = 1600, 820
    scene.render.filepath = os.path.join(OUT, 'missiles.png')
    bpy.ops.render.render(write_still=True)


bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete()
made = []
for make in ALL:
    if ONLY and make.__name__ not in ONLY: continue
    one = make()
    bpy.context.view_layer.objects.active = one
    use(one, 'TRIANGULATE')
    if not one.data.uv_layers:  # Unreal wants them, the material does not
        layer = one.data.uv_layers.new(name='UV')
        for loop in one.data.loops:
            p = one.data.vertices[loop.vertex_index].co
            layer.data[loop.index].uv = (p.x * 0.5 + 0.5, math.atan2(p.z, p.y) / TAU + 0.5)
    bpy.ops.object.select_all(action='DESELECT'); one.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'SM_Spell_%s.fbx' % one.name.capitalize()), use_selection=True, object_types={'MESH'}, colors_type='LINEAR', mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False)
    print('OUT', one.name, len(one.data.polygons), 'triangles', [round(x, 2) for x in one.dimensions])
    made.append(one)
picture(made)
