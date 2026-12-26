// What a boss is painted with: Unity's Simple Lit, like the crowd round him, and the same hole that a wall has where he
// stands in front of Radish.
Shader "Radish Rampage/Boss"
{
    Properties
    {
        [MainTexture] _BaseMap("Picture", 2D) = "white" {}
        [MainColor] _BaseColor("Colour", Color) = (1, 1, 1, 1)
        // Unity's own code below asks for these.
        [HideInInspector] _SpecColor("Shine", Color) = (0, 0, 0, 1)
        [HideInInspector] _EmissionColor("Glow", Color) = (0, 0, 0, 1)
        [HideInInspector] _Cutoff("How much of him has gone. See FollowCamera.Fade", Float) = 0
        [HideInInspector] _Blend("Blend", Float) = 0
        [HideInInspector] _Cull("Which sides are left out", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "SimpleLit" "IgnoreProjector" = "True" }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex LitPassVertexSimple
            #pragma fragment Fragment
            #pragma multi_compile_fragment _ _SEE_THROUGH
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #define BUMP_SCALE_NOT_SUPPORTED 1
            #include "Packages/com.unity.render-pipelines.universal/Shaders/SimpleLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/SimpleLitForwardPass.hlsl"
            #include "../World/Hole.hlsl"

            half4 Fragment(Varyings input) : SV_Target0
            {
                // Right through him when she is nearly inside him, or the far side of his dark edge would show behind her.
                float4x4 him = GetObjectToWorldMatrix();
                CutHole(input.positionCS.xy, input.positionWS, him._m03_m13_m23, 0.8 * length(him._m02_m12_m22), _Cutoff);
                half4 colour;
                LitPassFragmentSimple(input, colour);
                return colour;
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Simple Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Simple Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Simple Lit/DepthNormals"
    }
}
