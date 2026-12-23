# Builds /Game/Raid/Lounge: the guild's own room, seen from above, where the raid gets ready.
# Run it like make_arena.py, after get_furniture.py and import_furniture.py. The furniture is from polyhaven.com, the
# pillars from Paragon, the rest is simple shapes. The game finds Chest, Book, Board and Table by those tags.
import sys
import unreal
sys.path.insert(0, unreal.Paths.convert_relative_path_to_full(unreal.Paths.project_dir()) + 'Tools')
from kit import *

DAWN = '/Game/ParagonProps/Monolith/Dawn/Meshes/'
DUSK = '/Game/ParagonProps/Monolith/Dusk/Meshes/'
RUINS = '/Game/ParagonProps/Monolith/Ruins/Meshes/'
BALL, TUBE = '/Engine/BasicShapes/Sphere', '/Engine/BasicShapes/Cylinder'
WIDE, DEEP, TALL = 17.0, 12.0, 5.2     # the room in metres. The open side is towards +Y, where the player looks from

# A surface made of height: bends the light where the height changes, without a texture.
BEND = """
float3 dx = ddx(P), dy = ddy(P), r1 = cross(dy, N), r2 = cross(N, dx); float det = dot(dx, r1);
float3 g = sign(det) * (ddx(H) * r1 + ddy(H) * r2);
return normalize(abs(det) * N - g);"""
HASH = '#define HASH(a, b) frac(sin((a) * 127.1 + (b) * 311.7) * 43758.5453)\n'
# where on the surface: q in metres, whichever way it faces
FACE = 'float3 w = P / 100, an = abs(N); float2 q = an.z > 0.6 ? w.xy : an.x > 0.6 ? float2(w.y, -w.z) : float2(w.x, -w.z);\n'


def solid(name, setup, colour, height, rough, metal='0', glow=None, picture=None, detail=1.0, arm=None):
    """setup is shader code that may use w (metres), q (on the surface) and T1 (a picture); the others are what it gives."""
    k = Paint(name)
    tune(k.m, tangent_space_normal=False)
    P, N, T = k.node(unreal.MaterialExpressionWorldPosition), k.node(unreal.MaterialExpressionVertexNormalWS), k.node(unreal.MaterialExpressionTime)
    give = dict(P=P, N=N, T=T)
    give['T1'] = k.picture(picture or NOISE, k.code(FACE + 'return q * %f;' % detail, 2, P=P, N=N))
    if arm: give['T3'] = k.picture(arm, k.code(FACE + 'return q * %f;' % detail, 2, P=P, N=N))  # shade, roughness, metal
    give['T2'] = k.picture(NOISE, k.code(FACE + 'return (an.x > an.y && an.x > an.z ? q.yx : q) * float2(0.12, 1.7);', 2, P=P, N=N))
    start = HASH + FACE + setup
    k.out(k.code(start + colour, 3, **give), unreal.MaterialProperty.MP_BASE_COLOR)
    k.out(k.code(start + rough, 1, **give), unreal.MaterialProperty.MP_ROUGHNESS)
    k.out(k.code('return %s;' % metal, 1, P=P), unreal.MaterialProperty.MP_METALLIC)
    h = k.code(start + height, 1, **give)
    k.out(k.code(BEND, 3, P=P, N=N, H=h), unreal.MaterialProperty.MP_NORMAL)
    if glow: k.out(k.code(start + glow, 3, **give), unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    return k.done()

BLOCKS = """
float row = floor(q.y / 0.52), x = q.x / 1.05 + 0.5 * frac(row * 0.5) * 2 + 0.17 * sin(row * 7.1), col = floor(x);
float e = min(min(frac(q.y / 0.52), 1 - frac(q.y / 0.52)) * 0.52, min(frac(x), 1 - frac(x)) * 1.05) + (T1.g - 0.35) * 0.03;
float id = HASH(row, col), joint = smoothstep(0.008, 0.035, e), grey = dot(T1, float3(0.3, 0.6, 0.1));
"""
HAVEN = '/Game/PolyHaven/'
def surface(name, source, colour, bump, size, rough='saturate(T3.g)'):
    # colour is shader code that may use T1 (the picture) and g (its brightness); size in metres
    return solid(name, 'float g = dot(T1, float3(0.3, 0.59, 0.11));\n', 'return %s;' % colour, 'return T3.r * %g + g * %g;' % (bump, bump * 0.7), 'return %s;' % rough,
                 picture=HAVEN + source + '/T_' + source + '_Colour', arm=HAVEN + source + '/T_' + source + '_Mixed', detail=1 / size)
wall = surface('M_HallStone', 'medieval_blocks_05', 'lerp(g.xxx, T1, 0.15) * float3(0.27, 0.33, 0.44) * lerp(0.3, 1, T3.r)', 0.9, 3.6, '0.62 + 0.3 * T3.g')
floor = surface('M_HallFloor', 'dark_wooden_planks', 'lerp(g.xxx, T1, 0.55) * float3(0.85, 0.88, 1.0) * 1.25', 1.2, 2.4, 'saturate(T3.g * 0.75)')
oak = surface('M_Oak', 'old_wood_floor', 'lerp(g.xxx, T1, 0.6) * float3(0.42, 0.40, 0.44)', 0.8, 2.0)
teal = solid('M_HallTeal', '', 'return float3(0.01, 0.05, 0.06);', 'return 0;', 'return 0.3;', glow='return float3(0.03, 0.75, 0.95) * (1.5 + 0.4 * sin(T * 1.3 + w.x + w.y));')
beam = solid('M_Beam', '', 'return float3(0.040, 0.042, 0.050) * lerp(0.6, 1.4, T1.r);', 'return T1.r * 0.8;', 'return lerp(0.32, 0.55, T1.r);', metal='0.75', detail=1.6)
iron = solid('M_HallIron', '', 'return float3(0.12, 0.115, 0.11) * lerp(0.6, 1.3, T1.r);', 'return T1.r * 0.5;', 'return lerp(0.35, 0.6, T1.r);', metal='0.9', detail=2.5)
gold = solid('M_HallGold', '', 'return float3(0.72, 0.44, 0.13) * lerp(0.7, 1.1, T1.r);', 'return T1.r * 0.4;', 'return lerp(0.25, 0.5, T1.r);', metal='1', detail=3)
leather = solid('M_HallLeather', '', 'return float3(0.22, 0.045, 0.028) * lerp(0.5, 1.3, T1.r);', 'return T1.r * 0.6;', 'return lerp(0.45, 0.7, T1.r);', detail=3)
paper = solid('M_HallPaper', '', 'return float3(0.62, 0.50, 0.33) * lerp(0.7, 1.1, T1.r);', 'return T1.r * 0.1;', 'return 0.9;', detail=1.5)
wax = solid('M_HallWax', '', 'return float3(0.8, 0.68, 0.5);', 'return 0;', 'return 0.5;', glow='return float3(1, 0.42, 0.12) * 0.35;')
coal = solid('M_HallCoal', '', 'return float3(0.02, 0.018, 0.016);', 'return T1.r * 2;', 'return 0.9;', detail=0.8,
             glow='float v = smoothstep(0.52, 0.78, T1.r + 0.08 * sin(T * 1.7 + w.x * 9)); return float3(1, 0.16, 0.02) * v * 2.2;')

RUG = """
float2 u = w.xy - float2(0, 0.2), half_ = float2(3.1, 2.05), a = abs(u), left = half_ - a; float rim = min(left.x, left.y);
float2 c = frac(u / 0.62 + 0.5) - 0.5; float dia = abs(c.x) + abs(c.y);
float middle = length(u / float2(1.5, 1.0)), star = abs(atan2(u.y / 1.0, u.x / 1.5) / 6.2831853 * 16); star = abs(frac(star) - 0.5) * 2;
float band = step(0.16, rim) * step(rim, 0.44), line_ = max(step(0.10, rim) * step(rim, 0.14), step(0.46, rim) * step(rim, 0.50));
float teeth = step(0.5, frac((left.x < left.y ? u.y : u.x) / 0.2 + 0.25)) * step(abs(rim - 0.30), 0.07);
float weave = 0.5 + 0.5 * sin(u.x * 520) * sin(u.y * 520);
float3 red = float3(0.022, 0.030, 0.050), blue = float3(0.010, 0.085, 0.105), sand = float3(0.46, 0.29, 0.10);
float3 c1 = lerp(red, blue, band); c1 = lerp(c1, sand, max(line_, teeth));
float field = step(0.52, rim); c1 = lerp(c1, sand, field * step(1.06, middle) * (step(abs(dia - 0.40), 0.03) + step(dia, 0.09)));
c1 = lerp(c1, blue, field * step(middle, 1.0)); c1 = lerp(c1, sand, field * step(abs(middle - 1.0), 0.03));
c1 = lerp(c1, red * 1.3, step(middle, 0.35 + 0.5 * star)); c1 = lerp(c1, sand, step(abs(middle - 0.35 - 0.5 * star), 0.035)); c1 = lerp(c1, sand, step(middle, 0.13));
"""
rug = solid('M_HallRug', RUG, 'return c1 * lerp(0.6, 1.15, T1.r) * lerp(0.8, 1.1, weave);', 'return weave * 0.12 + T1.r * 0.4;', 'return 0.95;', detail=0.7)

def cloth(name, base, crest):
    """A hanging banner, by its own coordinates."""
    k = Paint(name)
    tune(k.m, two_sided=True, blend_mode=unreal.BlendMode.BLEND_MASKED)
    uv, P = k.node(unreal.MaterialExpressionTextureCoordinate), k.node(unreal.MaterialExpressionWorldPosition)
    t = k.picture(NOISE, k.code('return UV * float2(0.6, 1.6);', 2, UV=uv))
    k.out(k.code("""float2 p = float2((UV.x - 0.5) * 2, UV.y); float a = abs(p.x); float2 c = float2(p.x, (p.y - 0.40) * 3.3); float r = length(c);
float3 col = Base * lerp(0.55, 1.15, T.r) * (0.85 + 0.15 * cos(p.x * 9 + p.y * 2));
float edge = 1 - 0.13 * a * 0 - p.y, trim = step(0.84, a) * step(a, 0.91) + step(abs(p.y - 0.045), 0.012);
float s = %s; return lerp(col, float3(0.62, 0.40, 0.13) * lerp(0.7, 1.1, T.r), saturate(trim + s));""" % crest, 3, UV=uv, T=t, Base=k.node(unreal.MaterialExpressionConstant3Vector, constant=unreal.LinearColor(*base, 1))), unreal.MaterialProperty.MP_BASE_COLOR)
    k.out(k.code('return UV.y < 0.86 + 0.13 * (1 - abs(UV.x - 0.5) * 2);', 1, UV=uv), unreal.MaterialProperty.MP_OPACITY_MASK)
    k.out(k.code('return 0.92;', 1, UV=uv), unreal.MaterialProperty.MP_ROUGHNESS)
    return k.done()

flag = cloth('M_HallBanner', (0.012, 0.035, 0.060), 'step(abs(r - 0.62), 0.05) + step(abs(c.x) + abs(c.y) * 0.32, 0.17) + step(abs(c.x) * 0.32 + abs(c.y), 0.17)')

def make_map():
    """The war table's map: land drawn in light, and a red cross where the raid goes."""
    k = Paint('M_HallMap')
    tune(k.m, blend_mode=unreal.BlendMode.BLEND_ADDITIVE, shading_model=unreal.MaterialShadingModel.MSM_UNLIT)
    uv, T = k.node(unreal.MaterialExpressionTextureCoordinate), k.node(unreal.MaterialExpressionTime)
    k.out(k.code(SMOOTH + """
CLOUD(h, UV * 3.4 + 3.3, 5)
float2 p = UV - 0.5; float r = length(p) * 2, on = smoothstep(1.0, 0.97, r);
float shore = smoothstep(0.012, 0.0, abs(h - 0.47)), hill = smoothstep(0.03, 0.0, abs(frac(h * 16) - 0.5) - 0.05) * step(0.5, h), land = smoothstep(0.46, 0.48, h);
float2 g2 = abs(frac(UV * 12) - 0.5); float grid = smoothstep(0.485, 0.5, max(g2.x, g2.y));
float sweep = pow(frac((atan2(p.y, p.x) / 6.2831853) - T * 0.05), 10);
float light = shore * 1.6 + hill * 0.5 + land * 0.10 + grid * 0.10 + sweep * 0.22 * land + smoothstep(0.02, 0.0, abs(r - 0.96)) * 1.6 + 0.04;
float2 x = p - float2(0.14, -0.10); float cross_ = step(abs(abs(x.x) - abs(x.y)), 0.010) * step(max(abs(x.x), abs(x.y)), 0.045);
float2 a = float2(-0.30, 0.22), b = float2(0.11, -0.07); float t = saturate(dot(p - a, b - a) / dot(b - a, b - a)); float way = step(length(p - lerp(a, b, t) - float2(0, 0.05 * sin(t * 9))), 0.007) * step(0.45, frac(t * 11 - T * 0.4));
return (float3(0.03, 0.62, 0.85) * light + float3(2.2, 0.35, 0.05) * saturate(cross_ + way)) * on * 1.7;""", 3, UV=uv, T=T), unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    return k.done()

def make_outline():
    """Draws a line around whatever is in the stencil, and a breath of light on it."""
    k = Paint('M_Outline')
    tune(k.m, material_domain=unreal.MaterialDomain.MD_POST_PROCESS)
    picture = k.node(unreal.MaterialExpressionSceneTexture, scene_texture_id=unreal.SceneTextureId.PPI_POST_PROCESS_INPUT0)
    marks = k.node(unreal.MaterialExpressionSceneTexture, scene_texture_id=unreal.SceneTextureId.PPI_CUSTOM_STENCIL)
    T = k.node(unreal.MaterialExpressionTime)
    k.out(k.code("""
float2 uv = GetDefaultSceneTextureUV(Parameters, 25), px = View.ViewSizeAndInvSize.zw * View.ViewSizeAndInvSize.y / 1080;
float in_ = step(0.5, SceneTextureLookup(uv, 25, false).r), near_ = 0, far_ = 0;
for (int i = 0; i < 12; i++) { float2 d = float2(cos(i * 0.5236), sin(i * 0.5236)) * px; near_ = max(near_, step(0.5, SceneTextureLookup(uv + d * 2.2, 25, false).r)); far_ += step(0.5, SceneTextureLookup(uv + d * 6, 25, false).r) / 12; }
float beat = 0.85 + 0.15 * sin(T * 4); float3 gold = float3(1, 0.62, 0.18);
return Picture.rgb + gold * ((1 - in_) * (near_ * 1.1 + far_ * 0.45) + in_ * 0.05) * beat;""", 3, Picture=(picture, 'Color'), Marks=(marks, 'Color'), T=T), unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    return k.done()

flame, plan, outline = make_flame(), make_map(), make_outline()


# ---- the room ----
fresh('/Game/Raid/Lounge')

def box(tag, where, size, paint, yaw=0, tilt=(0, 0)): return model(CUBE, where, yaw, size, tag, paint, tilt)
def tube(tag, where, size, paint, tilt=(0, 0), yaw=0): return model(TUBE, where, yaw, size, tag, paint, tilt)
W, D = WIDE / 2, DEEP / 2

box('Floor', (0, 2, -0.5), (WIDE + 6, DEEP + 10, 0.5), floor)
box('Wall', (0, -D - 0.4, 0), (WIDE + 2, 0.8, TALL), wall)
for side in (-1, 1):
    box('Wall', (side * (W + 0.4), 1.5, 0), (0.8, DEEP + 3, TALL), wall)
    box('Beam', (side * (W - 0.12), 1.5, TALL), (0.55, DEEP + 3, 0.4), beam)
    box('Skirt', (side * (W - 0.05), 1.5, 0), (0.12, DEEP + 3, 0.35), beam)
box('Beam', (0, -D + 0.12, TALL), (WIDE, 0.55, 0.4), beam)
box('Skirt', (0, -D + 0.05, 0), (WIDE, 0.12, 0.35), beam)
def post(x, y):
    box('Post', (x, y, 0), (0.45, 0.45, TALL), beam)
    for z in (0.35, 3.1): box('Post', (x, y, z), (0.50, 0.50, 0.07), gold)
    for z in (0.44, 3.19): box('Post', (x, y, z), (0.47, 0.47, 0.025), teal)
for x in (-W + 0.3, -3.6, 3.6, W - 0.3): post(x, -D + 0.22)
for side in (-1, 1):
    for y in (-1.5, 3.2): post(side * (W - 0.22), y)

# the hearth, between two old pillars
for side in (-1, 1): model(DAWN + 'Pillar_Large', (side * 1.95, -D + 0.75, 0), 0, 0.62, 'Hearth')
box('Hearth', (0, -D + 0.55, 2.55), (3.6, 1.3, 0.45), wall)
box('Hearth', (0, -D + 0.40, 3.0), (2.8, 0.9, TALL - 3.0), wall)
box('Hearth', (0, -D + 0.7, 0), (4.6, 2.0, 0.16), wall)
for side in (-1, 1): box('Hearth', (side * 1.3, -D + 0.4, 0.16), (0.5, 0.8, 2.4), wall)
box('Hearth', (0, -D + 0.16, 0.16), (2.4, 0.3, 2.4), coal)
box('Coals', (0, -D + 0.62, 0.16), (1.7, 0.6, 0.12), coal)
for i, (x, a) in enumerate(((-0.35, 8), (0.3, -14), (0.0, 24))): tube('Log', (x + 0.62, -D + 0.62 + 0.62 * math.sin(math.radians(a)), 0.34 + i * 0.13), (0.17, 0.17, 1.25), beam, (0, 90), a)
for x, s in ((-0.45, 1.0), (0.05, 1.35), (0.5, 0.9)):
    for turn in (-25, 35): model(PLANE, (x, -D + 0.65, 0.25 + s * 0.75), turn, (0.9 * s, 1.5 * s, 1), 'Flame', flame, (90, 0), False, False)

for side in (-1, 1): model(PLANE, (side * 2.9 , -D + 0.06, 3.35), 0, (1.0, 2.5, 1), 'Banner', flag, (90, 0), False)

box('Inlay', (0, -D + 0.12, 0.35), (WIDE, 0.10, 0.025), teal)
for side in (-1, 1): box('Inlay', (side * (W - 0.10), 1.5, 0.35), (0.06, DEEP + 3, 0.025), teal)
rugs = model(PLANE, (0, 0.2, 0.012), 0, (6.2, 4.1, 1), 'Rug', rug, middle=False)

def haven(name, where, yaw=0, size=1, tag=None, tilt=(0, 0)): return model(HAVEN + name + '/SM_' + name, where, yaw, size, tag or name, None, tilt)

# the chest: loot
cx, cy = 5.7, -4.35
haven('treasure_chest', (cx, cy, 0.09), 0, 1.85, 'Chest')
box('Chest', (cx, cy, 0), (2.3, 1.5, 0.09), beam)
box('Chest', (cx, cy, 0.03), (2.36, 1.56, 0.025), teal)

# the book on its table: roster
bx, by = -5.6, 0.4
haven('round_wooden_table_01', (bx, by, 0), 0, 1.22, 'Desk')
TOP = 1.232
box('Book', (bx, by + 0.12, TOP), (1.02, 0.70, 0.05), leather)
for side in (-1, 1):
    box('Book', (bx + side * 0.245, by + 0.12, TOP + 0.05), (0.47, 0.62, 0.07), paper, 0, (0, side * -4))
    for i in range(7): box('Book', (bx + side * 0.245, by - 0.10 + i * 0.07, TOP + 0.115), (0.36 - 0.07 * (i % 3), 0.016, 0.006), coal, 0, (0, side * -4))
box('Book', (bx, by + 0.12, TOP + 0.03), (0.03, 0.72, 0.09), gold)
haven('book_encyclopedia_set_01', (bx - 0.05, by - 0.55, TOP), 184, 1.15)

# the notice board on the back wall
nx, nz = -6.0, 1.15
box('Board', (nx, -D + 0.12, nz), (2.7, 0.12, 1.85), oak)
for z in (nz - 0.08, nz + 1.80): box('Board', (nx, -D + 0.18, z), (2.95, 0.2, 0.14), beam)
for x in (-1.4, 1.4): box('Board', (nx + x, -D + 0.18, nz - 0.08), (0.14, 0.2, 2.02), beam)
for x, z, w, h, a in ((-0.85, 0.75, 0.6, 0.8, 4), (-0.1, 0.95, 0.55, 0.65, -3), (0.75, 0.62, 0.7, 0.95, 2), (-0.15, 0.2, 0.5, 0.55, 6), (-0.9, 0.15, 0.5, 0.42, -5)):
    box('Board', (nx + x, -D + 0.20, nz + z), (w, 0.02, h), paper, 0, (0, a))
    model(BALL, (nx + x, -D + 0.225, nz + z + h - 0.09), 0, 0.055, 'Board', gold)

# the war table: where the raid goes
tx, ty = 5.2, 1.0
haven('gothic_coffee_table', (tx, ty, 0), 0, (1.75, 1.75, 1.65), 'Table')
HIGH = 0.925
model(PLANE, (tx, ty, HIGH + 0.03), 0, (2.0, 2.0, 1), 'Table', plan, middle=False, shadow=False)
for x, y, p in ((0.36, -0.05, gold), (0.55, -0.22, beam), (0.15, -0.40, beam), (-0.62, 0.42, gold), (-0.45, 0.55, gold), (-0.75, 0.25, gold), (-0.52, 0.30, gold)):
    tube('Table', (tx + x, ty + y, HIGH), (0.09, 0.09, 0.05), p)
    model('/Engine/BasicShapes/Cone', (tx + x, ty + y, HIGH + 0.05), 0, (0.075, 0.075, 0.17), 'Table', p)

# to sit, to store, to drink from
haven('ArmChair_01', (-3.0, -2.9, 0), 215, 1.12)
haven('ArmChair_01', (3.0, -2.9, 0), 145, 1.12)
haven('wooden_bookshelf_worn', (-W + 0.42, -2.4, 0), 90, 1.15)
SHELF = 0.03
for z in (0.62, 1.12, 1.62): haven('book_encyclopedia_set_01', (-W + 0.62, -2.4 + 0.25 * math.sin(z * 9), z + SHELF), -90, 1.2)
haven('GothicCabinet_01', (W - 0.65, -2.1, 0), 90, 1.1)
for x, y, a in ((7.75, 3.0, 20), (7.0, 3.35, 80), (-7.7, 3.4, 40)): haven('wine_barrel_01', (x, y, 0), a, 1.05)
haven('jug_01', (7.0, 3.35, 0.92), 30, 1.3)
haven('brass_goblets', (tx - 0.95, ty - 0.95, HIGH), 20, 0.9)
haven('brass_candleholders', (bx + 0.45, by - 0.45, TOP), 0, 0.55)
haven('seadogs_compass', (tx + 0.95, ty + 0.95, HIGH), 30, 2.0)
for side in (-1, 1):
    haven('kite_shield', (side * 3.6, -D + 0.52, 1.75), 0, 0.85)
haven('antique_estoc', (0, -D + 0.92, 3.32), 0, 1.35, tilt=(0, 90))
haven('wooden_lantern_01', (-1.6, -D + 1.1, 3.0), 10, 1.0)

def candle(x, y, z, h=0.18):
    tube('Candle', (x, y, z), (0.055, 0.055, h), wax)
    model(PLANE, (x, y, z + h + 0.055), 40, (0.10, 0.15, 1), 'Flame', flame, (90, 0), False, False)
for x, y, h in ((tx + 1.05, ty - 1.05, 0.2), (tx - 1.05, ty + 1.02, 0.15)): candle(x, y, HIGH, h)

# a wheel of candles would hide the room from above, so the light comes from the walls
def torch(x, y, face):
    model(DUSK + 'SM_Dusk_WallA_Endcap_Firepit', (x, y, 0), face, 0.72, 'Torch')
    for turn in (0, 60, 120): model(PLANE, (x, y, 2.62), turn, (0.6, 0.95, 1), 'Flame', flame, (90, 0), False, False)
torches = ((-W + 0.75, -4.6, 0), (W - 0.75, -5.2, 180), (-W + 0.75, 5.0, 0), (W - 0.75, 4.6, 180))
for x, y, a in torches: torch(x, y, a)

def light(where, colour, power, reach, name, shadows=False, size=12):
    lamp(where, colour, power, reach, name)
    a = actors.get_all_level_actors()[-1]
    c = [x for x in actors.get_all_level_actors() if x.get_actor_label().startswith(name)][-1].get_component_by_class(unreal.PointLightComponent)
    tune(c, cast_shadows=shadows, source_radius=size)
light((0, -D + 1.35, 1.25), (255, 152, 84), 120, 15, 'HearthLight', True, 25)
for x, y, a in torches: light((x * 0.94, y, 2.9), (255, 158, 92), 24, 8, 'TorchLight')
light((bx + 0.1, by - 0.2, 1.75), (255, 170, 92), 9, 4, 'CandleLight')
light((tx, ty, 1.7), (70, 210, 255), 9, 4.5, 'MapLight')
light((cx, cy + 1.2, 0.9), (255, 190, 110), 5, 3, 'ChestLight')

moon = put(unreal.DirectionalLight, (0, 0, 12), (0, -58, -62), 'Moon').get_component_by_class(unreal.DirectionalLightComponent)
tune(moon, mobility=unreal.ComponentMobility.MOVABLE, intensity=0.9, light_color=unreal.Color(r=150, g=185, b=255), light_source_angle=3.0)
sky = put(unreal.SkyLight, (0, 0, 10), name='SkyLight').get_component_by_class(unreal.SkyLightComponent)
tune(sky, mobility=unreal.ComponentMobility.MOVABLE, source_type=unreal.SkyLightSourceType.SLS_SPECIFIED_CUBEMAP, cubemap=unreal.load_asset('/Engine/EngineResources/GrayLightTextureCube'),
     intensity=0.7, light_color=unreal.Color(r=130, g=145, b=185), lower_hemisphere_is_black=False)
glow = unreal.WeightedBlendables(array=[unreal.WeightedBlendable(weight=1.0, object=outline)])
look_through(auto_exposure_method=unreal.AutoExposureMethod.AEM_MANUAL, auto_exposure_apply_physical_camera_exposure=False, auto_exposure_bias=0.9, bloom_intensity=0.7, vignette_intensity=0.6,
             film_slope=0.92, film_toe=0.6, ambient_occlusion_intensity=0.8, ambient_occlusion_radius=80.0, motion_blur_amount=0.0)
look = [a for a in actors.get_all_level_actors() if isinstance(a, unreal.PostProcessVolume)][0]
s = look.get_editor_property('settings'); s.set_editor_property('weighted_blendables', glow); look.set_editor_property('settings', s)
put(unreal.PlayerStart, (0, 9, 2))
kind = unreal.load_class(None, '/Script/Raid.LoungeGame')
world = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_editor_world().get_world_settings()
if kind: world.set_editor_property('default_game_mode', kind)
else: unreal.log_warning('OUT build the C++ first, the lounge has no game')
levels.save_current_level()
unreal.log('OUT made %d things' % len(actors.get_all_level_actors()))
