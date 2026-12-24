# Builds the paints for spells: M_Shell (a dome of light), M_Rune (a friendly circle on the ground), M_Orb and M_Tail (a missile).
# Run it inside the Unreal editor.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import unreal
from kit import Paint, SMOOTH, lib, tune

GLOW = dict(blend_mode=unreal.BlendMode.BLEND_ADDITIVE, shading_model=unreal.MaterialShadingModel.MSM_UNLIT)


def number(k, name, value): return k.node(unreal.MaterialExpressionScalarParameter, parameter_name=name, default_value=value)
def colour(k): return k.node(unreal.MaterialExpressionVectorParameter, parameter_name='Colour', default_value=unreal.LinearColor(1, 0.6, 0.15, 1))
def rgb(source): return (source, 'RGB')


def make_shell():
    k = Paint('M_Shell')
    tune(k.m, two_sided=False, **GLOW)
    edge = k.node(unreal.MaterialExpressionFresnel, exponent=1.0, base_reflect_fraction=0.0)
    at = k.node(unreal.MaterialExpressionLocalPosition)
    k.out(k.code(SMOOTH + """
        float3 n = normalize(At + 0.001);
        float2 q = float2(atan2(n.y, n.x) * 3, n.z * 4);
        CLOUD(c, q + float2(T * 0.25, -T * 0.6), 3)
        float veins = pow(saturate(1 - abs(c - 0.5) * 6), 3);
        float bands = pow(0.5 + 0.5 * sin(n.z * 14 - T * 5), 8) * 0.25;
        float glow = pow(saturate(Edge), 3) * 1.5 + veins * (0.10 + 0.5 * Edge * Edge) + bands * Edge + 0.012;
        glow *= lerp(1, smoothstep(0.45, 0.8, n.x), Front);          // a wall instead of a dome
        glow *= smoothstep(-0.02, 0.10, n.z + 1 - Cut);              // open below
        return Colour * glow * Fade * 2.2;
        """, 3, At=at, Edge=edge, T=k.node(unreal.MaterialExpressionTime), Front=number(k, 'Front', 0), Cut=number(k, 'Cut', 1), Fade=number(k, 'Fade', 1), Colour=rgb(colour(k))),
        unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    k.done()


def make_rune():
    k = Paint('M_Rune')
    tune(k.m, material_domain=unreal.MaterialDomain.MD_DEFERRED_DECAL, blend_mode=unreal.BlendMode.BLEND_TRANSLUCENT)
    shape = k.code("""
        float2 p = (UV - 0.5) * 2;
        float r = length(p), a = atan2(p.y, p.x), px = 1 / max(1.0, Metres * 40), fine = min(1.0, 2.2 / Metres);
        #define RING(at, w) smoothstep((w) + px, (w) * 0.3, abs(r - (at)))
        float s = RING(0.95, 0.016 * fine) + 0.7 * RING(0.95 - 0.08 * fine, 0.007 * fine) + 0.6 * RING(0.52, 0.007 * fine);
        float turn = a + T * 0.25, back = a - T * 0.18;
        float teeth = smoothstep(0.25, 0.32, abs(frac(turn * round(24 / fine) / 6.2831853) - 0.5)) * step(abs(r - 0.95 + 0.04 * fine), 0.022 * fine);
        float2 star = float2(cos(back), sin(back)) * r;               // two squares turned against each other
        float2 k1 = abs(star), k2 = abs(float2(star.x + star.y, star.x - star.y) * 0.7071);
        float lines = smoothstep(0.012 * fine, 0.003 * fine, abs(max(k1.x, k1.y) - 0.60)) + smoothstep(0.012 * fine, 0.003 * fine, abs(max(k2.x, k2.y) - 0.60));
        s += 0.8 * teeth + lerp(0.35, 0.8, fine) * lines * step(r, 0.86);
        s += 0.10 * smoothstep(1, 0.2, r) + 0.18 * exp(-abs(0.95 - r) * 14) * step(r, 0.96);
        float open = smoothstep(Grow * 1.06, Grow, r);                // it spreads from the middle
        return saturate(s * step(r, 0.985)) * open * Fade * (0.85 + 0.15 * sin(T * 3));
        """, 1, UV=k.node(unreal.MaterialExpressionTextureCoordinate), T=k.node(unreal.MaterialExpressionTime), Metres=number(k, 'Metres', 8), Grow=number(k, 'Grow', 1), Fade=number(k, 'Fade', 1))
    k.out(k.code('return Colour * Shape * 2.4;', 3, Colour=rgb(colour(k)), Shape=shape), unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    k.out(shape, unreal.MaterialProperty.MP_OPACITY)
    k.done()


def make_orb():
    k = Paint('M_Orb')
    tune(k.m, two_sided=False, **GLOW)
    edge = k.node(unreal.MaterialExpressionFresnel, exponent=1.0, base_reflect_fraction=0.0)
    at = k.node(unreal.MaterialExpressionLocalPosition)
    k.out(k.code(SMOOTH + """
        float3 n = normalize(At + 0.001);
        CLOUD(c, n.yz * 2.5 + n.xx * 1.7 + float2(T * 2.2, T * 1.3), 3)
        float core = pow(saturate(1 - Edge), 2.2);
        float3 hot = lerp(Colour, float3(1, 1, 1), pow(core, 4) * 0.5);
        return hot * core * (1.2 + 3.2 * saturate(c * 1.6 - 0.35)) * Power;
        """, 3, At=at, Edge=edge, T=k.node(unreal.MaterialExpressionTime), Power=number(k, 'Power', 3), Colour=rgb(colour(k))),
        unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    k.done()


def make_tail():
    k = Paint('M_Tail')   # on a cone whose tip points backwards
    tune(k.m, two_sided=False, **GLOW)
    edge = k.node(unreal.MaterialExpressionFresnel, exponent=1.0, base_reflect_fraction=0.0)
    at = k.node(unreal.MaterialExpressionLocalPosition)
    k.out(k.code(SMOOTH + """
        float far = saturate(At.z / 100 + 0.5);                       // 0 at the missile, 1 at the end
        CLOUD(c, float2(atan2(At.y, At.x) * 2, far * 5 + T * 9), 3)
        float body = pow(saturate(1 - Edge), 1.6) * pow(1 - far, 1.7) * smoothstep(0, 0.06, far);
        return Colour * body * (0.5 + 1.4 * c) * Power;
        """, 3, At=at, Edge=edge, T=k.node(unreal.MaterialExpressionTime), Power=number(k, 'Power', 2), Colour=rgb(colour(k))),
        unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    k.done()


def make_blade():
    k = Paint('M_Blade')  # behind a blade, everything else is in the colours of its corners
    tune(k.m, two_sided=True, **GLOW)
    v = k.node(unreal.MaterialExpressionVertexColor)
    k.out(k.code('return Colour * Alpha * Alpha * 2.6;', 3, Colour=(v, ''), Alpha=(v, 'A')), unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    k.done()


for make in (make_shell, make_rune, make_orb, make_tail, make_blade): make()
unreal.log('OUT spells painted')
