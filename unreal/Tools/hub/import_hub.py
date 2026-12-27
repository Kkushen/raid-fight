# Takes the parts of hub.py into Unreal, as /Game/Raid/Hub/SM_Hub_..., and makes what they are painted with from looks.py.
# Run it like make_arena.py, after import_furniture.py, hub.py and screens.py. Then make_lounge.py puts the room together.
import glob, os, sys
import unreal
ROOT = unreal.Paths.convert_relative_path_to_full(unreal.Paths.project_dir())
sys.path[:0] = [ROOT + 'Tools', ROOT + 'Tools/hub']
from kit import *
from looks import SOLID, LIGHT, SCREEN
FROM = os.path.abspath(ROOT + '../fetch/hub').replace('\\', '/') + '/'
TO = '/Game/Raid/Hub/'
tools = unreal.AssetToolsHelpers.get_asset_tools()
P, S = unreal.MaterialProperty, unreal.MaterialSamplerType

def lin(h): return tuple((lambda x: x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4)(int(h[i:i + 2], 16) / 255) for i in (0, 2, 4))
def bring(file, name, options=None):
    t = unreal.AssetImportTask(); tune(t, filename=file, destination_path=TO[:-1], destination_name=name, automated=True, replace_existing=True, save=True)
    if options: t.set_editor_property('options', options)
    tools.import_asset_tasks([t]); return unreal.load_asset(TO + name)
def number(k, name, v): return k.node(unreal.MaterialExpressionScalarParameter, parameter_name=name, default_value=v)
def colour(k, name): return k.node(unreal.MaterialExpressionVectorParameter, parameter_name=name, default_value=unreal.LinearColor(1, 1, 1, 1))
def picture_at(k, name, path, kind, uv):
    e = k.node(unreal.MaterialExpressionTextureSampleParameter2D, parameter_name=name, texture=unreal.load_asset(path), sampler_type=kind, sampler_source=unreal.SamplerSourceMode.SSM_WRAP_WORLD_GROUP_SETTINGS)
    lib.connect_material_expressions(uv, '', e, 'UVs'); return e

def solid():
    """A surface with a picture. Red in the corners of the model marks edges that are rubbed, green is a number of its own for each piece."""
    k = Paint('M_Hub')
    uv = k.code('return UV / Size;', 2, UV=k.node(unreal.MaterialExpressionTextureCoordinate), Size=number(k, 'Size', 1))
    base = '/Game/PolyHaven/smooth_concrete_floor/T_smooth_concrete_floor_'
    c, m, n = picture_at(k, 'Colour', base + 'Colour', S.SAMPLERTYPE_COLOR, uv), picture_at(k, 'Mixed', base + 'Mixed', S.SAMPLERTYPE_MASKS, uv), picture_at(k, 'Normal', base + 'Normal', S.SAMPLERTYPE_NORMAL, uv)
    v = k.node(unreal.MaterialExpressionVertexColor); wear = number(k, 'Wear', .5)
    k.out(k.code("""float l = dot(C, float3(0.3, 0.59, 0.11));
float3 base = lerp(Tint.rgb * min(1, l * 2.4), min(1, Tint.rgb * 1.6) * min(1, C * 2), Keep) * (0.72 + 0.35 * V.g) * lerp(0.6, 1, M.r) * Light;
return lerp(base, Edge.rgb, saturate(V.r * Wear * (l + 0.55)));""", 3, C=(c, 'RGB'), M=(m, 'RGB'), V=v, Tint=colour(k, 'Tint'), Edge=colour(k, 'Edge'), Keep=number(k, 'Keep', 0), Wear=wear, Light=number(k, 'Light', 1)), P.MP_BASE_COLOR)
    k.out(k.code('return lerp(From, To, saturate((M.g - 0.2) / 0.7)) - V.r * Wear * 0.08;', 1, M=(m, 'RGB'), V=v, Wear=wear, From=number(k, 'From', .3), To=number(k, 'To', .6)), P.MP_ROUGHNESS)
    k.out(number(k, 'Metal', 0), P.MP_METALLIC)
    k.out(k.code('return normalize(float3(N.xy * Bump, N.z));', 3, N=(n, 'RGB'), Bump=number(k, 'Bump', 1)), P.MP_NORMAL)
    return k.done()

def light():
    k = Paint('M_HubLight'); k.out(k.node(unreal.MaterialExpressionConstant, r=0), P.MP_BASE_COLOR)
    k.out(k.code('return Tint.rgb * Power;', 3, Tint=colour(k, 'Tint'), Power=number(k, 'Power', 1)), P.MP_EMISSIVE_COLOR); return k.done()

def screen():
    k = Paint('M_HubScreen'); uv = k.node(unreal.MaterialExpressionTextureCoordinate)
    c = picture_at(k, 'Picture', TO + 'T_screen_quests', S.SAMPLERTYPE_COLOR, uv)
    k.out(k.node(unreal.MaterialExpressionConstant, r=0.01), P.MP_BASE_COLOR); k.out(k.node(unreal.MaterialExpressionConstant, r=0.18), P.MP_ROUGHNESS)
    k.out(k.code('return C * Power;', 3, C=(c, 'RGB'), Power=number(k, 'Power', 1)), P.MP_EMISSIVE_COLOR); return k.done()

def holo():
    """The land on the war table, drawn in light: shores, lines of height, and a slow sweep. V says how high it is."""
    k = Paint('M_HubMap'); tune(k.m, blend_mode=unreal.BlendMode.BLEND_ADDITIVE, shading_model=unreal.MaterialShadingModel.MSM_UNLIT, two_sided=False)
    k.out(k.code("""float2 q = (P.xy - float2(0, 75)) / 115; float r = length(q), h = 1 - UV.y;
float w = fwidth(h) + 0.0005, land = smoothstep(0.0, 0.02, h), high = h * 14, line_ = 1 - saturate(abs(frac(high) - 0.5) * 2 / (fwidth(high) * 1.6 + 0.001) - 0.0);
line_ = 1 - saturate((0.5 - abs(frac(high) - 0.5)) / (fwidth(high) * 1.1 + 0.001));
float2 g = abs(frac(q * 7) - 0.5); float2 gw = fwidth(q * 7) * 0.9 + 0.001; float grid = saturate(1 - min((0.5 - g.x) / gw.x, (0.5 - g.y) / gw.y));
float rim = smoothstep(0.014, 0.0, abs(r - 0.975)), sweep = pow(frac(atan2(q.y, q.x) / 6.2831853 - T * 0.04), 12);
float3 sea = float3(0.02, 0.09, 0.16), blue = float3(0.10, 0.46, 0.80), snow = float3(0.75, 0.9, 1.0);
float slope = saturate(1 - N.z); float3 c = lerp(sea * 0.5, lerp(blue * 0.16, snow * 0.55, smoothstep(0.35, 0.95, h)) * (0.5 + slope * 1.8), land);
c += blue * (line_ * land * 0.55 + grid * 0.10 + rim * 1.6 + sweep * 0.25);
float2 goal = float2(0.24, -0.20); float d = length(q - goal), beat = frac(T * 0.5); float3 gold = float3(1.0, 0.55, 0.16);
c += gold * (smoothstep(0.012, 0, abs(d - 0.055)) * 2 + smoothstep(0.022, 0.012, d) * 3 + smoothstep(0.010, 0, abs(d - 0.055 - beat * 0.13)) * (1 - beat));
float2 a = float2(-0.55, 0.45), b = goal; float s = saturate(dot(q - a, b - a) / dot(b - a, b - a)); float way = step(length(q - lerp(a, b, s) - float2(0, 0.06 * sin(s * 9))), 0.007) * step(0.45, frac(s * 14 - T * 0.4)) * step(0.06, d);
return (c + gold * way * 2) * step(r, 0.99);""", 3, P=k.node(unreal.MaterialExpressionWorldPosition), N=k.node(unreal.MaterialExpressionVertexNormalWS), UV=k.node(unreal.MaterialExpressionTextureCoordinate), T=k.node(unreal.MaterialExpressionTime)), P.MP_EMISSIVE_COLOR)
    return k.done()

def far():
    """The mountains outside, in the last light. It lies in the valleys as mist, and lights show where people live."""
    k = Paint('M_HubFar'); tune(k.m, shading_model=unreal.MaterialShadingModel.MSM_UNLIT); W = k.node(unreal.MaterialExpressionWorldPosition)
    a = k.picture(NOISE, k.code('return P.xy / 2600 + P.z / 5200;', 2, P=W))
    k.out(k.code("""float3 w = P / 100; float away = saturate((-w.y - 45) / 380), up = saturate((w.z + 104 - away * 62) / 46);
float3 n = normalize(N + float3(A.r - 0.45, A.g - 0.45, 0) * 1.1);
float sun = saturate(dot(n, normalize(float3(-0.75, 0.35, 0.42)))), sky = 0.5 + 0.5 * n.z;
float3 rock = float3(0.030, 0.036, 0.050), snow = float3(0.30, 0.34, 0.42); float white = smoothstep(0.72, 0.95, up + (n.z - 0.7) * 0.7 + (A.r - 0.45) * 0.5);
float3 c = lerp(rock, snow, white) * (sky * float3(0.40, 0.58, 0.95) + sun * float3(1.5, 0.75, 0.42));
float3 mist = lerp(float3(0.060, 0.090, 0.150), float3(0.24, 0.21, 0.27), away * away);
float2 cell = floor(w.xy / 2.2), at = frac(w.xy / 2.2) - 0.5; float id = frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453), town = smoothstep(26, 6, length(w.xy - float2(-26, -92))) + smoothstep(20, 4, length(w.xy - float2(34, -118)));
float lamp = step(1 - 0.35 * saturate(town), id) * smoothstep(0.16, 0.05, length(at));
return lerp(lerp(c, mist, saturate(exp(-up * 6.5) * 0.92 + away * 0.6)), float3(1.6, 0.85, 0.30), lamp * 0.9) * 0.30;""", 3, P=W, N=k.node(unreal.MaterialExpressionVertexNormalWS), A=a), P.MP_EMISSIVE_COLOR)
    return k.done()

def coal():
    k = Paint('M_HubCoal'); T, W = k.node(unreal.MaterialExpressionTime), k.node(unreal.MaterialExpressionWorldPosition)
    t = k.picture(NOISE, k.code('return W.xz * 0.011 + W.y * 0.007;', 2, W=W)); k.out(k.node(unreal.MaterialExpressionConstant, r=0.012), P.MP_BASE_COLOR); k.out(k.node(unreal.MaterialExpressionConstant, r=0.8), P.MP_ROUGHNESS)
    k.out(k.code('float low = saturate(1 - (W.z - 62) / 75); float v = smoothstep(0.45, 0.8, N.r + 0.07 * sin(T * 1.7 + W.x * 0.09)); return float3(1, 0.20, 0.035) * (v * 1.6 + 0.12) * low * low;', 3, W=W, N=t, T=T), P.MP_EMISSIVE_COLOR); return k.done()

for name, _ in SCREEN.values():
    t = bring(FROM + name, 'T_' + name[:-4]); tune(t, srgb=True, never_stream=True); assets.save_loaded_asset(t)
bring(FROM + 'mirror.hdr', 'T_Hub_Mirror')
def instance(name, parent, numbers={}, colours={}, pictures={}):
    path = TO + 'MI_Hub_' + name
    i = unreal.load_asset(path) if assets.does_asset_exist(path) else tools.create_asset('MI_Hub_' + name, TO[:-1], unreal.MaterialInstanceConstant, unreal.MaterialInstanceConstantFactoryNew())
    i.set_editor_property('parent', parent)
    for n, v in numbers.items(): lib.set_material_instance_scalar_parameter_value(i, n, v)
    for n, v in colours.items(): lib.set_material_instance_vector_parameter_value(i, n, unreal.LinearColor(*lin(v), 1))
    for n, v in pictures.items(): lib.set_material_instance_texture_parameter_value(i, n, unreal.load_asset(v))
    lib.update_material_instance(i); assets.save_loaded_asset(i); return i
looks = dict(holo=holo(), far=far(), coal=coal())
a, b, c = solid(), light(), screen()
for n, k in SOLID.items():
    base = '/Game/PolyHaven/%s/T_%s_' % (k['picture'], k['picture'])
    looks[n] = instance(n, a, dict(Size=k['size'], Keep=k['keep'], Wear=k['wear'], Bump=k['bump'], Metal=k['metal'], From=k['rough'][0], To=k['rough'][1], Light=k['light']), dict(Tint=k['tint'], Edge=k['edge']), {x: base + x for x in ('Colour', 'Mixed', 'Normal')})
for n, (tint, power) in LIGHT.items(): looks[n] = instance(n, b, dict(Power=power), dict(Tint=tint))
for n, (file, power) in SCREEN.items(): looks[n] = instance(n, c, dict(Power=power), {}, dict(Picture=TO + 'T_' + file[:-4]))

if 'paint' not in sys.argv:
    for file in sorted(glob.glob(FROM + 'SM_Hub_*.fbx')):
        o = unreal.FbxImportUI(); tune(o, import_mesh=True, import_materials=False, import_textures=False, import_as_skeletal=False, automated_import_should_detect_type=False, mesh_type_to_import=unreal.FBXImportType.FBXIT_STATIC_MESH)
        tune(o.static_mesh_import_data, combine_meshes=True, auto_generate_collision=False, generate_lightmap_u_vs=False, vertex_color_import_option=unreal.VertexColorImportOption.REPLACE, normal_import_method=unreal.FBXNormalImportMethod.FBXNIM_IMPORT_NORMALS)
        mesh = bring(file, os.path.basename(file)[:-4], o)
        slots = [str(s.get_editor_property('material_slot_name')) for s in mesh.get_editor_property('static_materials')]
        for i, s in enumerate(slots): mesh.set_material(i, looks[s.split('.')[0]])
        assets.save_loaded_asset(mesh); box = mesh.get_bounding_box()
        unreal.log('OUT %s %s to %s, %d triangles, %s' % (mesh.get_name(), [round(v) for v in box.min.to_tuple()], [round(v) for v in box.max.to_tuple()], mesh.get_num_triangles(0), ' '.join(slots)))
