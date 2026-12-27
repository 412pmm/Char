Shader "Char/Field Character"
{
    Properties
    {
        [Enum(Char.Rendering.FieldSurfaceKind)] _Part("Surface",Float)=0
        [MainTexture] _BaseMap("Base RGB + authored A",2D)="white"{}
        [MainColor] _BaseColor("Tint",Color)=(1,1,1,1)
        [NoScaleOffset] _DetailMap("Linear RG normal / HN",2D)="gray"{}
        [NoScaleOffset] _PackedMap("Linear metal, spec, AO, gloss / hair P",2D)="white"{}
        [NoScaleOffset] _FaceSDF("Linear SDF (R+G)/2",2D)="white"{}
        [NoScaleOffset] _FaceMask("Linear face mask (R cheek, B jaw, A nose)",2D)="black"{}
        [NoScaleOffset] _LipMask("Linear lip gloss (R)",2D)="black"{}
        [NoScaleOffset] _MatCap("Studio reflection",2D)="black"{}
        _NormalStrength("Normal strength",Range(0,2))=0.6
        _Metallic("Metallic scale",Range(0,1))=0
        _Gloss("Gloss scale",Range(0,1.3))=.6
        _Specular("Specular scale",Range(0,3))=.75
        _Occlusion("AO strength",Range(0,1))=.65
        _Reflection("Probe weight",Range(0,2))=.75
        _Studio("Matcap weight",Range(0,2))=.5
        _Sheen("Satin and hardware highlights",Range(0,2))=.5
        _Pearl("Pearlescent satin",Range(0,1))=0
        _Iridescence("Iridescent veil",Range(0,1))=0
        [Header(Lighting)]
        _ShadeColor("Shadow tint",Color)=(.68,.68,.8,1)
        _Threshold("Ramp center",Range(-1,1))=.04
        _Softness("Ramp softness",Range(.002,1))=.12
        _ReceiveShadow("Realtime shadows",Range(0,1))=.85
        _Ambient("Light probe strength",Range(0,2))=.85
        _Fill("Additional lights",Range(0,2))=.6
        _Rim("Rim light",Range(0,1))=.22
        _InkWidth("Outline width at 1080p",Range(0,3))=0
        _Contour("Contour tint",Range(0,1))=.26
        [Header(Head)]
        _UnderChin("Soft neck occlusion",Range(0,1))=0
        _SDFSmooth("SDF smooth B channel",Range(0,1))=0
        [Toggle] _Contact("Contact shadow mesh (mask R)",Float)=0
        _FaceDetail("Face mask influence",Range(0,1))=0
        _RootShade("Hair crown shading",Range(0,1))=0
        _RootProfile("Preserve packed hair roots",Range(0,1))=0
        _SDFBias("SDF offset",Range(-.5,.5))=0
        _SDFFeather("SDF feather",Range(.001,.2))=.033
        [Toggle] _FlipSDF("Reverse SDF side",Float)=0
        _Parallax("Iris depth",Range(0,.16))=.045
        _EyeLight("Iris sparkle",Range(0,3))=.86
        _BandWidth("Hair band width",Range(.01,.6))=.19
        _BandShift("Hair band shift",Range(-1,1))=.04
        _FringeFade("Bangs over iris (base transmission)",Range(0,1))=.12
        [Header(Strand lighting)]
        [NoScaleOffset] _StrandMap("Strand occlusion ST (R)",2D)="white"{}
        [NoScaleOffset] _TransmissionMap("Fringe exclusion (white blocks)",2D)="white"{}
        [NoScaleOffset] _HairRamp("Hair color ramp",2D)="white"{}
        [NoScaleOffset] _StrandLines("Fine hair lines (R)",2D)="black"{}
        _LineDensity("Hair line contrast",Range(0,1))=0
        _CrownBand("Bangs glint",Range(0,1))=0
        [NoScaleOffset] _FacialMap("Face detail ST (RG)",2D)="white"{}
        _FaceAccent("Nose contour and lip mask",Range(0,1))=0
        _StrandDetail("Strand shading",Range(0,1))=0
        _HairRampWeight("Hair ramp weight",Range(0,1))=0
        _HairBackTint("Backlit hair tint",Color)=(1,1,1,1)
        _HairHighlight("Hair highlight tint",Color)=(1,1,1,1)
        [NoScaleOffset] _SpecMask("Matcap mask (A x 2)",2D)="white"{}
        _SphereGain("Secondary reflection",Range(0,2))=0
        [Header(Local hair shadows)]
        _HairShadowColor("Hair cast tint",Color)=(.62,.65,.74,1)
        _HairShadowStrength("Local hair shadow",Range(0,1))=0
        _HairBias("Hair depth bias in mm",Range(0,6))=1.5
        _HairSoftness("Hair filter radius in mm",Range(.1,3))=.68
        _ContactRange("Contact R low high (zero keeps R)",Vector)=(0,0,0,0)
        [HideInInspector] _HairDepthMap("Local hair depth",2D)="white"{}
        [Header(Fringe shadow on face)]
        _FringeCast("Fringe contact strength",Range(0,1))=0
        _FringeOffsetMM("Fringe offset in mm",Range(0,8))=3
        _FringePenumbra("Fringe edge softness",Range(0,1))=.55
        _FringeCastTint("Fringe contact tint",Color)=(.75,.60,.57,1)
        [HideInInspector] _FringeDepthMap("Fringe depth",2D)="white"{}
        [Header(Blush)]
        [NoScaleOffset] _BlushMap("Blush RGBA",2D)="black"{}
        _BlushUV("Blush UV scale XY offset ZW",Vector)=(1,1,0,0)
        _BlushTint("Blush tint",Color)=(1,1,1,1)
        _Blush("Manual blush",Range(0,1))=0
        _BlushGain("Blush gain",Range(0,2))=1
        [HideInInspector] _ExpressionBlush("Animated blush",Float)=0

        [Header(Fringe and brows)]
        _BrowUVRect("Brow UV min XY max ZW (zero uses height)",Vector)=(0,0,0,0)
        _BrowReveal("Brow under bangs",Range(0,1))=.36
        _LashReveal("Eyeliner under bangs",Range(0,1))=.14
        _BrowTop("Brow reach in eye radii",Range(.6,2))=1.28
        _LashReach("Outer lash reach in eye radii",Range(.5,1.8))=1.16
        [HideInInspector] _HairWriteBit("Hair stencil write bit", Float)=0
        [HideInInspector] _EyeReadBit("Eye stencil read bit", Float)=0
        [HideInInspector] _InkCull("Shell cull", Float)=1
        _InkReach("Max hair gap in half eye spacings",Range(.1,2.5))=1.62
        [HideInInspector] _InkOffset("Shell bias", Float)=1
        _SideLimit("Face angle cutoff (cos)",Range(0,.95))=.42
        [Header(Coverage)]
        [Toggle] _UseAlpha("Use base alpha",Float)=0
        _Cutoff("Clip threshold",Range(0,1))=0
        _Opacity("Opacity",Range(0,1))=1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float)=0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend("Source blend",Float)=1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Destination blend",Float)=0
        [Toggle] _ZWrite("Depth write",Float)=1
        [HideInInspector] _HeadForward("Head forward",Vector)=(0,0,-1,0)
        [HideInInspector] _HeadUp("Head up",Vector)=(0,1,0,0)
        [HideInInspector] _EyesWS("Eye center",Vector)=(0,1.508,-.057,0)
        [HideInInspector] _EyeWindow("Half spacing, radius XY, scale",Vector)=(.035,.034,.029,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]
        HLSLINCLUDE
        #pragma target 3.5
        #include "FieldSurface.hlsl"
        ENDHLSL
        // URP 的默认无光照通道先画背面外壳，再由 UniversalForwardOnly 覆盖内部。
        Pass
        {
            Name "FieldOutline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            // 常规材质沿用反壳。眉睫材质切换到原位遮挡测试，并只消耗一次对应的头发标记。
            Cull [_InkCull]
            ZTest LEqual
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            Offset [_InkOffset], [_InkOffset]
            Stencil
            {
                Ref [_EyeReadBit]
                ReadMask [_EyeReadBit]
                WriteMask [_EyeReadBit]
                Comp Equal
                Pass Zero
            }
            HLSLPROGRAM
            #pragma vertex FieldInkVert
            #pragma fragment FieldInkFrag
            #pragma multi_compile_fog
            ENDHLSL
        }
        Pass
        {
            Name "FieldForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend [_SrcBlend] [_DstBlend], One OneMinusSrcAlpha
            ZWrite [_ZWrite]
            Stencil
            {
                Ref [_HairWriteBit]
                WriteMask [_HairWriteBit]
                Comp Always
                Pass Replace
            }
            HLSLPROGRAM
            #pragma vertex FieldVert
            #pragma fragment FieldFrag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog
            #include "FieldLighting.hlsl"
            ENDHLSL
        }
        // 由 FieldHairShadow 对指定头发子网格显式调用，URP 常规遍历不会重复绘制。
        Pass
        {
            Name "FieldHairDepth"
            Tags { "LightMode"="FieldHairDepth" }
            Cull Off ZWrite Off ZTest Always
            Blend One One
            BlendOp Min
            ColorMask R
            HLSLPROGRAM
            #pragma vertex FieldHairDepthVert
            #pragma fragment FieldHairDepthFrag
            ENDHLSL
        }
        // 独立于 URP 的全场景深度，既保留发尖轮廓，也不会采进其他角色。
        Pass
        {
            Name "FieldFringeDepth"
            Tags { "LightMode"="FieldFringeDepth" }
            Cull Off ZWrite Off ZTest Always
            Blend One One
            BlendOp Min
            ColorMask R
            HLSLPROGRAM
            #pragma vertex FieldFringeDepthVert
            #pragma fragment FieldHairDepthFrag
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex FieldShadowVert
            #pragma fragment FieldDepth
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex FieldVert
            #pragma fragment FieldDepth
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex FieldVert
            #pragma fragment FieldDepthNormals
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            ENDHLSL
        }
    }
}