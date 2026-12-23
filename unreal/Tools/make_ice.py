# Builds /Game/Raid/M_Ice: clear ice with cracks in it, so that whoever is inside can be seen.
import sys
import unreal
sys.path.insert(0, unreal.Paths.convert_relative_path_to_full(unreal.Paths.project_dir()) + 'Tools')
from kit import *

k = Paint('M_Ice')
tune(k.m, blend_mode=unreal.BlendMode.BLEND_TRANSLUCENT, translucency_lighting_mode=unreal.TranslucencyLightingMode.TLM_SURFACE_PER_PIXEL_LIGHTING, two_sided=False)
P = k.node(unreal.MaterialExpressionWorldPosition)
rough = k.picture(NOISE, k.code('return float2(P.x + P.y, P.z * 0.6) / 130;', 2, P=P))
fine = k.picture(NOISE, k.code('return float2(P.x - P.y, P.z * 1.3) / 46 + 0.4;', 2, P=P))
edge = k.node(unreal.MaterialExpressionFresnel, exponent=1.6, base_reflect_fraction=0.03)
CRACK = 'float crack = pow(saturate(1 - abs(Rough.r - 0.5) * 9), 4) + 0.6 * pow(saturate(1 - abs(Fine.r - 0.5) * 7), 5);'
k.out(k.code(CRACK + 'return lerp(float3(0.20, 0.48, 0.72), float3(0.85, 0.95, 1), saturate(crack + Edge * 0.7));', 3, Rough=rough, Fine=fine, Edge=edge), unreal.MaterialProperty.MP_BASE_COLOR)
k.out(k.code(CRACK + 'return float3(0.05, 0.22, 0.38) * (0.25 + Edge * 1.3 + crack * 0.5);', 3, Rough=rough, Fine=fine, Edge=edge), unreal.MaterialProperty.MP_EMISSIVE_COLOR)
k.out(k.code(CRACK + 'return saturate(0.15 + Edge * 0.60 + crack * 0.22);', 1, Rough=rough, Fine=fine, Edge=edge), unreal.MaterialProperty.MP_OPACITY)
k.out(k.code('return 0.10 + Fine.r * 0.15;', 1, Fine=fine), unreal.MaterialProperty.MP_ROUGHNESS)
k.done()
unreal.log('OUT ice')
