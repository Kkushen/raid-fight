# Builds /Game/Raid/M_Hole, the paint for a hole broken into ice: black water, a jagged white edge and cracks that run out from it.
import sys
import unreal
sys.path.insert(0, unreal.Paths.convert_relative_path_to_full(unreal.Paths.project_dir()) + 'Tools')
from kit import *

k = Paint('M_Hole')
tune(k.m, material_domain=unreal.MaterialDomain.MD_DEFERRED_DECAL, blend_mode=unreal.BlendMode.BLEND_TRANSLUCENT)
UV = k.node(unreal.MaterialExpressionTextureCoordinate)
T = k.node(unreal.MaterialExpressionTime)
Open = k.node(unreal.MaterialExpressionScalarParameter, parameter_name='Open', default_value=1)
Turn = k.node(unreal.MaterialExpressionScalarParameter, parameter_name='Turn', default_value=0)
SHAPE = """
float2 p = (float2(U, V) - 0.5) * 2; float r = length(p), a = atan2(p.y, p.x) + Turn;
float saw = 0.5 + 0.5 * sin(a * 5 + sin(a * 2 + Turn) * 2), fine = frac(sin(floor(a * 3.5 + 40) * 91.7 + Turn) * 437.5);
float edge = (0.44 + 0.10 * saw + 0.09 * fine) * Open;
float hole = smoothstep(0.02, -0.02, r - edge);
float rim = smoothstep(0.13, 0.0, abs(r - edge - 0.04)) * step(edge - 0.05, r);
float k = frac(a * 1.4324 + 0.13 * sin(r * 17 + Turn)), line_ = smoothstep(0.045, 0.0, abs(k - 0.5) * r) * step(edge, r) * smoothstep(0.98 * Open, 0.5 * Open, r);
"""
ends = [k.node(unreal.MaterialExpressionComponentMask, r=i == 0, g=i == 1, b=False, a=False) for i in (0, 1)]
for one in ends: lib.connect_material_expressions(UV, "", one, "")
args = dict(U=ends[0], V=ends[1], Open=Open, Turn=Turn)
k.out(k.code(SHAPE + 'return lerp(float3(0.75, 0.88, 0.95), float3(0.004, 0.018, 0.028), hole);', 3, **args), unreal.MaterialProperty.MP_BASE_COLOR)
k.out(k.code(SHAPE + 'return hole * float3(0.0, 0.05, 0.08) * (0.6 + 0.4 * sin(r * 26 - T * 5)) + rim * float3(0.10, 0.26, 0.36);', 3, T=T, **args), unreal.MaterialProperty.MP_EMISSIVE_COLOR)
k.out(k.code(SHAPE + 'return lerp(0.55, 0.05, hole);', 1, **args), unreal.MaterialProperty.MP_ROUGHNESS)
k.out(k.code(SHAPE + 'return saturate(hole + rim * 0.95 + line_ * 0.7) * step(0.02, Open);', 1, **args), unreal.MaterialProperty.MP_OPACITY)
k.done()
unreal.log('OUT hole')
