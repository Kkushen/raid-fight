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
float2 m = p * Metres;
float own = step(0, d);
if (Shape < 0.5)                                   // several of a kind look like one: no rims inside, and nothing is painted twice
{
    float4 near[8] = { N0, N1, N2, N3, N4, N5, N6, N7 };
    for (int k = 0; k < 8; k++)
    {
        float e = near[k].z - length(m - near[k].xy);
        if (near[k].z > 0 && e > 0 && near[k].w > 0.5) own = 0;
        if (near[k].z > 0) d = max(d, e);
    }
}
float inside = own * smoothstep(0, 0.08, d);
float rim = inside * (exp(-d * 9) + 0.2 * exp(-d * 1.6));
// arrows along the edge, they run in or out
float along = Shape > 2.5 ? frac(m.x / 1.6) - 0.5 : frac(atan2(p.y, p.x) / 6.2831853 * max(8, round(Metres * 3))) - 0.5;
float run = Kind < 1.5 ? d + abs(along) * 0.9 - T * 0.9 : d - abs(along) * 0.9 + T * 0.9;
float arrows = inside * smoothstep(0.30, 0.22, abs(frac(run / 1.1) - 0.5)) * smoothstep(0.46, 0.40, abs(along)) * smoothstep(2.4, 1.2, d);
// stripes: keep out
float2 w0 = m + Place.xy;
float stripes = inside * smoothstep(0.20, 0.26, abs(frac((w0.x + w0.y) * 0.62) - 0.5)) * step(0, Fill);
// a beam that turns: arrows across it, the way it goes
float aside = abs(frac(m.x / 3.0) - 0.5) * 3.0;
float turning = abs(Turns) * inside * smoothstep(0.30, 0.22, abs(frac((m.y * Turns + aside * 0.8 - T * 1.1) / 1.1) - 0.5)) * smoothstep(1.05, 0.95, aside);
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
float full = step(f, Fill);
float warn = Kind < 0.5 ? inside * (0.05 + 0.05 * full) + stripes * (0.20 + 0.26 * full) * (1 - abs(Turns)) + turning * 0.7 : inside * (0.05 + 0.10 * full) + arrows * 0.55;
warn += rim * (0.75 + 0.15 * sin(T * 9)) + (Kind > 0.5 && Kind < 1.5 ? inside * step(d, 0.22) * 0.5 : 0);
float front = inside * exp(-abs(f - Fill) * Metres * 5) * 0.6;
float veins = pow(saturate(1 - abs(n - 0.5) * 5), 3);
float burn = inside * (0.28 * n + 0.8 * veins) * lerp(1, 0.45, saturate((Metres - 8) / 16)) + rim * 0.45 + turning * 0.8; // a whole arena of it would drown everything else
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
names = ['UV', 'T', 'Shape', 'Inner', 'HalfAngle', 'HalfWidth', 'Metres', 'Fill', 'Burning', 'Kind', 'Turns', 'Place'] + [f'N{i}' for i in range(8)]
inputs = []
for n in names:
    i = unreal.CustomInput()
    i.set_editor_property('input_name', n)
    inputs.append(i)
custom.set_editor_property('inputs', inputs)
defaults = dict(Shape=0, Inner=0, HalfAngle=0.6, HalfWidth=0.1, Metres=4, Fill=0.5, Burning=0, Kind=0, Turns=0)
for row, n in enumerate(names):
    if n == 'UV': e = lib.create_material_expression(m, unreal.MaterialExpressionTextureCoordinate, -700, row * 90)
    elif n == 'T': e = lib.create_material_expression(m, unreal.MaterialExpressionTime, -700, row * 90)
    elif n == 'Place' or n[0] == 'N':              # a place and a size, in metres
        e = lib.create_material_expression(m, unreal.MaterialExpressionVectorParameter, -700, row * 90)
        e.set_editor_property('parameter_name', n.replace('N', 'Near'))
        e.set_editor_property('default_value', unreal.LinearColor(0, 0, 0, 0))
    else:
        e = lib.create_material_expression(m, unreal.MaterialExpressionScalarParameter, -700, row * 90)
        e.set_editor_property('parameter_name', n)
        e.set_editor_property('default_value', defaults[n])
    lib.connect_material_expressions(e, 'RGBA' if n[0] == 'N' else '', custom, n)
colour = lib.create_material_expression(m, unreal.MaterialExpressionVectorParameter, -300, -300)
colour.set_editor_property('parameter_name', 'Colour')
colour.set_editor_property('default_value', unreal.LinearColor(1, 0.22, 0.03, 1))
glow = lib.create_material_expression(m, unreal.MaterialExpressionMultiply, 0, -200)
lib.connect_material_expressions(colour, '', glow, 'A')
lib.connect_material_expressions(custom, '', glow, 'B')
bright = lib.create_material_expression(m, unreal.MaterialExpressionMultiply, 150, -200)
bright.set_editor_property('const_b', 1.7)
lib.connect_material_expressions(glow, '', bright, 'A')
clamp = lib.create_material_expression(m, unreal.MaterialExpressionSaturate, 0, 60)
lib.connect_material_expressions(custom, '', clamp, '')
lib.connect_material_property(bright, '', unreal.MaterialProperty.MP_EMISSIVE_COLOR)
lib.connect_material_property(clamp, '', unreal.MaterialProperty.MP_OPACITY)
lib.recompile_material(m)
unreal.EditorAssetLibrary.save_loaded_asset(m)
str(len(lib.get_material_errors(m)) if hasattr(lib, 'get_material_errors') else 'saved')
