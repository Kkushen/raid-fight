# Builds /Game/Raid/M_Ghost: somebody made of pale light, whose legs fade into mist. Cloth, skin and hair hand in their own pictures.
import sys
import unreal
sys.path.insert(0, unreal.Paths.convert_relative_path_to_full(unreal.Paths.project_dir()) + 'Tools')
from kit import *

WHITE = '/Engine/EngineResources/WhiteSquareTexture'
k = Paint('M_Ghost')
tune(k.m, blend_mode=unreal.BlendMode.BLEND_MASKED, shading_model=unreal.MaterialShadingModel.MSM_UNLIT, two_sided=True, used_with_skeletal_mesh=True, used_with_clothing=True)
def number(name, value): return k.node(unreal.MaterialExpressionScalarParameter, parameter_name=name, default_value=value)
def paper(name): return k.node(unreal.MaterialExpressionTextureSampleParameter2D, parameter_name=name, texture=unreal.load_asset(WHITE), sampler_type=unreal.MaterialSamplerType.SAMPLERTYPE_COLOR)
P = k.node(unreal.MaterialExpressionWorldPosition)
O = k.node(unreal.MaterialExpressionActorPositionWS)
N = k.node(unreal.MaterialExpressionVertexNormalWS)
V = k.node(unreal.MaterialExpressionCameraVectorWS)
T = k.node(unreal.MaterialExpressionTime)
skin, hair = paper('Skin'), paper('Hair')
k.out(k.code("""
float3 n = normalize(N) * (dot(N, V) < 0 ? -1 : 1);
float edge = pow(1 - saturate(dot(n, V)), 2.2);
float light = saturate(dot(n, normalize(float3(-0.4, 0.3, 0.8))) * 0.5 + 0.5);
float drawn = lerp(0.55, pow(saturate(dot(Skin, float3(0.3, 0.6, 0.1))), 0.6) * 1.3, HasSkin);
float up = saturate((P.z - O.z) / Tall);
float wave = 0.88 + 0.12 * sin(P.z * 0.05 - T * 2.2);
float folds = pow(saturate(dot(Skin, float3(0.5, 0.35, 0.15))), 0.8);
float3 body = lerp(float3(0.010, 0.060, 0.075), float3(0.20, 0.60, 0.60), light * drawn);
float3 dress = lerp(float3(0.002, 0.018, 0.035), float3(0.02, 0.16, 0.24), light * (0.35 + folds));
body = lerp(body, dress, Dressed);
return (body * 0.95 + float3(0.25, 1.0, 0.90) * edge * lerp(0.6, 0.45, Dressed)) * wave * lerp(1.5, 1, up);""", 3,
    P=P, O=O, N=N, V=V, T=T, Skin=(skin, 'RGB'), HasSkin=number('HasSkin', 0), Dressed=number('Dressed', 0), Tall=number('Tall', 180)), unreal.MaterialProperty.MP_EMISSIVE_COLOR)
k.out(k.code(SMOOTH + """
float up = (P.z - O.z) / Tall;
CLOUD(mist, float2(atan2(P.y - O.y, P.x - O.x) * 2.2, P.z * 0.018 - T * 0.5), 3)
float there = lerp(1, smoothstep(0.30, 0.66, up + (mist - 0.5) * 0.30), Fades) * 0.93;
float grain = frac(52.9829189 * frac(dot(Parameters.SvPosition.xy + 5.588238 * View.StateFrameIndexMod8, float2(0.06711056, 0.00583715))));
return Shown * (lerp(1, Hair, HasHair) > 0.33) * (there > grain ? 1 : 0);""", 1,
    P=P, O=O, T=T, Hair=(hair, 'R'), HasHair=number('HasHair', 0), Shown=number('Shown', 1), Fades=number('Fades', 1), Tall=number('Tall', 180)), unreal.MaterialProperty.MP_OPACITY_MASK)
k.done()
unreal.log('OUT ghost')
