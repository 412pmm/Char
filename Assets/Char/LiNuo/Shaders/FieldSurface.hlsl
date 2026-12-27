#ifndef FIELD_SURFACE_INCLUDED
#define FIELD_SURFACE_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
TEXTURE2D(_DetailMap); SAMPLER(sampler_DetailMap);
TEXTURE2D(_PackedMap); SAMPLER(sampler_PackedMap);
TEXTURE2D(_FaceSDF); SAMPLER(sampler_FaceSDF);
TEXTURE2D(_FaceMask); SAMPLER(sampler_FaceMask);
TEXTURE2D(_LipMask); SAMPLER(sampler_LipMask);
TEXTURE2D(_BlushMap); SAMPLER(sampler_BlushMap);
TEXTURE2D(_MatCap); SAMPLER(sampler_MatCap);
TEXTURE2D(_StrandMap);
TEXTURE2D(_StrandLines);
TEXTURE2D(_FacialMap);
TEXTURE2D(_TransmissionMap);
TEXTURE2D(_HairRamp);
TEXTURE2D(_SpecMask);
TEXTURE2D(_HairDepthMap); SAMPLER(sampler_HairDepthMap);
TEXTURE2D(_FringeDepthMap);
CBUFFER_START(UnityPerMaterial)
float4 _FringeX, _FringeY, _FringeZ, _FringeProjection;
float4 _FringeCastTint;
float _FringeCast, _FringeOffsetMM, _FringePenumbra;
float4 _HairDepthX, _HairDepthY, _HairDepthZ, _HairDepthParams;
float4 _HairBackTint, _HairShadowColor, _HairHighlight, _ContactRange;
float _LineDensity, _CrownBand, _FaceAccent, _RootProfile;
float _StrandDetail, _HairRampWeight, _HairShadowStrength, _HairBias, _HairSoftness, _SphereGain;
float4 _BaseMap_ST, _BaseColor, _ShadeColor;
float4 _BlushUV, _BlushTint, _BrowUVRect;
float _Blush, _ExpressionBlush, _BlushGain;
float4 _HeadForward, _HeadUp, _EyesWS, _EyeWindow;
float _UnderChin, _SDFSmooth, _Contact, _InkWidth, _Pearl, _Iridescence, _FaceDetail, _RootShade;
float _Part, _NormalStrength, _Metallic, _Gloss, _Specular, _Occlusion, _Reflection, _Studio, _Sheen;
float _Threshold, _Softness, _ReceiveShadow, _Ambient, _Fill, _Rim, _Contour;
float _SDFBias, _SDFFeather, _FlipSDF, _Parallax, _EyeLight, _BandWidth, _BandShift;
float _BrowReveal, _LashReveal, _BrowTop, _LashReach;
float _HairWriteBit, _EyeReadBit, _InkCull, _InkReach, _InkOffset;
float _FringeFade, _SideLimit, _UseAlpha, _Cutoff, _Opacity, _Cull, _SrcBlend, _DstBlend, _ZWrite;
CBUFFER_END
float3 _LightDirection, _LightPosition;

struct FieldInput
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float4 tangentOS : TANGENT;
    float2 uv : TEXCOORD0;
};
struct FieldVaryings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    half3 normalWS : TEXCOORD1;
    half4 tangentWS : TEXCOORD2;
    float2 uv : TEXCOORD3;
    half4 fogVertexLight : TEXCOORD4;
};

FieldVaryings FieldVert(FieldInput v)
{
    FieldVaryings o;
    VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
    VertexNormalInputs n = GetVertexNormalInputs(v.normalOS,v.tangentOS);
    o.positionCS = p.positionCS;
    o.positionWS = p.positionWS;
    o.normalWS = n.normalWS;
    o.tangentWS = half4(n.tangentWS, v.tangentOS.w * GetOddNegativeScale());
    o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
    o.fogVertexLight = half4(ComputeFogFactor(p.positionCS.z), VertexLighting(p.positionWS, n.normalWS));
    return o;
}

FieldVaryings FieldShadowVert(FieldInput v)
{
    FieldVaryings o = FieldVert(v);
    #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
        float3 L = normalize(_LightPosition-o.positionWS);
    #else
        float3 L = _LightDirection;
    #endif
    o.positionCS = TransformWorldToHClip(ApplyShadowBias(o.positionWS,o.normalWS,L));
    #if UNITY_REVERSED_Z
        o.positionCS.z = min(o.positionCS.z, UNITY_NEAR_CLIP_VALUE * o.positionCS.w);
    #else
        o.positionCS.z = max(o.positionCS.z, UNITY_NEAR_CLIP_VALUE * o.positionCS.w);
    #endif
    return o;
}

// D.a 在头发、眼睛和丝袜中有各自的语义，只有明确标记的材质做裁剪。
half Coverage(half a)
{
    half alpha = lerp(1.0h, a, _UseAlpha) * _Opacity * _BaseColor.a;
    clip(alpha - max(_Cutoff, .0001));
    return alpha;
}
// 投影和接收使用完全相同的头部局部光空间。近光源的发片深度较小。
float3 HairCoordinates(float3 p)
{
    float4 h = float4(p,1);
    return float3(dot(_HairDepthX,h),dot(_HairDepthY,h),dot(_HairDepthZ,h));
}
struct HairDepthVaryings
{
    float4 clipPos : SV_POSITION;
    float3 uvDepth : TEXCOORD0;
};
HairDepthVaryings FieldHairDepthVert(FieldInput v)
{
    HairDepthVaryings o;
    float3 q = HairCoordinates(TransformObjectToWorld(v.positionOS.xyz));
    o.clipPos = float4(q.xy*2-1,.5,1);
    #if UNITY_UV_STARTS_AT_TOP
        o.clipPos.y = -o.clipPos.y;
    #endif
    o.uvDepth = float3(TRANSFORM_TEX(v.uv,_BaseMap),q.z);
    return o;
}
// 只为头部建一个朝向相机的局部视锥。XY 和 Z 均按同一投影宽度归一化。
float4 FringeCoordinates(float3 p)
{
    float4 h=float4(p,1);
    float3 v=float3(dot(_FringeX,h),dot(_FringeY,h),dot(_FringeZ,h))-.5;
    return float4(v.xy,v.z+.5,1.+v.z*_FringeProjection.y);
}
HairDepthVaryings FieldFringeDepthVert(FieldInput v)
{
    HairDepthVaryings o;
    float4 q=FringeCoordinates(TransformObjectToWorld(v.positionOS.xyz));
    o.clipPos=float4(q.xy*2,.5*q.w,q.w);
    #if UNITY_UV_STARTS_AT_TOP
        o.clipPos.y=-o.clipPos.y;
    #endif
    o.uvDepth=float3(TRANSFORM_TEX(v.uv,_BaseMap),q.z);
    return o;
}
float FieldHairDepthFrag(HairDepthVaryings i) : SV_Target
{
    Coverage(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uvDepth.xy).a);
    clip(min(i.uvDepth.z,1-i.uvDepth.z));
    return i.uvDepth.z;
}
FieldVaryings FieldInkVert(FieldInput v)
{
    FieldVaryings o = FieldVert(v);
    if (_EyeReadBit > 0)
    {
        // 只为这次叠色调整深度测试，保持原屏幕轮廓及真实深度缓冲不变。
        // 用有限距离限制眼前的遮挡物，远处角色不会跨过近处角色的头发展示眉毛。
        float3 dir = GetWorldSpaceNormalizeViewDir(o.positionWS);
        float maxGap = _InkReach * _EyeWindow.x;
        float gap = min(maxGap, max(0., -TransformWorldToView(o.positionWS).z-_ProjectionParams.y-.001));
        float4 closer = TransformWorldToHClip(o.positionWS + dir*gap);
        o.positionCS.z = closer.z * (o.positionCS.w / max(1e-5,closer.w));
        return o;
    }
    float3 n = TransformWorldToViewDir(o.normalWS);
    float2 xy = n.xy * rsqrt(max(.04,dot(n.xy,n.xy)));
    float size = _InkWidth * saturate(abs(UNITY_MATRIX_P._m11)*.42/max(.01,o.positionCS.w));
    o.positionCS.xy += xy * float2(_ScaledScreenParams.y/_ScaledScreenParams.x,1.) * (size/540) * o.positionCS.w;
    if (_InkWidth < .001) o.positionCS = float4(2,2,2,1);
    return o;
}
// 用眉睫自身的顶点定位，眉尾不再取决于前面那束头发的透明通道或发片数量。
half4 FieldOccludedInk(FieldVaryings i, half3 pigment)
{
    float3 f = SafeNormalize(_HeadForward.xyz);
    float3 u = SafeNormalize(_HeadUp.xyz);
    float3 r = SafeNormalize(cross(f,u));
    float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
    float3 rel = i.positionWS - _EyesWS.xyz;
    float side = dot(rel,r);
    float2 xy = float2(abs(side)-_EyeWindow.x,dot(rel,u))/max(_EyeWindow.yz,1e-5);
    float forward = dot(v,f);
    float turn = smoothstep(_SideLimit,min(1.,_SideLimit+.39),forward);
    // 背向镜头的远眼提前退去，鼻侧、面中与额头不进窗口。
    float farEye = smoothstep(.40,.89,-dot(r,v)*sign(side));
    float width = 1-smoothstep(_LashReach-.28,_LashReach+.10,abs(xy.x));
    float height = smoothstep(-.84,-.46,xy.y)*(1-smoothstep(_BrowTop-.21,_BrowTop+.11,xy.y));
    float gate = width*height*smoothstep(.14,.39,abs(side)/max(_EyeWindow.x,1e-5));
    // 高度只决定可见窗口。独立眉 UV 岛在闭眼、挑眉时仍能标识同一条眉线。
    float brow = smoothstep(.50,.68,xy.y);
    if (all(_BrowUVRect.zw > _BrowUVRect.xy))
        brow = all(i.uv >= _BrowUVRect.xy) && all(i.uv <= _BrowUVRect.zw) ? 1. : 0.;
    float upper = smoothstep(.04,.44,xy.y)*(1-smoothstep(.49,.94,xy.x));
    float amount = lerp(_LashReveal*(1+.55*upper),_BrowReveal,brow) * turn * (1-farEye) * gate;
    clip(amount-.001);
    // 与现有发色在相机颜色缓冲中混合。保留眉睫贴图颜色及场景主光的明暗。
    Light key = GetMainLight();
    half3 light = key.color*key.distanceAttenuation + _Ambient*max(0,SampleSH(f));
    return half4(MixFog(pigment*light,i.fogVertexLight.x),saturate(amount));
}

half4 FieldInkFrag(FieldVaryings i) : SV_Target
{
    half4 c = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
    Coverage(c.a);
    if (_EyeReadBit > 0) return FieldOccludedInk(i,c.rgb*_BaseColor.rgb);
    half3 ink = c.rgb * _BaseColor.rgb * (_Part == 2 ? half3(.17,.095,.09) : half3(.27,.21,.26));
    return half4(MixFog(ink,i.fogVertexLight.x),1);
}
half4 FieldDepth(FieldVaryings i) : SV_Target
{
    clip(.5 - _Contact);
    half a = Coverage(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).a);
    clip(a - .5h);
    return 0;
}

half3 SurfaceNormal(half3 N, half3 T, half3 B, half2 rg)
{
    half2 xy = (rg * 2 - 1) * _NormalStrength;
    return SafeNormalize(T * xy.x + B * xy.y + N * sqrt(saturate(1-dot(xy,xy))));
}
half4 FieldDepthNormals(FieldVaryings i, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
{
    FieldDepth(i);
    half3 N = normalize(i.normalWS) * IS_FRONT_VFACE(facing,1,-1);
    half3 T = normalize(i.tangentWS.xyz);
    if (_Part <= 1 || _Part == 3)
        N = SurfaceNormal(N,T,cross(N,T)*i.tangentWS.w,SAMPLE_TEXTURE2D(_DetailMap,sampler_DetailMap,i.uv).rg);
    #if defined(_GBUFFER_NORMALS_OCT)
        return half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(N)*.5+.5)), 0);
    #else
        return half4(N,0);
    #endif
}
#endif