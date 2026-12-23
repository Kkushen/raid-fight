# Builds /Game/Raid/Arena: a warlord's hall of black iron, raised around a golden ring that is far older and far more advanced.
# Run it in the Unreal editor, or without one:  UnrealEditor-Cmd RaidFight.uproject -run=pythonscript -script=<full path> -AllowCommandletRendering
# Needs Epic's free packs "Paragon: Gideon" and "Paragon: Agora and Monolith Environment" in Content.
import math, random
import unreal

levels = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
actors = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
assets = unreal.EditorAssetLibrary
lib = unreal.MaterialEditingLibrary
random.seed(4)

DUSK = '/Game/ParagonProps/Monolith/Dusk/Meshes/'
DAWN = '/Game/ParagonProps/Monolith/Dawn/Meshes/'
NOISE = '/Game/ParagonGideon/FX/Materials/MaterialFunctions/Textures/Noise/T_Perlin_Noise_M'
STONE = '/Game/KiteDemo/Textures/T_CliffRockTile_03_D'
STONE_N = '/Game/ParagonProps/Monolith/Dusk/Textures/T_RockTile_N'

COURT = 34.0        # metres from the middle to the edge of the floor. The fight uses up to 25
WALLS = 49.0        # the hall, beyond the channels of light on both sides
HALO = -50.0        # the ring stands behind the boss, who looks towards +Y where the raid stands
DEEP = -4.0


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
float row = floor(p.y / 3.2), across = frac(p.y / 3.2) * 3.2;
float turn = p.x / 5.6 + frac(row * 0.5) + 0.13 * sin(row * 12.9), slab = floor(turn), along = frac(turn) * 5.6;
float edge = min(min(across, 3.2 - across), min(along, 5.6 - along));
float id = frac(sin(row * 41.7 + slab * 17.3) * 9135.7), id2 = frac(id * 57.31);
#define RING(at, wide) smoothstep(wide + 0.05, wide - 0.03, abs(r - (at)))
float iron = max(RING(25.9, 0.75), max(RING(10.4, 0.42), smoothstep(0.5, 0.42, min(abs(p.x), abs(p.y)) ) * step(10.4, r) * step(r, 25.9)));
"""
GLYPHS = """
float sector = a * 96, tick = floor(sector), h = frac(sin(tick * 78.2) * 4375.8);
float glyph = step(0.2, frac(sector)) * step(frac(sector), 0.8) * smoothstep(0.30, 0.26, abs(r - 25.9)) * step(0.35, h) * step(0.18, abs(frac((r - 25.6) * (1.5 + 2 * h)) - 0.5));
float lines = max(RING(25.05, 0.045), max(RING(26.75, 0.045), max(RING(10.9, 0.04), RING(9.9, 0.04))));
float arm = min(abs(p.x), abs(p.y)); lines = max(lines, smoothstep(0.075, 0.03, arm) * step(10.9, r) * step(r, 25.05));
"""


def make_court():
    k = Paint('M_Court')
    P = k.node(unreal.MaterialExpressionWorldPosition)
    T = k.node(unreal.MaterialExpressionTime)
    uv = k.code(SLABS + 'float s = sin(floor(id * 4) * 1.5708), c = cos(floor(id * 4) * 1.5708); return mul(float2x2(c, -s, s, c), p) / 6 + float2(id, id2);', 2, P=P)
    stone, bumps = k.picture(STONE, uv), k.picture(STONE_N, uv, True)
    cloud = k.picture(NOISE, k.code('return P.xy / 2600 + 0.2;', 2, P=P))
    k.out(k.code(SLABS + """
float grey = dot(Stone, float3(0.3, 0.6, 0.1));
float3 c = lerp(grey.xxx, Stone, 0.25) * float3(0.17, 0.185, 0.215) * lerp(0.7, 1.15, id);
c *= lerp(0.2, 1, smoothstep(0.02, 0.09, edge)) * lerp(0.78, 1, smoothstep(0.05, 0.45, edge)) * lerp(0.7, 1.1, Cloud.r);
return lerp(c, float3(0.20, 0.17, 0.13) * (0.5 + grey), saturate(iron));""", 3, P=P, Stone=stone, Cloud=cloud), unreal.MaterialProperty.MP_BASE_COLOR)
    k.out(k.code(SLABS + 'float wet = smoothstep(0.5, 0.75, Cloud.r); return saturate(lerp(lerp(0.62, 0.45, id2), 0.24, wet * 0.8) + (Stone.g - 0.3) * 0.4) * lerp(1, 0.75, saturate(iron));', 1, P=P, Stone=stone, Cloud=cloud), unreal.MaterialProperty.MP_ROUGHNESS)
    k.out(k.code(SLABS + 'return saturate(iron) * 0.9;', 1, P=P), unreal.MaterialProperty.MP_METALLIC)
    k.out(k.code(SLABS + GLYPHS + """
float wave = 0.55 + 0.45 * sin(T * 1.1 - r * 0.35);
float worn = smoothstep(0.30, 0.48, Cloud.r);
return float3(0.05, 0.62, 0.85) * (lines * 2.6 + glyph * 1.7) * wave * lerp(0.25, 1, worn);""", 3, P=P, T=T, Cloud=cloud), unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    k.out(k.code('return normalize(float3(N.xy * 0.9, N.z));', 3, N=bumps), unreal.MaterialProperty.MP_NORMAL)
    return k.done()


def make_stream():
    """The light that runs through the channels beside the floor."""
    k = Paint('M_Stream')
    tune(k.m, shading_model=unreal.MaterialShadingModel.MSM_UNLIT)
    P = k.node(unreal.MaterialExpressionWorldPosition)
    T = k.node(unreal.MaterialExpressionTime)
    a = k.picture(NOISE, k.code('return P.xy / float2(900, 2600) + T * float2(0.01, -0.05);', 2, P=P, T=T))
    b = k.picture(NOISE, k.code('return P.xy / float2(500, 1500) + T * float2(-0.013, -0.09) + 0.4;', 2, P=P, T=T))
    k.out(k.code('float n = A.r * 0.6 + B.r * 0.4; float v = pow(saturate(1 - abs(n - 0.5) * 6), 3); return lerp(float3(0.002, 0.03, 0.05), float3(0.05, 0.75, 1), v) * (0.35 + v * 2.2);', 3, A=a, B=b), unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    return k.done()


# soft clouds without a texture: CLOUD(result, where, layers)
SMOOTH = """
#define CLOUD(out, at, layers) float out = 0; { float2 q_ = at; float amp_ = 0.5; for (int i_ = 0; i_ < layers; i_++) { \\
    float2 c_ = floor(q_), w_ = frac(q_), e_ = w_ * w_ * w_ * (w_ * (w_ * 6 - 15) + 10); \\
    float4 h_ = frac(sin(float4(dot(c_, float2(127.1, 311.7)), dot(c_ + float2(1, 0), float2(127.1, 311.7)), dot(c_ + float2(0, 1), float2(127.1, 311.7)), dot(c_ + 1, float2(127.1, 311.7)))) * 43758.5453) * 6.2831853; \\
    float2 a_ = lerp(float2(dot(float2(cos(h_.x), sin(h_.x)), w_), dot(float2(cos(h_.z), sin(h_.z)), w_ - float2(0, 1))), float2(dot(float2(cos(h_.y), sin(h_.y)), w_ - float2(1, 0)), dot(float2(cos(h_.w), sin(h_.w)), w_ - 1)), e_.x); \\
    out += lerp(a_.x, a_.y, e_.y) * amp_; amp_ *= 0.5; q_ = mul(float2x2(1.6, 1.2, -1.2, 1.6), q_) + 7.3; } out = out * 1.25 + 0.5; }
"""


def make_portal():
    """The surface inside the ring. Charge goes from 0 at rest to 1 when the boss is about to do something nasty."""
    k = Paint('M_Portal')
    tune(k.m, shading_model=unreal.MaterialShadingModel.MSM_UNLIT, two_sided=True, blend_mode=unreal.BlendMode.BLEND_MASKED)
    uv = k.node(unreal.MaterialExpressionTextureCoordinate)
    T = k.node(unreal.MaterialExpressionTime)
    charge = k.node(unreal.MaterialExpressionScalarParameter, parameter_name='Charge', default_value=0.0)
    k.out(k.code(SMOOTH + """
float2 p = (UV - 0.5) * 2; float r = length(p);
float twist = 2.6 * (1 - r) + T * (0.07 + C * 0.10), s = sin(twist), c = cos(twist);
float2 q = mul(float2x2(c, -s, s, c), p) * 2.4;
CLOUD(w, q + T * 0.05, 3)
CLOUD(n, q * 1.3 + (w - 0.5) * 3.2 + float2(4.1, -T * 0.09), 5)
float veins = pow(saturate(1 - abs(n - 0.5) * 5.5), 4), fog = smoothstep(0.3, 0.75, n), rim = pow(saturate(r), 10);
float3 cold = float3(0.002, 0.018, 0.035) + float3(0.01, 0.16, 0.24) * fog + float3(0.12, 0.75, 1) * veins * 0.9;
float3 hot = float3(0.03, 0.003, 0.001) + float3(0.35, 0.03, 0.004) * fog + float3(1, 0.17, 0.02) * veins * 1.2;
return (cold * pow(1 - C, 2) + hot * C) * (0.45 + 0.75 * r) * (1 + C * 0.5) + (float3(0.05, 0.6, 0.85) * pow(1 - C, 2) + float3(1, 0.13, 0.015) * C) * rim * (1.6 + C * 1.4);""", 3, UV=uv, T=T, C=charge), unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    k.out(k.code('return length((UV - 0.5) * 2) < 0.99;', 1, UV=uv), unreal.MaterialProperty.MP_OPACITY_MASK)
    return k.done()


def make_sky():
    k = Paint('M_Storm')
    tune(k.m, shading_model=unreal.MaterialShadingModel.MSM_UNLIT, two_sided=True, is_sky=True)
    P = k.node(unreal.MaterialExpressionWorldPosition)
    T = k.node(unreal.MaterialExpressionTime)
    k.out(k.code(SMOOTH + """
float3 d = normalize(P); float up = saturate(d.z); float2 q = d.xy / (abs(d.z) + 0.28) * 2.1;
CLOUD(w, q * 0.6 + T * 0.006, 3)
CLOUD(n, q + (w - 0.5) * 1.1 + T * float2(0.012, 0.005), 6)
float3 c = lerp(float3(0.030, 0.062, 0.088), float3(0.007, 0.011, 0.023), sqrt(up));
c = lerp(c + float3(0.012, 0.020, 0.030), c * 0.35, smoothstep(0.25, 0.75, n));
float behind = pow(saturate(-d.y), 6) * exp(-up * 3.5);
return c + float3(0.02, 0.15, 0.20) * behind * (0.35 + n);""", 3, P=P, T=T), unreal.MaterialProperty.MP_EMISSIVE_COLOR)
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
    if name:
        a.set_actor_label(name)
        a.tags = [name]  # the fight finds the portal by its tag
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
         attenuation_radius=reach * 100, cast_shadows=False, source_radius=30, specular_scale=0.5, volumetric_scattering_intensity=0.6)

court, stream, portal, storm, flame = make_court(), make_stream(), make_portal(), make_sky(), make_flame()
CUBE, PLANE = '/Engine/BasicShapes/Cube', '/Engine/BasicShapes/Plane'

if assets.does_asset_exist('/Game/Raid/Arena'): levels.load_level('/Game/Raid/Arena')
else: levels.new_level('/Game/Raid/Arena')
for a in actors.get_all_level_actors():
    if not isinstance(a, (unreal.WorldSettings, unreal.Brush)): actors.destroy_actor(a)

sky = model('/Engine/BasicShapes/Sphere', (0, 0, 0), size=2400, name='Storm', paint=storm, middle=False, shadow=False)

# the floor, with a channel of light on either side
model(CUBE, (0, 14, -6), size=(COURT * 2, 100, 6), name='Court', paint=court)
for side in (-1, 1): model(PLANE, (side * (COURT + 8), 5, DEEP), size=(18, 130, 1), name='Stream', paint=stream, shadow=False)

# the ring and everything that was built around it
model(DUSK + 'DuskCore_Steps4', (0, HALO - 1.5, -2.6), 0, 1.15, 'Dais')
model(DAWN + 'Dawn_Inhibitor_Ring_B', (0, HALO, 14.5), 0, (1, 1, 3.5), 'Halo', tilt=(90, 0), middle=False)
model(PLANE, (0, HALO - 0.2, 14.5), 0, (30, 30, 1), 'Portal', portal, tilt=(90, 0), middle=False, shadow=False)
model(DUSK + 'Evil_Inhibitor_Gate_A', (0, HALO - 3, -1.5), 0, (1.55, 1.2, 1.15), 'Horns')
model(DUSK + 'Dusk_Spire_Gate', (0, HALO - 75, -12), 0, 1.0, 'Keep')
for side in (-1, 1):
    model(DUSK + 'Grim_Barbican_A', (side * 37, HALO - 4, DEEP), 0, 1.15)
    model(DAWN + 'DawnSide_Pillar', (side * 25, HALO + 2, DEEP), 0, 0.72, 'OldPillar')

# the hall: iron towers and walls on both sides, a gate behind the raid
for side in (-1, 1):
    for i in range(7):
        y = HALO + 14 + i * 16.5
        if i % 2 == 0: model(DUSK + 'Evil_Barbican_Full_A_Tall', (side * (WALLS + 3), y, DEEP - 0.5), 90, 1.0)
        else: model(DUSK + 'Dusk_WallA_Strait02', (side * (WALLS + 3), y, DEEP - 0.5), 90 * side, (2.0, 1.4, 1.25))
model(DUSK + 'Evil_Gate_A', (0, 68, -1), 180, 1.3, 'Entrance')
for side in (-1, 1): model(DUSK + 'Dusk_Spawner_Platform_Wall', (side * 53, 68, DEEP), 180, (1, 1, 0.8))

# fires along the floor: the warm light against the cold one
for side in (-1, 1):
    for i in range(5):
        x, y = side * (COURT - 1.6), HALO + 20 + i * 15
        model(DUSK + 'SM_Dusk_WallA_Endcap_Firepit', (x, y, 0), 90 + side * 90, 1.0, 'Firepit')
        for turn in (0, 60, 120): model(PLANE, (x, y, 3.75), turn, (1.5, 2.3, 1), 'Flame', flame, tilt=(90, 0), middle=False, shadow=False)
        lamp((x - side * 0.4, y, 3.7), (255, 138, 56), 210, 15, 'FireLight')
for side in (-1, 1):
    for i in range(6): lamp((side * (COURT + 7), HALO + 12 + i * 17, -1.5), (50, 200, 255), 150, 19, 'StreamLight')
lamp((0, HALO + 5, 12), (70, 205, 255), 1500, 45, 'PortalLight')

moon = put(unreal.DirectionalLight, (0, 0, 30), (0, -46, -130), 'Moon').get_component_by_class(unreal.DirectionalLightComponent)
tune(moon, mobility=unreal.ComponentMobility.MOVABLE, intensity=7.0, light_color=unreal.Color(r=222, g=226, b=255), light_source_angle=1.0, volumetric_scattering_intensity=0.4, dynamic_shadow_distance_movable_light=10000)
rim = put(unreal.DirectionalLight, (0, 0, 30), (0, -20, 90), 'PortalGlow').get_component_by_class(unreal.DirectionalLightComponent)
tune(rim, mobility=unreal.ComponentMobility.MOVABLE, intensity=2.0, light_color=unreal.Color(r=90, g=210, b=255), cast_shadows=False, specular_scale=0.12)
sky = put(unreal.SkyLight, (0, 0, 10), name='SkyLight').get_component_by_class(unreal.SkyLightComponent)
tune(sky, mobility=unreal.ComponentMobility.MOVABLE, source_type=unreal.SkyLightSourceType.SLS_SPECIFIED_CUBEMAP, cubemap=unreal.load_asset('/Engine/EngineResources/GrayLightTextureCube'),
     intensity=1.0, light_color=unreal.Color(r=140, g=165, b=205), lower_hemisphere_is_black=False)
fog = put(unreal.ExponentialHeightFog, (0, 0, DEEP), name='Fog').get_component_by_class(unreal.ExponentialHeightFogComponent)
tune(fog, fog_density=0.03, fog_height_falloff=0.10, start_distance=3500, fog_inscattering_luminance=unreal.LinearColor(0.018, 0.045, 0.062, 1), fog_cutoff_distance=100000)
look = put(unreal.PostProcessVolume, name='Look')
look.set_editor_property('unbound', True)
s = look.get_editor_property('settings')
for name, v in dict(auto_exposure_method=unreal.AutoExposureMethod.AEM_MANUAL, auto_exposure_apply_physical_camera_exposure=False, auto_exposure_bias=0.6, bloom_intensity=0.6, vignette_intensity=0.5,
                    film_slope=0.92, film_toe=0.6, ambient_occlusion_intensity=0.7, ambient_occlusion_radius=120.0, motion_blur_amount=0.0).items():
    s.set_editor_property('override_' + name, True)
    s.set_editor_property(name, v)
look.set_editor_property('settings', s)
put(unreal.PlayerStart, (0, 12, 2))
levels.save_current_level()
unreal.log('OUT made %d things' % len(actors.get_all_level_actors()))
