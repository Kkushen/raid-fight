# Brings the furniture from polyhaven.com (get_furniture.py) into the project and dresses it for this world:
# darker, cooler wood, iron and gold, all through one material so that nothing looks like it came from another game.
import glob, os, re, sys
import unreal

FROM = os.path.abspath(unreal.Paths.convert_relative_path_to_full(unreal.Paths.project_dir()) + '../fetch/polyhaven').replace('\\', '/') + '/'
TO = '/Game/PolyHaven/'
AGAIN = 'models' in sys.argv   # brings the models in again, for when thin_furniture.py has changed them
tools, assets, lib = unreal.AssetToolsHelpers.get_asset_tools(), unreal.EditorAssetLibrary, unreal.MaterialEditingLibrary

def bring(file, folder, name, options=None):
    path = f'{folder}/{name}'
    if not (AGAIN and options) and assets.does_asset_exist(path): return unreal.load_asset(path)
    t = unreal.AssetImportTask()
    for k, v in dict(filename=file, destination_path=folder, destination_name=name, automated=True, replace_existing=True, save=False).items(): t.set_editor_property(k, v)
    if options: t.set_editor_property('options', options)
    tools.import_asset_tasks([t])
    return unreal.load_asset(path)

def kind_of(file):
    base = os.path.basename(file).rsplit('.', 1)[0].lower()
    for kind, words in dict(Colour=('_diff_2k', '_diffuse'), Normal=('_nor_gl_2k', '_nor_dx'), Rough=('_rough_2k', '_roughness_2k'), Metal=('_metal_2k', '_metallic_2k'), Mixed=('_arm',), Alpha=('_alpha_2k',)).items():
        for w in words:
            if base.endswith(w): return kind, base[:-len(w)]
    return None, base

def picture(file, folder):
    kind, part = kind_of(file)
    if not kind: return None
    t = bring(file, folder, f'T_{part}_{kind}')
    if not t: unreal.log_warning('OUT no picture from ' + file); return None
    C = unreal.TextureCompressionSettings
    t.set_editor_property('compression_settings', dict(Colour=C.TC_DEFAULT, Normal=C.TC_NORMALMAP, Mixed=C.TC_MASKS).get(kind, C.TC_MASKS))
    t.set_editor_property('srgb', kind == 'Colour')
    if kind == 'Mixed' or file.endswith(('_diffuse.jpg', '_nor_dx.jpg')): t.set_editor_property('never_stream', True)   # the walls of the hub: how large they are laid on is only known to the material, and the game would load them too coarse
    if kind == 'Normal' and '_nor_gl' in file: t.set_editor_property('flip_green_channel', True)
    assets.save_loaded_asset(t)
    return part, kind, t

def parent(leaves=False):
    """Colour, normal, roughness and metal from pictures. Metal turns to gold, everything else goes a little darker and cooler. Leaves have holes and let light through."""
    name = 'M_Leaves' if leaves else 'M_Furniture'
    path = '/Game/Raid/' + name
    if assets.does_asset_exist(path):
        m = unreal.load_asset(path); lib.delete_all_material_expressions(m)
    else: m = tools.create_asset(name, '/Game/Raid', unreal.Material, unreal.MaterialFactoryNew())
    P = unreal.MaterialProperty
    if leaves:
        for k, v in dict(blend_mode=unreal.BlendMode.BLEND_MASKED, shading_model=unreal.MaterialShadingModel.MSM_TWO_SIDED_FOLIAGE, two_sided=True).items(): m.set_editor_property(k, v)
    def tex(name, y, default, kind):
        e = lib.create_material_expression(m, unreal.MaterialExpressionTextureSampleParameter2D, -900, y)
        e.set_editor_property('parameter_name', name); e.set_editor_property('texture', unreal.load_asset(default)); e.set_editor_property('sampler_type', kind)
        return e
    def scalar(name, y, v):
        e = lib.create_material_expression(m, unreal.MaterialExpressionScalarParameter, -900, y)
        e.set_editor_property('parameter_name', name); e.set_editor_property('default_value', v); return e
    def vector(name, y, v):
        e = lib.create_material_expression(m, unreal.MaterialExpressionVectorParameter, -900, y)
        e.set_editor_property('parameter_name', name); e.set_editor_property('default_value', unreal.LinearColor(*v)); return e
    S = unreal.MaterialSamplerType
    c, n = tex('Colour', 0, DEFAULT['Colour'], S.SAMPLERTYPE_COLOR), tex('Normal', 250, DEFAULT['Normal'], S.SAMPLERTYPE_NORMAL)
    r, k = tex('Rough', 500, DEFAULT['Rough'], S.SAMPLERTYPE_MASKS), tex('Metal', 750, DEFAULT['Metal'], S.SAMPLERTYPE_MASKS)
    metal = scalar('Metallic', 1000, 1)
    inputs = dict(C=(c, 'RGB'), K=(k, 'R'), Has=(metal, ''), Grey=(scalar('Grey', 1080, 0.35), ''), Light=(scalar('Light', 1160, 0.8), ''), Tint=(vector('Tint', 1240, (0.85, 0.95, 1.1, 1)), ''), Gold=(vector('MetalTint', 1400, (1.0, 0.72, 0.36, 1)), ''), Gilt=(scalar('Gilt', 1500, 0.6), ''))
    def code(text, size, inputs, y):
        e = lib.create_material_expression(m, unreal.MaterialExpressionCustom, -350, y)
        e.set_editor_property('code', text)
        e.set_editor_property('output_type', unreal.CustomMaterialOutputType.CMOT_FLOAT3 if size == 3 else unreal.CustomMaterialOutputType.CMOT_FLOAT1)
        slots = []
        for name in inputs:
            i = unreal.CustomInput(); i.set_editor_property('input_name', name); slots.append(i)
        e.set_editor_property('inputs', slots)
        for name, (s, pin) in inputs.items(): lib.connect_material_expressions(s, pin, e, name)
        return e
    base = code("""float metal = K * Has, l = dot(C, float3(0.3, 0.59, 0.11));
float3 plain = lerp(C, l.xxx, Grey) * Tint.rgb * Light, gilt = lerp(C, (0.25 + l * 1.6) * Gold.rgb, Gilt);
return saturate(lerp(plain, gilt, metal));""", 3, inputs, 0)
    lib.connect_material_property(base, '', P.MP_BASE_COLOR)
    lib.connect_material_property(n, 'RGB', P.MP_NORMAL)
    lib.connect_material_property(code('return lerp(R, R * 0.8, K * Has);', 1, dict(R=(r, 'R'), K=(k, 'R'), Has=(metal, '')), 500), '', P.MP_ROUGHNESS)
    lib.connect_material_property(code('return K * Has;', 1, dict(K=(k, 'R'), Has=(metal, '')), 750), '', P.MP_METALLIC)
    glow = code('return C * Glow.rgb;', 3, dict(C=(c, 'RGB'), Glow=(vector('Glow', 1650, (0, 0, 0, 1)), '')), 900)
    lib.connect_material_property(glow, '', P.MP_EMISSIVE_COLOR)
    if leaves:
        lib.connect_material_property(tex('Alpha', 1800, DEFAULT['Alpha'], S.SAMPLERTYPE_MASKS), 'R', P.MP_OPACITY_MASK)
        lib.connect_material_property(code('return C * float3(0.5, 0.7, 0.25);', 3, dict(C=(c, 'RGB')), 1900), '', P.MP_SUBSURFACE_COLOR)
    lib.recompile_material(m); assets.save_loaded_asset(m)
    return m

# what would clash as it is: how much of its own colour it loses, how bright it stays, what it is tinted with, how golden its metal gets
SPECIAL = {'mid_century_lounge_chair': (0.5, 0.75, (0.95, 0.95, 1.0), 1), 'modern_wooden_cabinet': (0.35, 0.8, (1.0, 0.9, 0.8), 1), 'bronze_whale_statue': (0.2, 1.3, (1, 1, 1), 1), 'vintage_wooden_drawer_01': (0.45, 0.42, (1.0, 0.88, 0.78), 1), 'lion_head': (0.3, 1.5, (1, 1, 1), 1), 'wine_bottles_01': (0.7, 0.07, (0.7, 1.0, 0.7), 1), 'brass_vase_03': (0.2, 1.1, (1, 1, 1), 1),
           'steel_frame_shelves_03': (0.4, 0.42, (0.95, 0.85, 0.75), 0.3),
           'book_encyclopedia_set_01_cover': (0.8, 0.7, (0.9, 0.75, 0.55), 1), 'potted_plant_01_pot': (1, 0.22, (0.9, 0.95, 1.0), 1), 'potted_plant_02_pot': (1, 0.22, (0.9, 0.95, 1.0), 1),
           'potted_plant_01_leaves': (0.15, 1.0, (0.9, 1.0, 0.85), 1), 'potted_plant_02_leaves': (0.15, 1.0, (0.9, 1.0, 0.85), 1)}
have = {}
WANTED = ' '.join(re.findall(r"^(?:MODELS|SURFACES) = '(.*?)'", open(os.path.dirname(os.path.abspath(__file__)) + '/get_furniture.py').read(), re.M)).split()
for d in sorted(FROM + n for n in WANTED):
    name = os.path.basename(d)
    parts = {}
    for f in sorted(glob.glob(d + '/*')):
        if f.endswith('.fbx'): continue
        got = picture(f.replace('\\', '/'), TO + name)
        if got: parts.setdefault(got[0], {})[got[1]] = got[2]
    have[name] = parts
DEFAULT = {k: v.get_path_name() for k, v in have['bronze_whale_statue']['bronze_whale_statue'].items()}
DEFAULT['Alpha'] = have['potted_plant_01']['potted_plant_01_leaves']['Alpha'].get_path_name()
M, LEAVES = parent(), parent(True)

for name, parts in have.items():
    fbx = f'{FROM}{name}/{name}.fbx'
    if os.path.exists(f'{FROM}{name}/thin.fbx'): fbx = f'{FROM}{name}/thin.fbx'   # thin_furniture.py
    looks = {}
    for part, pictures in parts.items():
        if 'Mixed' in pictures: continue
        path = f'{TO}{name}/MI_{part}'
        i = unreal.load_asset(path) if assets.does_asset_exist(path) else tools.create_asset('MI_' + part, TO + name, unreal.MaterialInstanceConstant, unreal.MaterialInstanceConstantFactoryNew())
        i.set_editor_property('parent', LEAVES if 'Alpha' in pictures and part != 'wine_bottles_01' else M)
        for kind, t in pictures.items(): lib.set_material_instance_texture_parameter_value(i, kind, t)
        lib.set_material_instance_scalar_parameter_value(i, 'Metallic', 1.0 if 'Metal' in pictures else 0.0)
        if part in SPECIAL:
            grey, light, tint, gilt = SPECIAL[part]
            for n, v in dict(Grey=grey, Light=light, Gilt=gilt).items(): lib.set_material_instance_scalar_parameter_value(i, n, v)
            lib.set_material_instance_vector_parameter_value(i, 'Tint', unreal.LinearColor(*tint, 1))
        lib.update_material_instance(i); assets.save_loaded_asset(i)
        looks[part] = i
    if not os.path.exists(fbx): continue
    o = unreal.FbxImportUI()
    for k, v in dict(import_mesh=True, import_as_skeletal=False, import_materials=False, import_textures=False, import_animations=False, automated_import_should_detect_type=False, mesh_type_to_import=unreal.FBXImportType.FBXIT_STATIC_MESH).items(): o.set_editor_property(k, v)
    d = o.get_editor_property('static_mesh_import_data')
    d.set_editor_property('combine_meshes', True); d.set_editor_property('auto_generate_collision', False); d.set_editor_property('generate_lightmap_u_vs', False)
    mesh = bring(fbx, TO + name, 'SM_' + name, o)
    if not mesh: unreal.log_warning('OUT no mesh ' + name); continue
    b = mesh.get_bounding_box()
    slots = [str(s.get_editor_property('material_slot_name')) for s in mesh.get_editor_property('static_materials')]
    for i, slot in enumerate(slots):
        key = max(looks, key=lambda p: (slot.lower().startswith(p) or p.startswith(slot.lower())) * 100 + len(os.path.commonprefix([p, slot.lower()])))
        mesh.set_material(i, looks[key])
        slots[i] = f'{slot}>{key}'
    assets.save_loaded_asset(mesh)
    unreal.log('OUT %s %.0fx%.0fx%.0f tris %d | %s' % (name, b.max.x - b.min.x, b.max.y - b.min.y, b.max.z - b.min.z, mesh.get_num_triangles(0), ' '.join(slots)))
