// For the bunnies that come with a picture of their own. Every triangle is lit as one flat face, as it is on Radish, who is
// cut out of facets, and their edges are as dark and as thick as hers.
Shader "Radish Rampage/Coat"
{
    Properties
    {
        [MainTexture] _BaseMap("Picture", 2D) = "white" {}
        [MainColor] _BaseColor("Colour", Color) = (1, 1, 1, 1)
        _Ink("Edges and eyes", Color) = (0.1, 0.12, 0.1, 1)
        _Edge("The picture's colour for the edge", Color) = (0.259, 0.165, 0.18, 1)
        _Thicker("Metres to add to the edge", Float) = 0.016
        // Unity's passes below ask for this. Without it they draw both sides, and the edge would shade the face.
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
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "../World/Daylight.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _Ink;
                half4 _Edge;
                float _Thicker;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.uv = input.uv;
                output.normal = TransformObjectToWorldNormal(input.normal);
                // The edge is a shell round the body, turned inside out, so its normals point at the body.
                half3 colour = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, input.uv, 0).rgb;
                output.world -= output.normal * (distance(colour, _Edge.rgb) < 0.02 ? _Thicker : 0);
                output.positionCS = TransformWorldToHClip(output.world);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target0
            {
                half3 colour = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                colour = lerp(_Ink.rgb, colour, smoothstep(0.02, 0.10, Luminance(colour)));
                // Which way this triangle looks. Which of its two sides that is, the model's own normal says.
                half3 normal = normalize(cross(ddx(input.world), ddy(input.world)));
                normal *= dot(normal, input.normal) < 0 ? -1 : 1;
                colour = Lit(colour, dot(normal, _MainLightPosition.xyz), SunAt(input.world), SampleSH(normal), 1, half3(1, 1, 1));
                return half4(BlendDistanceFog(colour, input.positionCS), 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Simple Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Simple Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Simple Lit/DepthNormals"
    }
}
