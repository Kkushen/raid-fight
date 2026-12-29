# Builds /Game/Raid/Lounge: the guild's headquarters, seen from above, where the raid gets ready.
# Run it like make_arena.py, after hub/import_hub.py. The room is modelled in Blender by hub/hub.py, which also says where the furniture
# from polyhaven.com and the lamps stand (fetch/hub/places.json). The game finds Chest, Book, Stall, Board, Table and Banner by those tags.
import json, os, sys
import unreal
ROOT = unreal.Paths.convert_relative_path_to_full(unreal.Paths.project_dir())
sys.path.insert(0, ROOT + 'Tools')
from kit import *

HUB = '/Game/Raid/Hub/SM_Hub_'
SKY = 1.7
SAYS = json.load(open(os.path.abspath(ROOT + '../fetch/hub/places.json')))

def make_outline():
    """Draws a line around whatever is in the stencil, and a breath of light on it."""
    k = Paint('M_Outline')
    tune(k.m, material_domain=unreal.MaterialDomain.MD_POST_PROCESS)
    picture = k.node(unreal.MaterialExpressionSceneTexture, scene_texture_id=unreal.SceneTextureId.PPI_POST_PROCESS_INPUT0)
    marks = k.node(unreal.MaterialExpressionSceneTexture, scene_texture_id=unreal.SceneTextureId.PPI_CUSTOM_STENCIL)
    T = k.node(unreal.MaterialExpressionTime)
    k.out(k.code("""
float2 uv = GetDefaultSceneTextureUV(Parameters, 25), px = View.ViewSizeAndInvSize.zw * View.ViewSizeAndInvSize.y / 1080;
float in_ = step(0.5, SceneTextureLookup(uv, 25, false).r);
float2 x = float2(px.x, 0), y = float2(0, px.y), d = px * 4.24264;
float near_ = max(max(step(0.5, SceneTextureLookup(uv + x * 2.2, 25, false).r), step(0.5, SceneTextureLookup(uv - x * 2.2, 25, false).r)), max(step(0.5, SceneTextureLookup(uv + y * 2.2, 25, false).r), step(0.5, SceneTextureLookup(uv - y * 2.2, 25, false).r)));
float far_ = (step(0.5, SceneTextureLookup(uv + float2(d.x, d.y), 25, false).r) + step(0.5, SceneTextureLookup(uv + float2(-d.x, d.y), 25, false).r) + step(0.5, SceneTextureLookup(uv + float2(d.x, -d.y), 25, false).r) + step(0.5, SceneTextureLookup(uv - d, 25, false).r)) * 0.25;
float beat = 0.85 + 0.15 * sin(T * 4); float3 gold = float3(1, 0.62, 0.18);
return Picture.rgb + gold * ((1 - in_) * (near_ * 1.1 + far_ * 0.45) + in_ * 0.05) * beat;""", 3, Picture=(picture, 'Color'), Marks=(marks, 'Color'), T=T), unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    return k.done()

flame, outline = make_flame(), make_outline()

# ---- the room ----
fresh('/Game/Raid/Lounge')
# a part of the room and the tag it has. What has no tag of its own is only there to be seen
for part, tag in dict(Floor=0, Rug=0, Walls=0, Windows=0, Hearth=0, Rack=0, Sofas=0, Lounge=0, Lamps=0, Far=0, Map='Table', Table='Table', Book='Book', Board='Board', Chest='Chest', Stall='Stall', Banner='Banner').items():
    a = model(HUB + part, (0, 0, 0), name=tag or 'Hub', middle=False, shadow=part not in ('Floor', 'Rug', 'Map', 'Far', 'Windows'))
for p in SAYS['places']: model('/Game/PolyHaven/%s/SM_%s' % (p['name'], p['name']), (p['x'], p['y'], p['z']), p['yaw'], p['size'], p['tag'])
x0, y0, z0 = SAYS['fire']
put(unreal.TargetPoint, (x0, y0, z0), name='Grate')   # the game lights Epic's fire here, which may not be in this level's file. The flames below are for whoever does not have it
for i, (x, s) in enumerate(((-.72, .80), (.04, 1.05), (.76, .74))): model(PLANE, (x0 + x, y0 + (.08 if i % 2 else -.06), z0 - .06 + s * .52), 0, (.80 * s, 1.04 * s, 1), 'Flame', flame, (90, 0), False, False)

# ---- light ----
for l in SAYS['lamps']:
    c = tuple(int(l['colour'][i:i + 2], 16) for i in (0, 2, 4)); where = (l['x'], l['y'], l['z'])
    if l['spot']:
        a = put(unreal.SpotLight, where, name=l['name']); part = a.get_component_by_class(unreal.SpotLightComponent)
        to = l['spot']['to']; a.set_actor_rotation(unreal.MathLibrary.find_look_at_rotation(unreal.Vector(*where), unreal.Vector(*to)), False)
        tune(part, inner_cone_angle=l['spot']['angle'] * .35, outer_cone_angle=l['spot']['angle'])
        tune(part, mobility=unreal.ComponentMobility.MOVABLE, intensity_units=unreal.LightUnits.CANDELAS, intensity=l['power'], light_color=unreal.Color(r=c[0], g=c[1], b=c[2]), attenuation_radius=l['reach'] * 100)
    else:
        lamp(where, c, l['power'], l['reach'], l['name']); part = [x for x in actors.get_all_level_actors() if x.get_actor_label().startswith(l['name'])][-1].get_component_by_class(unreal.PointLightComponent)
    tune(part, cast_shadows=l['shadow'], source_radius=l['size'] * 100, specular_scale=0.1 if l['name'] == 'StandLight' else 0.6)
# what steel and gold mirror, and the light between the lamps: the room itself, as Blender sees it from its middle
sky = put(unreal.SkyLight, (0, 0, 10), name='SkyLight').get_component_by_class(unreal.SkyLightComponent)
tune(sky, mobility=unreal.ComponentMobility.MOVABLE, source_type=unreal.SkyLightSourceType.SLS_SPECIFIED_CUBEMAP, cubemap=unreal.load_asset('/Game/Raid/Hub/T_Hub_Mirror'), cubemap_resolution=256, intensity=SKY, light_color=unreal.Color(r=158, g=200, b=255), lower_hemisphere_is_black=False)
fill = put(unreal.DirectionalLight, (0, 0, 13), (0, -52, -78), 'Fill').get_component_by_class(unreal.DirectionalLightComponent)
tune(fill, mobility=unreal.ComponentMobility.MOVABLE, intensity=0.6, light_color=unreal.Color(r=205, g=215, b=255), cast_shadows=False, specular_scale=0.2)

look_through(auto_exposure_method=unreal.AutoExposureMethod.AEM_MANUAL, auto_exposure_apply_physical_camera_exposure=False, auto_exposure_bias=0.9, bloom_intensity=0.5, vignette_intensity=0.45,
             film_slope=0.92, film_toe=0.58, ambient_occlusion_intensity=0.8, ambient_occlusion_radius=80.0, motion_blur_amount=0.0)
see = [a for a in actors.get_all_level_actors() if isinstance(a, unreal.PostProcessVolume)][0]
s = see.get_editor_property('settings'); s.set_editor_property('weighted_blendables', unreal.WeightedBlendables(array=[unreal.WeightedBlendable(weight=0.0, object=outline)])); see.set_editor_property('settings', s)
put(unreal.PlayerStart, (0, 9, 2))
kind = unreal.load_class(None, '/Script/Raid.LoungeGame')
world = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_editor_world().get_world_settings()
if kind: world.set_editor_property('default_game_mode', kind)
else: unreal.log_warning('OUT build the C++ first, the lounge has no game')
levels.save_current_level()
unreal.log('OUT made %d things' % len(actors.get_all_level_actors()))
