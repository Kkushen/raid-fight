# Builds /Game/Raid/Arena, the hall of Morvane: a stone platform in a lake of lava, inside a fortress.
# Run it in the Unreal editor, or without one:  UnrealEditor-Cmd RaidFight.uproject -run=pythonscript -script=<full path> -AllowCommandletRendering
# Needs Epic's free packs "Paragon: Grux", "Paragon: Gideon" and "Paragon: Agora and Monolith Environment" in Content.
import math, random
import unreal

levels = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
actors = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
assets = unreal.EditorAssetLibrary
lib = unreal.MaterialEditingLibrary
random.seed(4)

DUSK = '/Game/ParagonProps/Monolith/Dusk/Meshes/'
ROCK = '/Game/ParagonProps/Monolith/Rocks/Meshes/'
LAVA = '/Game/ParagonGrux/Characters/Global/MaterialLayers/Special/'
CRACK = '/Game/ParagonGrux/Characters/Heroes/Grux/Skins/Tier_2/Grux_Beetle_Molten/Materials/FX/T_Tile_Lava_crack'
NOISE = '/Game/ParagonGideon/FX/Materials/MaterialFunctions/Textures/Noise/T_Perlin_Noise_M'
STONE = '/Game/KiteDemo/Textures/T_CliffRockTile_03_D'
STONE_N = '/Game/ParagonProps/Monolith/Dusk/Textures/T_RockTile_N'

PLATFORM = 27.0     # metres. The fight uses up to 25
WALLS = 52.0
GATE = 25.0         # degrees, straight ahead of the camera when a fight begins
LAVA_Z = -3.6


# ---- materials ----

def tune(thing, **values):
    for name, v in values.items(): thing.set_editor_property(name, v)

class Paint:
    """A material written mostly as shader code."""
    def __init__(self, name):
        path = '/Game/Raid/' + name
        if assets.does_asset_exist(path):
            self.m = unreal.load_asset(path)
            lib.delete_all_material_expressions(self.m)
        else: self.m = unreal.AssetToolsHelpers.get_asset_tools().create_asset(name, '/Game/Raid', unreal.Material, unreal.MaterialFactoryNew())
        self.row = 0

    def node(self, kind, x=-900, **values):
        self.row += 160
        e = lib.create_material_expression(self.m, kind, x, self.row)
        for k, v in values.items(): e.set_editor_property(k, v)
        return e

    def code(self, text, size, **inputs):
        kinds = {1: unreal.CustomMaterialOutputType.CMOT_FLOAT1, 2: unreal.CustomMaterialOutputType.CMOT_FLOAT2, 3: unreal.CustomMaterialOutputType.CMOT_FLOAT3}
        e = self.node(unreal.MaterialExpressionCustom, -300, code=text, output_type=kinds[size])
        slots = []
        for n in inputs:
            i = unreal.CustomInput()
            i.set_editor_property('input_name', n)
            slots.append(i)
        e.set_editor_property('inputs', slots)
        for n, source in inputs.items():
            if isinstance(source, tuple): lib.connect_material_expressions(source[0], source[1], e, n)
            else: lib.connect_material_expressions(source, '', e, n)
        return e

    def picture(self, path, uv, normal=False):
        t = unreal.load_asset(path)
        kind = unreal.MaterialSamplerType.SAMPLERTYPE_NORMAL if normal else unreal.MaterialSamplerType.SAMPLERTYPE_COLOR if t.get_editor_property('srgb') else \
            unreal.MaterialSamplerType.SAMPLERTYPE_MASKS if t.get_editor_property('compression_settings') == unreal.TextureCompressionSettings.TC_MASKS else unreal.MaterialSamplerType.SAMPLERTYPE_LINEAR_COLOR
        if t.get_editor_property('compression_settings') == unreal.TextureCompressionSettings.TC_GRAYSCALE:
            kind = unreal.MaterialSamplerType.SAMPLERTYPE_GRAYSCALE if t.get_editor_property('srgb') else unreal.MaterialSamplerType.SAMPLERTYPE_LINEAR_GRAYSCALE
        e = self.node(unreal.MaterialExpressionTextureSample, -600, texture=t, sampler_type=kind, sampler_source=unreal.SamplerSourceMode.SSM_WRAP_WORLD_GROUP_SETTINGS)
        lib.connect_material_expressions(uv, '', e, 'UVs')
        return (e, 'RGB')

    def out(self, node, prop): lib.connect_material_property(node, '', prop)

    def done(self):
        lib.recompile_material(self.m)
        assets.save_loaded_asset(self.m)
        return self.m


SLABS = """
float2 p = P.xy / 100; float r = length(p), a = atan2(p.y, p.x) / 6.2831853 + 0.5;
float ring = floor(r / 3.6), across = frac(r / 3.6) * 3.6;
float n = max(6, round(6.2831853 * (ring + 0.5) * 3.6 / 4.4));
float turn = frac(a + ring * 0.137) * n, slab = floor(turn), arc = 6.2831853 * r / n;
float along = frac(turn) * arc;
float edge = min(min(across, 3.6 - across), min(along, arc - along));
float id = frac(sin(ring * 41.7 + slab * 17.3) * 9135.7), id2 = frac(id * 57.31);
float band = smoothstep(0.42, 0.38, abs(r - 16.2)) + smoothstep(0.3, 0.26, abs(r - 25.6));
"""


def make_floor():
    k = Paint('M_Floor')
    P = k.node(unreal.MaterialExpressionWorldPosition)
    T = k.node(unreal.MaterialExpressionTime)
    uv = k.code(SLABS + 'float s = sin(id * 6.28), c = cos(id * 6.28); return mul(float2x2(c, -s, s, c), p) / 5.5 + float2(id, id2);', 2, P=P)
    stone, bumps = k.picture(STONE, uv), k.picture(STONE_N, uv, True)
    crack = k.picture(CRACK, k.code('return P.xy / 1150 + 0.31;', 2, P=P))
    cloud = k.picture(NOISE, k.code('return P.xy / 3100 + 0.2;', 2, P=P))
    heat = k.code("""
float r = length(P.xy) / 100;
float where = saturate((Cloud.r - 0.42) * 3.5 + smoothstep(18, 27, r) * 0.75) * lerp(0.28, 1, smoothstep(15, 26, r));
return Crack.r * where;""", 1, P=P, Crack=crack, Cloud=cloud)
    k.out(k.code(SLABS + """
float3 c = Stone; float grey = dot(c, float3(0.3, 0.6, 0.1));
c = lerp(grey.xxx, c, 0.45) * float3(0.30, 0.285, 0.30) * lerp(0.62, 1.12, id);
c *= lerp(0.22, 1, smoothstep(0.015, 0.09, edge)) * lerp(0.75, 1, smoothstep(0.05, 0.5, edge));
c = lerp(c, float3(0.42, 0.27, 0.12) * (0.6 + grey), saturate(band));
return c * (1 - saturate(Heat * 1.5) * 0.8);""", 3, P=P, Stone=stone, Heat=heat), unreal.MaterialProperty.MP_BASE_COLOR)
    k.out(k.code(SLABS + 'return saturate(lerp(0.72, 0.5, id2) + (Stone.g - 0.3) * 0.35 - saturate(band) * 0.2);', 1, P=P, Stone=stone), unreal.MaterialProperty.MP_ROUGHNESS)
    k.out(k.code(SLABS + 'return saturate(band) * 0.85;', 1, P=P), unreal.MaterialProperty.MP_METALLIC)
    k.out(k.code('float b = 0.7 + 0.3 * sin(T * 0.9 + P.x * 0.004 + P.y * 0.003); return lerp(float3(1, 0.10, 0.01), float3(1, 0.42, 0.07), saturate(Heat * 1.6)) * Heat * b * 9;', 3, P=P, T=T, Heat=heat), unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    k.out(k.code('return normalize(float3(N.xy * 0.8, N.z));', 3, N=bumps), unreal.MaterialProperty.MP_NORMAL)
    return k.done()


def make_lava():
    k = Paint('M_Lava')
    P = k.node(unreal.MaterialExpressionWorldPosition)
    T = k.node(unreal.MaterialExpressionTime)
    drift = k.picture(NOISE, k.code('return P.xy / 4600 + T * float2(0.0045, 0.003);', 2, P=P, T=T))
    warp = 'float2 w = (Drift.rg - 0.5) * 0.35;'
    flow = k.code(warp + ' return P.xy / 1500 + w + T * float2(0.006, -0.0035);', 2, P=P, T=T, Drift=drift)
    crust, bumps = k.picture(LAVA + 'T_LavaFloor_02_D', flow), k.picture(LAVA + 'T_LavaFloor_02_N', flow, True)
    crack = k.picture(CRACK, k.code(warp + ' return P.xy / 2300 + w * 1.4 + T * float2(0.006, -0.0035) * 0.65;', 2, P=P, T=T, Drift=drift))
    cloud = k.picture(NOISE, k.code('return P.xy / 2700 - T * float2(0.004, 0.006);', 2, P=P, T=T))
    heat = k.code("""
float pools = smoothstep(0.50, 0.72, Cloud.r * 0.55 + Drift.r * 0.45);
return saturate(Crack.r * 1.1 + pools - (1 - pools) * 0.1 - Crust.r * 0.35 * (1 - pools));""", 1, Cloud=cloud, Drift=drift, Crack=crack, Crust=crust)
    k.out(k.code('return Crust * 0.16 * (1 - Heat);', 3, Crust=crust, Heat=heat), unreal.MaterialProperty.MP_BASE_COLOR)
    k.out(k.code('float3 c = lerp(float3(0.55, 0.03, 0.004), float3(1, 0.20, 0.02), saturate(Heat * 2)); c = lerp(c, float3(1, 0.55, 0.14), saturate(Heat * 2 - 1.1)); return c * (0.04 + Heat * Heat * 7) * lerp(0.6, 1.25, Crust.r);', 3, Heat=heat, Crust=crust), unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    k.out(k.code('return lerp(0.75, 0.35, Heat);', 1, Heat=heat), unreal.MaterialProperty.MP_ROUGHNESS)
    k.out(k.code('return normalize(float3(N.xy * (1 - Heat * 0.7), N.z));', 3, N=bumps, Heat=heat), unreal.MaterialProperty.MP_NORMAL)
    return k.done()


def make_flame():
    k = Paint('M_Flame')
    tune(k.m, blend_mode=unreal.BlendMode.BLEND_ADDITIVE, shading_model=unreal.MaterialShadingModel.MSM_UNLIT, two_sided=True)
    uv = k.node(unreal.MaterialExpressionTextureCoordinate)
    T = k.node(unreal.MaterialExpressionTime)
    P = k.node(unreal.MaterialExpressionObjectPositionWS)
    a = k.picture(NOISE, k.code('return float2(UV.x * 0.33, UV.y * 0.30 + T * 0.62) + frac(P.xy * 0.0137);', 2, UV=uv, T=T, P=P))
    b = k.picture(NOISE, k.code('return float2(UV.x * 0.62 + 0.4, UV.y * 0.45 + T * 1.05) + frac(P.yx * 0.0171);', 2, UV=uv, T=T, P=P))
    k.out(k.code("""
float up = 1 - UV.y;                              // 0 at the coals, 1 at the tip
float n = A.r * 0.6 + B.r * 0.4;
float x = (UV.x - 0.5) * 2 + (n - 0.5) * 1.5 * up;
float wide = 0.62 * sqrt(saturate(up * 9)) * pow(saturate(1 - up), 0.75);
float body = saturate((wide - abs(x)) * 3.2 + (n - 0.5) * 1.6 - up * 0.25);
body *= smoothstep(0, 0.05, up) * smoothstep(1, 0.8, up) * smoothstep(1, 0.85, abs(UV.x - 0.5) * 2);
return lerp(float3(1, 0.10, 0.01), float3(1, 0.60, 0.18), saturate(body * 1.3 - up * 0.4)) * body * body * 9;""", 3, UV=uv, A=a, B=b), unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    return k.done()


# ---- the level ----

def put(kind, where=(0, 0, 0), turn=(0, 0, 0), name=None):
    a = actors.spawn_actor_from_class(kind, unreal.Vector(*[v * 100 for v in where]), unreal.Rotator(roll=turn[0], pitch=turn[1], yaw=turn[2]))
    if name: a.set_actor_label(name)
    return a

def model(path, where, yaw=0, size=1, name=None, paint=None, tilt=(0, 0), middle=True, shadow=True):
    """Puts the middle of the model's footprint at a place, whatever its own origin is."""
    mesh = unreal.load_asset(path)
    size = size if isinstance(size, tuple) else (size,) * 3
    turn = unreal.Rotator(roll=tilt[0], pitch=tilt[1], yaw=yaw)
    box = mesh.get_bounding_box()
    off = unreal.Vector(-(box.min.x + box.max.x) / 2 * size[0], -(box.min.y + box.max.y) / 2 * size[1], -box.min.z * size[2]) if middle else unreal.Vector()
    off = unreal.MathLibrary.greater_greater_vector_rotator(off, turn)
    a = put(unreal.StaticMeshActor, where, (tilt[0], tilt[1], yaw), name or path.split('/')[-1])
    a.set_actor_location(a.get_actor_location() + off, False, False)
    c = a.static_mesh_component
    c.set_static_mesh(mesh)
    c.set_editor_property('cast_shadow', shadow)
    c.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
    a.set_actor_scale3d(unreal.Vector(*size))
    if paint: c.set_material(0, paint)
    return a

def round_at(distance, degrees, z=0): return (math.cos(math.radians(degrees)) * distance, math.sin(math.radians(degrees)) * distance, z)

def lamp(where, colour, power, reach, name):
    c = put(unreal.PointLight, where, name=name).get_component_by_class(unreal.PointLightComponent)
    tune(c, mobility=unreal.ComponentMobility.MOVABLE, intensity_units=unreal.LightUnits.CANDELAS, intensity=power, light_color=unreal.Color(r=colour[0], g=colour[1], b=colour[2]),
         attenuation_radius=reach * 100, cast_shadows=False, source_radius=30, volumetric_scattering_intensity=0.6)

floor, lava, flame = make_floor(), make_lava(), make_flame()

if assets.does_asset_exist('/Game/Raid/Arena'): levels.load_level('/Game/Raid/Arena')
else: levels.new_level('/Game/Raid/Arena')
for a in actors.get_all_level_actors():
    if not isinstance(a, (unreal.WorldSettings, unreal.Brush)): actors.destroy_actor(a)

# platform, bridge and lake
model('/Engine/BasicShapes/Cylinder', (0, 0, -7), size=(PLATFORM * 2, PLATFORM * 2, 7), name='Platform', paint=floor)
model(DUSK + 'SternInhibitorRing1', (0, 0, -0.18), size=(PLATFORM / 16 + 0.015, PLATFORM / 16 + 0.015, 0.9), name='Rim')
bridge = round_at(PLATFORM + 11, GATE, -1.1)
model('/Engine/BasicShapes/Cube', bridge, GATE, (25, 9, 1.06), 'Bridge', floor)
model('/Engine/BasicShapes/Plane', (0, 0, LAVA_Z), size=(190, 190, 1), name='Lava', paint=lava, shadow=False)

# fortress
count = 20
for i in range(count):
    at = GATE + 360 * i / count
    if i == 0: continue
    if i % 4 == 2: model(DUSK + 'Evil_Barbican_Full_A_Tall', round_at(WALLS, at, LAVA_Z - 0.5), at, 1.4)
    else: model(DUSK + ('Dusk_WallA_Strait02' if i % 2 else 'Dusk_WallA_Strait01'), round_at(WALLS, at, LAVA_Z - 0.5), at + 90, (1.9, 1.6, 1.6))
model(DUSK + 'Evil_Gate_A', round_at(WALLS - 2, GATE, -1.5), GATE + 90, 1.35, 'Gate')
for side in (-1, 1): model(DUSK + 'Grim_Barbican_A', round_at(WALLS + 9, GATE + side * 19, LAVA_Z - 1), GATE + 90, 1.1)
model(DUSK + 'Dusk_Spire_Gate', round_at(190, GATE, -20), GATE + 90, 1.0, 'Keep')
for i in range(9): model(DUSK + 'Dusk_Spawner_Platform_Wall_Vista', round_at(88, GATE + 40 + i * 35, LAVA_Z - 1), GATE + 130 + i * 35, 1.3, 'OuterWall')

# rocks: carrying the platform, and islands in the lava
def rock(distance, at, z, size):
    model(ROCK + random.choice(['SM_RockNordic_01', 'SM_RockNordic_02', 'SM_RockNordic_03']), round_at(distance, at, z), random.uniform(0, 360), size, tilt=(random.uniform(-12, 12), random.uniform(-12, 12)))
for i in range(30):
    at = i * 12 + random.uniform(-3, 3)
    if abs((at - GATE + 180) % 360 - 180) > 12: rock(PLATFORM - 0.3, at, -5.2 + random.uniform(-0.6, 0.2), random.uniform(0.55, 0.8))
for i in range(16):
    at = random.uniform(0, 360)
    if abs((at - GATE + 180) % 360 - 180) > 16: rock(random.uniform(35, 45), at, LAVA_Z - random.uniform(1, 2.5), random.uniform(0.4, 0.8))

# fires around the rim, and the glow of the lake from below
for i in range(10):
    at = GATE + 18 + i * 36
    model(DUSK + 'SM_Dusk_WallA_Endcap_Firepit', round_at(PLATFORM - 0.9, at), at + 180, 1.0, 'Firepit')
    for turn in (GATE + 90, GATE + 150, GATE + 210): model('/Engine/BasicShapes/Plane', round_at(PLATFORM - 0.95, at, 3.75), turn, (1.5, 2.3, 1), 'Flame', flame, tilt=(90, 0), middle=False, shadow=False)
    x, y, _ = round_at(PLATFORM - 1.1, at)
    lamp((x, y, 3.6), (255, 128, 44), 160, 13, 'FireLight')
for i in range(12): lamp(round_at(PLATFORM + 5, i * 30, -1.2), (255, 84, 22), 260, 17, 'LavaLight')

# a cold moon from behind the camera's shoulder against all that fire
moon = put(unreal.DirectionalLight, (0, 0, 30), (0, -48, GATE + 52), 'Moon').get_component_by_class(unreal.DirectionalLightComponent)
tune(moon, mobility=unreal.ComponentMobility.MOVABLE, intensity=7.5, light_color=unreal.Color(r=214, g=220, b=255), light_source_angle=1.0, volumetric_scattering_intensity=0.6, dynamic_shadow_distance_movable_light=9000)
rim = put(unreal.DirectionalLight, (0, 0, 30), (0, -25, GATE + 190), 'Glow').get_component_by_class(unreal.DirectionalLightComponent)
tune(rim, mobility=unreal.ComponentMobility.MOVABLE, intensity=0.6, light_color=unreal.Color(r=255, g=120, b=60), cast_shadows=False)
sky = put(unreal.SkyLight, (0, 0, 10), name='SkyLight').get_component_by_class(unreal.SkyLightComponent)
tune(sky, mobility=unreal.ComponentMobility.MOVABLE, source_type=unreal.SkyLightSourceType.SLS_SPECIFIED_CUBEMAP, cubemap=unreal.load_asset('/Engine/EngineResources/GrayLightTextureCube'),
     intensity=1.0, light_color=unreal.Color(r=150, g=160, b=205), lower_hemisphere_is_black=False)
fog = put(unreal.ExponentialHeightFog, (0, 0, LAVA_Z), name='Fog').get_component_by_class(unreal.ExponentialHeightFogComponent)
tune(fog, fog_density=0.035, fog_height_falloff=0.12, start_distance=1500, fog_inscattering_luminance=unreal.LinearColor(0.040, 0.013, 0.012, 1))

look = put(unreal.PostProcessVolume, name='Look')
look.set_editor_property('unbound', True)
s = look.get_editor_property('settings')
for name, v in dict(auto_exposure_method=unreal.AutoExposureMethod.AEM_MANUAL, auto_exposure_apply_physical_camera_exposure=False, auto_exposure_bias=0.6, bloom_intensity=0.6, vignette_intensity=0.5,
                    film_slope=0.92, film_toe=0.6, ambient_occlusion_intensity=0.7, ambient_occlusion_radius=120.0, motion_blur_amount=0.0).items():
    s.set_editor_property('override_' + name, True)
    s.set_editor_property(name, v)
look.set_editor_property('settings', s)
put(unreal.PlayerStart, (0, -12, 2))
levels.save_current_level()
unreal.log('OUT made %d things' % len(actors.get_all_level_actors()))
