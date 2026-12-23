# What the scripts that build levels share: materials written as shader code, and placing things in metres.
import math
import unreal

levels = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
actors = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
assets = unreal.EditorAssetLibrary
lib = unreal.MaterialEditingLibrary
NOISE = '/Game/ParagonGideon/FX/Materials/MaterialFunctions/Textures/Noise/T_Perlin_Noise_M'
STONE = '/Game/KiteDemo/Textures/T_CliffRockTile_03_D'
STONE_N = '/Game/ParagonProps/Monolith/Dusk/Textures/T_RockTile_N'
CUBE, PLANE = '/Engine/BasicShapes/Cube', '/Engine/BasicShapes/Plane'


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


# soft clouds without a texture: CLOUD(result, where, layers)
SMOOTH = """
#define CLOUD(out, at, layers) float out = 0; { float2 q_ = at; float amp_ = 0.5; for (int i_ = 0; i_ < layers; i_++) { \\
    float2 c_ = floor(q_), w_ = frac(q_), e_ = w_ * w_ * w_ * (w_ * (w_ * 6 - 15) + 10); \\
    float4 h_ = frac(sin(float4(dot(c_, float2(127.1, 311.7)), dot(c_ + float2(1, 0), float2(127.1, 311.7)), dot(c_ + float2(0, 1), float2(127.1, 311.7)), dot(c_ + 1, float2(127.1, 311.7)))) * 43758.5453) * 6.2831853; \\
    float2 a_ = lerp(float2(dot(float2(cos(h_.x), sin(h_.x)), w_), dot(float2(cos(h_.z), sin(h_.z)), w_ - float2(0, 1))), float2(dot(float2(cos(h_.y), sin(h_.y)), w_ - float2(1, 0)), dot(float2(cos(h_.w), sin(h_.w)), w_ - 1)), e_.x); \\
    out += lerp(a_.x, a_.y, e_.y) * amp_; amp_ *= 0.5; q_ = mul(float2x2(1.6, 1.2, -1.2, 1.6), q_) + 7.3; } out = out * 1.25 + 0.5; }
"""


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

def fresh(level):
    """Opens a level and empties it, or makes it."""
    if assets.does_asset_exist(level): levels.load_level(level)
    else: levels.new_level(level)
    for a in actors.get_all_level_actors():
        if not isinstance(a, (unreal.WorldSettings, unreal.Brush)): actors.destroy_actor(a)

def look_through(**values):
    """The picture as a whole: brightness, bloom and so on."""
    look = put(unreal.PostProcessVolume, name='Look')
    look.set_editor_property('unbound', True)
    s = look.get_editor_property('settings')
    for name, v in values.items():
        s.set_editor_property('override_' + name, True)
        s.set_editor_property(name, v)
    look.set_editor_property('settings', s)
    return look
