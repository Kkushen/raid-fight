# Builds /Game/Raid/M_Mark, the ring under selected raiders, and /Game/Raid/M_Icon, the drawn buttons of the raid leader.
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

# Shapes are distances: below zero is inside. y points down.
ICON = """
struct Draw
{
    float seg(float2 p, float2 a, float2 b, float w) { float2 d = b - a; return length(p - a - d * saturate(dot(p - a, d) / dot(d, d))) - w; }
    float box(float2 p, float2 b) { float2 d = abs(p) - b; return length(max(d, 0)) + min(max(d.x, d.y), 0); }
    float head(float2 p, float2 tip, float2 way, float s, float w) { float2 n = float2(-way.y, way.x); return min(seg(p, tip, tip - way * s + n * s, w), seg(p, tip, tip - way * s - n * s, w)); }
    float arrow(float2 p, float2 from, float2 tip, float s, float w) { return min(seg(p, from, tip, w), head(p, tip, normalize(tip - from), s, w)); }
    float shield(float2 p) { float2 q = float2(abs(p.x), p.y); float d = max(q.x - 0.44, -(q.y + 0.50)); return max(d, dot(q - float2(0.44, 0.02), normalize(float2(0.62, 0.44)))); }
    float man(float2 p, float s) { p /= s; float d = length(p - float2(0, -0.30)) - 0.17; float2 q = p - float2(0, 0.42); return min(d, max(length(q) - 0.42, q.y - 0.02)) * s; }
    float four(float2 p, bool away)
    {
        float2 q = abs(p); if (q.y > q.x) q = q.yx;
        return away ? arrow(q, float2(0.20, 0), float2(0.62, 0), 0.19, 0.055) : arrow(q, float2(0.68, 0), float2(0.24, 0), 0.19, 0.055);
    }
};
Draw d;
float2 p = (UV - 0.5) * 2; float s = 1; int k = (int)(Icon + 0.5);
float2 m = float2(abs(p.x), p.y);
if (k == 0) { s = min(d.man(p - float2(0.26, 0.02), 0.95), min(d.arrow(p, float2(-0.18, -0.02), float2(-0.62, -0.02), 0.2, 0.055), min(d.seg(p, float2(-0.05, 0.28), float2(-0.40, 0.28), 0.04), d.seg(p, float2(-0.05, -0.32), float2(-0.40, -0.32), 0.04)))); }     // dodge
else if (k == 1) { s = min(d.shield(p), 1); s = max(s, -d.seg(p, float2(0, -0.34), float2(0, 0.40), 0.04)); s = max(s, -d.seg(p, float2(-0.3, -0.12), float2(0.3, -0.12), 0.04)); }                         // brace
else if (k == 2) { s = min(abs(length(p) - 0.52) - 0.065, d.seg(p, float2(-0.36, -0.36), float2(0.36, 0.36), 0.065)); s = min(s, d.seg(p, float2(0.10, -0.32), float2(-0.02, -0.02), 0.05)); }              // kick
else if (k == 3) { s = min(d.man(p - float2(0, 0.08), 0.95), d.man(m - float2(0.44, -0.10), 0.62)); }                                                                                                       // adds
else if (k == 4) { s = min(d.four(p, false), length(p) - 0.12); }                                                                                                                                          // gather
else if (k == 5) { float2 q = p - float2(0, 0.16); float drop = min(length(q) - 0.36, max(d.box(float2(abs(p.x) * 0.86 + (p.y + 0.62) * -0.42, p.y + 0.26), float2(0.001, 0.36)), -1)); s = drop;
    s = max(s, -d.head(p, float2(0, 0.02), float2(0, -1), 0.17, 0.045)); s = max(s, -d.head(p, float2(0, 0.24), float2(0, -1), 0.17, 0.045)); }                                                             // bloodlust
else if (k == 6) { float2 q = p - float2(-0.14, 0.04); s = abs(length(q) - 0.36) - 0.05; s = max(s, 0.62 - abs(atan2(q.y, q.x) + 0.75)); s = min(s, d.seg(p, float2(0.62, -0.62), float2(-0.10, 0.02), 0.075)); s = min(s, min(d.seg(p, float2(-0.02, -0.28), float2(0.16, 0.14), 0.05), 1)); }                                                              // interrupt
else if (k == 7) { s = max(abs(d.shield(p)) - 0.05, -1); s = min(s, min(d.seg(p, float2(0, -0.24), float2(0, 0.20), 0.065), d.seg(p, float2(-0.21, -0.02), float2(0.21, -0.02), 0.065))); }                 // defensive
else if (k == 8) { float2 q = abs(p); if (q.y > q.x) q = q.yx; s = min(abs(length(p) - 0.42) - 0.055, min(d.seg(q, float2(0.30, 0), float2(0.66, 0), 0.055), length(p) - 0.09)); }                          // focus
else if (k == 9) { s = min(d.seg(p, float2(-0.34, -0.50), float2(-0.34, 0.12), 0.09), length(p - float2(-0.34, 0.42)) - 0.11); float r = length(p + float2(0.34, 0.06)); float aa = abs(atan2(p.y + 0.06, p.x + 0.34));
    s = min(s, max(min(min(abs(r - 0.42), abs(r - 0.66)), abs(r - 0.90)) - 0.05, (aa - 0.62) * r)); }                                                                                                       // taunt
else if (k == 10) { s = min(d.four(p, true), length(p) - 0.09); }                                                                                                                                          // spread
else if (k == 11) { s = min(d.man(p - float2(0, 0.06), 0.8), min(d.man(m - float2(0.30, 0.0), 0.7), 1)); s = min(s, d.arrow(p, float2(0, -0.86), float2(0, -0.50), 0.14, 0.05)); }                         // stack
else if (k == 12) { float2 q = p; float a = atan2(q.y, q.x); s = max(abs(length(q) - 0.48) - 0.065, a > -0.5 && a < 0.55 ? 0.1 : -1); s = min(s, d.head(p, float2(0.42, 0.40), normalize(float2(0.45, -0.9)) * float2(1, -1) * float2(1, 1), 0.001, 0.0) + 1); s = min(s, d.head(p, float2(0.47, -0.10), normalize(float2(0.35, 1)), 0.24, 0.06)); s = min(s, length(p) - 0.16); }   // turn the boss
else if (k == 13) { s = min(length(p - float2(-0.32, -0.30)) - 0.20, d.arrow(p, float2(-0.10, -0.10), float2(0.46, 0.44), 0.26, 0.065)); }                          // drag
else if (k == 14) { s = d.arrow(p, float2(0.55, 0), float2(-0.55, 0), 0.32, 0.075); }                                                                                 // left
else if (k == 15) { s = d.arrow(p, float2(-0.55, 0), float2(0.55, 0), 0.32, 0.075); }                                                                                 // right
else if (k == 16) { s = min(d.arrow(p, float2(0, 0.66), float2(0, -0.02), 0.26, 0.07), abs(length(p - float2(0, -0.36)) - 0.22) - 0.055); }                           // in
else if (k == 17) { s = min(d.arrow(p, float2(0, -0.10), float2(0, 0.62), 0.26, 0.07), abs(length(p - float2(0, -0.40)) - 0.22) - 0.055); }                           // out
else if (k == 18) { s = min(length(p - float2(0, 0.22)) - 0.20, max(abs(length(p - float2(0, 0.10)) - 0.52) - 0.06, p.y - 0.10)); s = min(s, d.head(p, float2(0.52, 0.24), float2(0, 1), 0.2, 0.055)); } // behind
else if (k == 19) { float2 q = abs(p); s = max(max(q.x, q.y) - 0.50, (q.x + q.y) * 0.7071 - 0.50); s = max(s, -(max(max(q.x, q.y) - 0.40, (q.x + q.y) * 0.7071 - 0.40))); s = min(s, d.seg(p, float2(-0.2, 0), float2(0.2, 0), 0.07)); } // hold
else if (k == 20) { s = min(d.box(p - float2(0, 0.20), float2(0.32, 0.26)), max(dot(m - float2(0, -0.56), normalize(float2(0.75, -1)) * float2(1, 1) * float2(1, 1)), p.y + 0.02)); s = max(s, -d.box(p - float2(0, 0.30), float2(0.10, 0.18))); } // home
else if (k == 21) { float2 q = p - float2(0, 0.24); float f = length(q * float2(1, 0.95)) - 0.36; float t1 = max(length(p - float2(-0.42, -0.12)) - 0.62, -(length(p - float2(-0.62, -0.30)) - 0.50)); t1 = max(t1, p.y - 0.25); s = min(f, max(t1, abs(p.x) - 0.34)); s = max(s, -(length((p - float2(0.02, 0.36)) * float2(1.3, 0.9)) - 0.17)); } // all in
else if (k == 22) { s = abs(d.shield(p)) - 0.05; s = min(s, min(d.seg(p, float2(-0.20, 0.00), float2(-0.04, 0.18), 0.06), d.seg(p, float2(-0.04, 0.18), float2(0.24, -0.20), 0.06))); }  // safe
else if (k == 23) { s = min(d.box(p, float2(0.16, 0.52)), d.box(p, float2(0.52, 0.16))) - 0.03; }                                                                      // heal up
else if (k == 24) { float w = sin(p.x * 7) * 0.08; s = abs(frac((p.y + w) * 2.6 + 0.5) - 0.5) / 2.6 - 0.055; s = max(s, max(abs(p.x) - 0.56, abs(p.y + w) - 0.5)); }   // calm
else if (k == 25) { s = min(d.head(p, float2(0, -0.55), float2(0, -1), 0.40, 0.075), min(d.head(p, float2(0, -0.15), float2(0, -1), 0.40, 0.075), d.head(p, float2(0, 0.25), float2(0, -1), 0.40, 0.075))); } // hype
float shape = smoothstep(0.025, -0.025, s), halo = exp(-max(s, 0) * 9);

float edge = 1 - max(abs(p.x), abs(p.y));                                  // a plate with a metal rim
float grain = frac(sin(dot(floor(UV * 64), float2(12.9, 78.2))) * 43758.5);
float3 metal = lerp(float3(0.10, 0.062, 0.025), float3(0.62, 0.42, 0.17), saturate(0.55 - p.y * 0.5 + p.x * 0.12)) * (0.92 + 0.08 * grain);
metal = lerp(metal, metal * 0.25, smoothstep(0.045, 0.015, abs(edge - 0.115)));
float3 back = Colour * (0.020 + 0.13 * pow(saturate(1 - length(p - float2(0, 0.25)) * 0.75), 2)) + 0.004;
float3 ink = lerp(Colour, float3(1, 0.95, 0.85), 0.55 + 0.25 * saturate(-p.y)) * (0.75 + Lit * 0.5);
float3 c = back + Colour * halo * (0.10 + 0.35 * Lit); c = lerp(c, ink, shape);
float turn = frac(atan2(p.x, -p.y) / 6.2831853 + 1);                       // what is left of the cooldown is dark
float dark = step(turn, 1) * step(1 - Cool, turn) * step(0.001, Cool);
c *= lerp(1, 0.22, dark); c = lerp(c, dot(c, 0.33).xxx, 0.6 * dark);
c = lerp(metal * (1 + Lit * 1.6) + Lit * Colour * 0.5, c, smoothstep(0.10, 0.12, edge));
c += Pressed * (0.25 + 0.6 * Colour) * smoothstep(0.0, 0.3, edge);
return c;
"""

def paint(name, code, size, params, colour, domain, blend):
    path = '/Game/Raid/' + name
    if assets.does_asset_exist(path):
        m = unreal.load_asset(path)
        lib.delete_all_material_expressions(m)
    else: m = unreal.AssetToolsHelpers.get_asset_tools().create_asset(name, '/Game/Raid', unreal.Material, unreal.MaterialFactoryNew())
    m.set_editor_property('material_domain', domain)
    m.set_editor_property('blend_mode', blend)
    e = lib.create_material_expression(m, unreal.MaterialExpressionCustom, -300, 0)
    e.set_editor_property('code', code)
    e.set_editor_property('output_type', unreal.CustomMaterialOutputType.CMOT_FLOAT1 if size == 1 else unreal.CustomMaterialOutputType.CMOT_FLOAT3)
    colour_node = lib.create_material_expression(m, unreal.MaterialExpressionVectorParameter, -700, -250)
    colour_node.set_editor_property('parameter_name', 'Colour')
    colour_node.set_editor_property('default_value', unreal.LinearColor(*colour))
    sources = {'UV': lib.create_material_expression(m, unreal.MaterialExpressionTextureCoordinate, -700, 0), 'T': lib.create_material_expression(m, unreal.MaterialExpressionTime, -700, 90)}
    if size == 3: sources['Colour'] = colour_node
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
    light = e
    if size == 1:
        light = lib.create_material_expression(m, unreal.MaterialExpressionMultiply, 0, -200)
        lib.connect_material_expressions(colour_node, '', light, 'A')
        lib.connect_material_expressions(e, '', light, 'B')
        lib.connect_material_property(e, '', unreal.MaterialProperty.MP_OPACITY)
    lib.connect_material_property(light, '', unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    lib.recompile_material(m)
    assets.save_loaded_asset(m)
    unreal.log('OUT ' + name)

paint('M_Mark', RING, 1, dict(Strength=1), (0.3, 0.8, 1, 1), unreal.MaterialDomain.MD_DEFERRED_DECAL, unreal.BlendMode.BLEND_TRANSLUCENT)
paint('M_Icon', ICON, 3, dict(Icon=0, Cool=0, Lit=0, Pressed=0), (1, 0.5, 0.1, 1), unreal.MaterialDomain.MD_UI, unreal.BlendMode.BLEND_OPAQUE)
