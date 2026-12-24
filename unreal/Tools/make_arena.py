# Builds /Game/Raid/Arena from the level that comes with Epic's Paragon packs: overgrown ruins in a shallow lake.
# The level stays as it is, moved so that the open part of the lake is in the middle, where a round platform now rises out of the water.
# Run it in the Unreal editor, or without one:  UnrealEditor-Cmd RaidFight.uproject -run=pythonscript -script=<full path> -AllowCommandletRendering
# Needs Epic's free packs "Paragon: Agora and Monolith Environment" and "Paragon: Gideon" in Content, with the sample map that comes with the first.
# The result holds Epic's level, so it is not part of the repository. Everybody builds their own.
import sys
import unreal
sys.path.insert(0, unreal.Paths.convert_relative_path_to_full(unreal.Paths.project_dir()) + 'Tools')
from kit import *

SAMPLE, ARENA = '/Game/SampleMap/ParagonSample', '/Game/Raid/Arena'
RUINS = '/Game/ParagonProps/Monolith/Ruins/'
DAWN = '/Game/ParagonProps/Monolith/Dawn/Meshes/'
MIDDLE = (33.2, -17.0)   # what becomes 0, 0: open water north of the golden tower
WATER = -0.55            # the platform is this far above the lake
PORTAL = -41.0          # how far behind the middle the portal stands
EDGE = 28.0              # radius of the platform. The fight uses up to 25


FLOOR = """
float2 p = P.xy / 100; float r = length(p), a = atan2(p.y, p.x) / 6.2831853 + 0.5;
#define PI2 6.2831853
float ring = r < 3.2 ? 0 : r < 7.0 ? 1 : r < 11.2 ? 2 : r < 15.8 ? 3 : r < 20.6 ? 4 : 5;
float from = ring == 0 ? 0 : ring == 1 ? 3.2 : ring == 2 ? 7.0 : ring == 3 ? 11.2 : ring == 4 ? 15.8 : 20.6;
float to = ring == 0 ? 3.2 : ring == 1 ? 7.0 : ring == 2 ? 11.2 : ring == 3 ? 15.8 : ring == 4 ? 20.6 : 28.2;
float many = ring == 0 ? 1 : ring == 1 ? 8 : ring == 2 ? 12 : ring == 3 ? 18 : ring == 4 ? 24 : 30;
float turn = a * many + frac(ring * 0.37), slab = fmod(floor(turn), many), along = frac(turn) * PI2 * r / many, whole = PI2 * r / many;
float id = frac(sin(ring * 41.7 + slab * 17.3 + 3.1) * 9135.7), id2 = frac(id * 57.31);
float edge = min(min(r - from, to - r), ring == 0 ? 9 : min(along, whole - along));
"""


def make_floor():
    """Old limestone in rings of slabs, worn, with moss in the joints and puddles where it has sunk."""
    k = Paint('M_Platform')
    P = k.node(unreal.MaterialExpressionWorldPosition)
    uv = k.code(FLOOR + 'float s = sin(id * 6.28), c = cos(id * 6.28); return mul(float2x2(c, -s, s, c), p) / 5 + float2(id, id2);', 2, P=P)
    stone, bumps = k.picture(STONE, uv), k.picture(RUINS + 'Textures/T_ConcreteTile_N', uv, True)
    close = k.picture(STONE, k.code('return P.xy / 170;', 2, P=P))
    grime = k.picture(NOISE, k.code('return P.xy / 1900 + 0.13;', 2, P=P))
    fine = k.picture(NOISE, k.code('return P.xy / 310 + 0.6;', 2, P=P))
    MOSS = FLOOR + 'float grow = smoothstep(0.50, 0.66, Grime.r) * smoothstep(6, 18, r); float moss = saturate(smoothstep(0.30 + grow * 1.1, 0.02, edge + (Fine.r - 0.5) * 0.7) * (0.12 + grow) + grow * smoothstep(0.62, 0.8, Fine.r)); float wet = smoothstep(0.50, 0.40, Grime.r) * smoothstep(0.62, 0.42, Fine.r);'
    k.out(k.code(MOSS + """
float grey = dot(Stone, float3(0.3, 0.6, 0.1));
float3 c = lerp(float3(0.52, 0.46, 0.38), float3(0.40, 0.375, 0.335), id) * (0.30 + grey * 1.55) * (0.62 + dot(Close, float3(0.3, 0.6, 0.1)) * 1.0) * lerp(0.72, 1.12, id2) * lerp(0.62, 1.1, Grime.r);
c *= lerp(0.35, 1, smoothstep(0.02, 0.10, edge)) * lerp(0.8, 1, smoothstep(0.05, 0.5, edge));
c = lerp(c, float3(0.075, 0.095, 0.028) * (0.5 + Fine.r), moss);
return c * lerp(1, 0.5, wet);""", 3, P=P, Stone=stone, Close=close, Grime=grime, Fine=fine), unreal.MaterialProperty.MP_BASE_COLOR)
    k.out(k.code(MOSS + 'return lerp(lerp(0.82, 0.95, moss), 0.12, wet * (1 - moss));', 1, P=P, Grime=grime, Fine=fine), unreal.MaterialProperty.MP_ROUGHNESS)
    k.out(k.code('float wet = smoothstep(0.50, 0.40, Grime.r) * smoothstep(0.62, 0.42, Fine.r); return normalize(float3(N.xy * lerp(1.3, 0.15, wet), N.z));', 3, N=bumps, Grime=grime, Fine=fine), unreal.MaterialProperty.MP_NORMAL)
    k.out(k.code('return 0.3;', 1), unreal.MaterialProperty.MP_SPECULAR)
    return k.done()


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


def make_lake():
    """Calm water out to the horizon. The level's own water paints a stony shore, which turns into dark patches when it is made this big."""
    k = Paint('M_Lake')
    P, T = k.node(unreal.MaterialExpressionWorldPosition), k.node(unreal.MaterialExpressionTime)
    eye = k.node(unreal.MaterialExpressionCameraPositionWS)
    WAVES = '/Game/KiteDemo/Environments/Textures/T_Water_N'
    small = k.picture(WAVES, k.code('return P.xy / 420 + float2(0.018, 0.011) * T;', 2, P=P, T=T), True)
    large = k.picture(WAVES, k.code('return P.yx / 1730 - float2(0.007, 0.010) * T;', 2, P=P, T=T), True)
    wind = k.picture(NOISE, k.code('return P.xy / 21000 + 0.0012 * T;', 2, P=P, T=T))
    k.out(k.code('return lerp(float3(0.012, 0.022, 0.026), float3(0.020, 0.034, 0.036), W.r);', 3, W=wind), unreal.MaterialProperty.MP_BASE_COLOR)
    k.out(k.code('float d = length(P - Eye) / 100; return lerp(0.10, 0.26, smoothstep(30, 260, d)) + (W.r - 0.5) * 0.10;', 1, P=P, Eye=eye, W=wind), unreal.MaterialProperty.MP_ROUGHNESS)
    k.out(k.code('float d = length(P - Eye) / 100; return normalize(float3((A.xy * 0.45 + B.xy * 0.55) * lerp(0.42, 0.05, smoothstep(15, 220, d)), 1));', 3, P=P, Eye=eye, A=small, B=large), unreal.MaterialProperty.MP_NORMAL)
    k.out(k.code('return 0.5;', 1), unreal.MaterialProperty.MP_SPECULAR)
    return k.done()


# ---- the level ----

floor, portal, lake = make_floor(), make_portal(), make_lake()
# an old arena cannot be deleted from inside, so its file goes first
import os
old = unreal.Paths.convert_relative_path_to_full(unreal.Paths.project_content_dir()) + 'Raid/Arena.umap'
if os.path.exists(old): raise SystemExit('Delete ' + old + ' first.')
if not assets.duplicate_asset(SAMPLE, ARENA): raise SystemExit('No ' + SAMPLE)
levels.load_level(ARENA)
world = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_editor_world()
for level in unreal.EditorLevelUtils.get_levels(world):
    if 'Daylight' in level.get_path_name(): unreal.EditorLevelUtils.remove_level_from_world(level)

TREES = ('ScotsPine', 'HillTree')
gone = 0
for a in actors.get_all_level_actors():
    if isinstance(a, (unreal.PlayerStart, unreal.PlanarReflection, unreal.SphereReflectionCapture, unreal.LightmassImportanceVolume)) or 'Pedestal' in a.get_actor_label():
        actors.destroy_actor(a)
        continue
    a.set_actor_location(a.get_actor_location() + unreal.Vector(-MIDDLE[0] * 100, -MIDDLE[1] * 100, (WATER + 0.71) * 100), False, False)
    if not isinstance(a, unreal.StaticMeshActor): continue
    c = a.static_mesh_component
    c.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
    name = c.static_mesh.get_name() if c.static_mesh else ''
    if name == 'SM_Plane_5x5m':
        a.set_actor_scale3d(unreal.Vector(90, 90, 1))
        c.set_editor_property('cast_shadow', False)
        c.set_material(0, lake)
        continue
    o, e = a.get_actor_bounds(False)
    where = a.get_actor_location() if name.startswith(TREES) else o
    size = (0, 0) if name.startswith(TREES) else (e.x, e.y)
    x, y = where.x / 100, where.y / 100
    gap = math.hypot(max(0, abs(x) - size[0] / 100), max(0, abs(y) - size[1] / 100))
    door = abs(x) < 11 and PORTAL - 2 < y < 0 and (o.z + e.z) / 100 > 0.6   # stands in or before the portal
    blocks = name.startswith(TREES) and y > 8 and abs(x) < 34   # stands between the camera and the fight
    if gap < EDGE + 0.5 and (o.z + e.z) / 100 > WATER - 0.6 or blocks or door or a.get_actor_label() in ('ScotsPineTall_3', 'ScotsPineTall_7'):   # those two hang in the air
        actors.destroy_actor(a)
        gone += 1

# grass and flowers are kept by the thousand in one thing
swept = 0
for a in actors.get_all_level_actors():
    for c in a.get_components_by_class(unreal.InstancedStaticMeshComponent):
        out = []
        for i in range(c.get_instance_count()):
            t = c.get_instance_transform(i, True).translation
            if math.hypot(t.x, t.y) < (EDGE + 1) * 100: out.append(i)
        for i in reversed(out): c.remove_instance(i)
        swept += len(out)

# the platform
model('/Engine/BasicShapes/Cylinder', (0, 0, -3), size=(EDGE * 2, EDGE * 2, 3), name='Platform', paint=floor)
model(DAWN + 'Dawn_Inhibitor_Ring_B', (0, 0, -0.30), size=(EDGE / 16 * 1.02, EDGE / 16 * 1.02, 1.5), name='Rim')

# the portal: a golden ring that sank into the lake with everything else, and still works
model(DAWN + 'Dawn_Inhibitor_Ring_B', (0, PORTAL, 5.5), 0, (0.62, 0.62, 4.5), 'Halo', tilt=(90, 0), middle=False)
model(PLANE, (0, PORTAL - 0.1, 5.5), 0, (18.4, 18.4, 1), 'Portal', portal, tilt=(90, 0), middle=False, shadow=False)
lamp((0, PORTAL + 5, 5), (90, 220, 255), 900, 32, 'PortalLight')

# morning light, as in Epic's version of it
model('/Engine/EngineSky/SM_SkySphere', (0, 0, 0), 139, 50, 'Sky', unreal.load_asset('/Game/Lighting/M_Sky_Inst'), middle=False, shadow=False)
sun = put(unreal.DirectionalLight, (0, 0, 30), (0, -40, -38), 'Sun').get_component_by_class(unreal.DirectionalLightComponent)
tune(sun, mobility=unreal.ComponentMobility.MOVABLE, intensity=7.5, light_color=unreal.Color(r=255, g=222, b=178), light_source_angle=0.8, dynamic_shadow_distance_movable_light=14000, enable_light_shaft_bloom=True)
sky = put(unreal.SkyLight, (0, 0, 10), name='SkyLight').get_component_by_class(unreal.SkyLightComponent)
tune(sky, mobility=unreal.ComponentMobility.MOVABLE, source_type=unreal.SkyLightSourceType.SLS_SPECIFIED_CUBEMAP, cubemap=unreal.load_asset('/Game/Lighting/HDR_ParagonSample'), intensity=3.2, lower_hemisphere_is_black=False, lower_hemisphere_color=unreal.LinearColor(0.10, 0.10, 0.08, 1))
fog = put(unreal.ExponentialHeightFog, (0, 0, WATER), name='Fog').get_component_by_class(unreal.ExponentialHeightFogComponent)
tune(fog, fog_density=0.02, fog_height_falloff=0.12, start_distance=3500, fog_inscattering_luminance=unreal.LinearColor(0.30, 0.42, 0.55, 1), directional_inscattering_luminance=unreal.LinearColor(0.55, 0.45, 0.28, 1), directional_inscattering_exponent=6, fog_max_opacity=0.85, fog_cutoff_distance=90000)
look_through(auto_exposure_method=unreal.AutoExposureMethod.AEM_MANUAL, auto_exposure_apply_physical_camera_exposure=False, auto_exposure_bias=0.55, bloom_intensity=0.5, vignette_intensity=0.4,
             color_contrast=unreal.Vector4(1.08, 1.08, 1.08, 1), ambient_occlusion_intensity=0.6, ambient_occlusion_radius=200.0, motion_blur_amount=0.0)
put(unreal.PlayerStart, (0, 12, 2))
levels.save_current_level()
unreal.log('OUT took %d away and %d plants, %d things are left' % (gone, swept, len(actors.get_all_level_actors())))
