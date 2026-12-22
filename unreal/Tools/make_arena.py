# Builds the level /Game/Raid/Arena: light, air and ground. Run it inside the Unreal editor.
import unreal

levels = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
actors = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
if unreal.EditorAssetLibrary.does_asset_exist('/Game/Raid/Arena'): levels.load_level('/Game/Raid/Arena')
else: levels.new_level('/Game/Raid/Arena')
for a in actors.get_all_level_actors():
    if not isinstance(a, (unreal.WorldSettings, unreal.Brush)): actors.destroy_actor(a)

def put(kind, where=(0, 0, 0), turn=(0, 0, 0), name=None):
    a = actors.spawn_actor_from_class(kind, unreal.Vector(*where), unreal.Rotator(roll=turn[0], pitch=turn[1], yaw=turn[2]))
    if name: a.set_actor_label(name)
    return a

def tune(thing, **values):
    for k, v in values.items(): thing.set_editor_property(k, v)

# a low, warm evening sun against a cold sky
sun = put(unreal.DirectionalLight, (0, 0, 2000), (0, -38, 48), 'Sun').get_component_by_class(unreal.DirectionalLightComponent)
tune(sun, mobility=unreal.ComponentMobility.MOVABLE, intensity=8.0, light_color=unreal.Color(r=255, g=196, b=140),
     atmosphere_sun_light=True, light_source_angle=1.2, volumetric_scattering_intensity=2.0)
put(unreal.SkyAtmosphere, name='Sky')
sky = put(unreal.SkyLight, (0, 0, 1000), name='SkyLight').get_component_by_class(unreal.SkyLightComponent)
tune(sky, mobility=unreal.ComponentMobility.MOVABLE, real_time_capture=True, intensity=1.1)
fog = put(unreal.ExponentialHeightFog, (0, 0, -100), name='Fog').get_component_by_class(unreal.ExponentialHeightFogComponent)
tune(fog, fog_density=0.02, fog_height_falloff=0.25)
fog.set_volumetric_fog(True)
fog.set_volumetric_fog_distance(9000)

post = put(unreal.PostProcessVolume, name='Look')
post.set_editor_property('unbound', True)
s = post.get_editor_property('settings')
for k, v in dict(auto_exposure_min_brightness=0.6, auto_exposure_max_brightness=1.6, auto_exposure_bias=0.9, bloom_intensity=0.5,
                 vignette_intensity=0.45, film_slope=0.92, film_toe=0.6, ambient_occlusion_intensity=0.6, motion_blur_amount=0.0).items():
    s.set_editor_property('override_' + k, True)
    s.set_editor_property(k, v)
post.set_editor_property('settings', s)

ground = put(unreal.StaticMeshActor, (0, 0, -50), name='Ground')
mesh = ground.static_mesh_component
mesh.set_static_mesh(unreal.load_asset('/Engine/BasicShapes/Cube'))
ground.set_actor_scale3d(unreal.Vector(80, 80, 1))
put(unreal.PlayerStart, (0, -1200, 200))
levels.save_current_level()
'made ' + str(len(actors.get_all_level_actors()))
