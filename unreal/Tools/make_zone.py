# Builds /Game/Raid/M_Zone, the paint for danger areas on the ground. Run it inside the Unreal editor.
import unreal

CODE = """
float2 p = (UV - 0.5) * 2;
float r = length(p), a = abs(atan2(p.y, p.x));
float d, f;
if (Shape < 0.5)      { d = 1 - r; f = r; }
else if (Shape < 1.5) { d = min(1 - r, sin(clamp(HalfAngle - a, -1.57, 1.57)) * r); f = r; }
else if (Shape < 2.5) { d = min(1 - r, r - Inner); f = (r - Inner) / max(0.01, 1 - Inner); }
else                  { d = min(HalfWidth - abs(p.y), 1 - abs(p.x)); f = abs(p.y) / max(0.01, HalfWidth); }
d *= Metres;                                       // how far inside, in metres
float inside = smoothstep(0, 0.08, d);
float rim = inside * (exp(-d * 9) + 0.35 * exp(-d * 1.6));
float2 q = p * Metres * 0.9;
float n = 0, amp = 0.55;
for (int i = 0; i < 4; i++)
{
    float2 c = floor(q + T * 0.35 * (i + 1)), w = frac(q + T * 0.35 * (i + 1));
    w = w * w * (3 - 2 * w);
    #define H(o) frac(sin(dot(c + o, float2(127.1, 311.7))) * 43758.5453)
    n += amp * lerp(lerp(H(float2(0,0)), H(float2(1,0)), w.x), lerp(H(float2(0,1)), H(float2(1,1)), w.x), w.y);
    #undef H
    q = q * 2.03 + 17; amp *= 0.5;
}
float warn = inside * (0.10 + 0.22 * step(f, Fill)) + rim * (0.8 + 0.2 * sin(T * 9));
float front = inside * exp(-abs(f - Fill) * Metres * 5) * 0.6;
float veins = pow(saturate(1 - abs(n - 0.5) * 5), 3);
float burn = inside * (0.35 * n + 1.1 * veins) + rim * 0.7;
return lerp(warn + front, burn, Burning);
"""

path, name = '/Game/Raid', 'M_Zone'
lib = unreal.MaterialEditingLibrary
if unreal.EditorAssetLibrary.does_asset_exist(f'{path}/{name}'):
    m = unreal.load_asset(f'{path}/{name}')
    lib.delete_all_material_expressions(m)
else:
    m = unreal.AssetToolsHelpers.get_asset_tools().create_asset(name, path, unreal.Material, unreal.MaterialFactoryNew())
m.set_editor_property('material_domain', unreal.MaterialDomain.MD_DEFERRED_DECAL)
m.set_editor_property('blend_mode', unreal.BlendMode.BLEND_TRANSLUCENT)

custom = lib.create_material_expression(m, unreal.MaterialExpressionCustom, -300, 0)
custom.set_editor_property('code', CODE)
custom.set_editor_property('output_type', unreal.CustomMaterialOutputType.CMOT_FLOAT1)
names = ['UV', 'T', 'Shape', 'Inner', 'HalfAngle', 'HalfWidth', 'Metres', 'Fill', 'Burning']
inputs = []
for n in names:
    i = unreal.CustomInput()
    i.set_editor_property('input_name', n)
    inputs.append(i)
custom.set_editor_property('inputs', inputs)
defaults = dict(Shape=0, Inner=0, HalfAngle=0.6, HalfWidth=0.1, Metres=4, Fill=0.5, Burning=0)
for row, n in enumerate(names):
    if n == 'UV': e = lib.create_material_expression(m, unreal.MaterialExpressionTextureCoordinate, -700, row * 90)
    elif n == 'T': e = lib.create_material_expression(m, unreal.MaterialExpressionTime, -700, row * 90)
    else:
        e = lib.create_material_expression(m, unreal.MaterialExpressionScalarParameter, -700, row * 90)
        e.set_editor_property('parameter_name', n)
        e.set_editor_property('default_value', defaults[n])
    lib.connect_material_expressions(e, '', custom, n)
colour = lib.create_material_expression(m, unreal.MaterialExpressionVectorParameter, -300, -300)
colour.set_editor_property('parameter_name', 'Colour')
colour.set_editor_property('default_value', unreal.LinearColor(1, 0.22, 0.03, 1))
glow = lib.create_material_expression(m, unreal.MaterialExpressionMultiply, 0, -200)
lib.connect_material_expressions(colour, '', glow, 'A')
lib.connect_material_expressions(custom, '', glow, 'B')
bright = lib.create_material_expression(m, unreal.MaterialExpressionMultiply, 150, -200)
bright.set_editor_property('const_b', 6.0)
lib.connect_material_expressions(glow, '', bright, 'A')
clamp = lib.create_material_expression(m, unreal.MaterialExpressionSaturate, 0, 60)
lib.connect_material_expressions(custom, '', clamp, '')
lib.connect_material_property(bright, '', unreal.MaterialProperty.MP_EMISSIVE_COLOR)
lib.connect_material_property(clamp, '', unreal.MaterialProperty.MP_OPACITY)
lib.recompile_material(m)
unreal.EditorAssetLibrary.save_loaded_asset(m)
str(len(lib.get_material_errors(m)) if hasattr(lib, 'get_material_errors') else 'saved')
