# Builds /Game/Raid/M_Mark, the ring under selected raiders.
# Run it in the Unreal editor or as a commandlet, like make_arena.py.
import unreal

lib = unreal.MaterialEditingLibrary
assets = unreal.EditorAssetLibrary

RING = """
float2 p = (UV - 0.5) * 2; float r = length(p), a = atan2(p.y, p.x) + T * 0.6;
float ring = smoothstep(0.07, 0.03, abs(r - 0.80)), soft = exp(-abs(r - 0.80) * 14) * 0.35 * step(r, 1);
float ticks = smoothstep(0.05, 0.03, abs(r - 0.92)) * step(0.72, abs(cos(a * 2)));
return saturate((ring + soft + ticks) * smoothstep(1.0, 0.97, r)) * Strength;
"""

def paint(name, code, params, colour, domain, blend):
    path = '/Game/Raid/' + name
    if assets.does_asset_exist(path):
        m = unreal.load_asset(path)
        lib.delete_all_material_expressions(m)
    else: m = unreal.AssetToolsHelpers.get_asset_tools().create_asset(name, '/Game/Raid', unreal.Material, unreal.MaterialFactoryNew())
    m.set_editor_property('material_domain', domain)
    m.set_editor_property('blend_mode', blend)
    e = lib.create_material_expression(m, unreal.MaterialExpressionCustom, -300, 0)
    e.set_editor_property('code', code)
    e.set_editor_property('output_type', unreal.CustomMaterialOutputType.CMOT_FLOAT1)
    colour_node = lib.create_material_expression(m, unreal.MaterialExpressionVectorParameter, -700, -250)
    colour_node.set_editor_property('parameter_name', 'Colour')
    colour_node.set_editor_property('default_value', unreal.LinearColor(*colour))
    sources = {'UV': lib.create_material_expression(m, unreal.MaterialExpressionTextureCoordinate, -700, 0), 'T': lib.create_material_expression(m, unreal.MaterialExpressionTime, -700, 90)}
    for i, (n, v) in enumerate(params.items()):
        s = lib.create_material_expression(m, unreal.MaterialExpressionScalarParameter, -700, 180 + i * 90)
        s.set_editor_property('parameter_name', n)
        s.set_editor_property('default_value', v)
        sources[n] = s
    slots = []
    for n in sources:
        i = unreal.CustomInput()
        i.set_editor_property('input_name', n)
        slots.append(i)
    e.set_editor_property('inputs', slots)
    for n, s in sources.items(): lib.connect_material_expressions(s, '', e, n)
    light = lib.create_material_expression(m, unreal.MaterialExpressionMultiply, 0, -200)
    lib.connect_material_expressions(colour_node, '', light, 'A')
    lib.connect_material_expressions(e, '', light, 'B')
    lib.connect_material_property(e, '', unreal.MaterialProperty.MP_OPACITY)
    lib.connect_material_property(light, '', unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    lib.recompile_material(m)
    assets.save_loaded_asset(m)
    unreal.log('OUT ' + name)

paint('M_Mark', RING, dict(Strength=1), (0.3, 0.8, 1, 1), unreal.MaterialDomain.MD_DEFERRED_DECAL, unreal.BlendMode.BLEND_TRANSLUCENT)
