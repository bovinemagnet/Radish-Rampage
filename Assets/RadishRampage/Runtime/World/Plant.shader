// Whatever grows or stands about: the shared palette, a breeze, and blades that take the colour of the lawn they grow from.
// Across a mesh's picture coordinates the first says which colour. The second is 0.5 for what stands still, up to 1 for what
// sways the most, and 2 for a blade of grass, where the first says how far up it is.
Shader "Radish Rampage/Plant"
{
    Properties
    {
        [MainTexture] [NoScaleOffset] _BaseMap("Palette", 2D) = "white" {}
        [NoScaleOffset] _Lawn("Lawn", 2D) = "white" {}
        _LawnSize("Metres that one picture of it covers", Float) = 32
        _Tip("Tips of the blades", Color) = (1.2, 1.2, 1.1, 1)
        _Deep("Colour of the shade", Color) = (0.5, 0.5, 0.7, 1)
        _Breeze("How far it sways, in metres", Float) = 0.14
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Daylight.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Lawn); SAMPLER(sampler_Lawn);

            CBUFFER_START(UnityPerMaterial)
                half4 _Tip;
                half4 _Deep;
                float _LawnSize;
                float _Breeze;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 colour : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half3 shade : TEXCOORD3;
                half4 land : TEXCOORD4;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 world = TransformObjectToWorld(input.position.xyz);
                float3 root = TransformObjectToWorld(float3(0, 0, 0));
                half3 normal = TransformObjectToWorldNormal(input.normal);
                bool blade = input.uv.y > 1.5;

                // Gusts wander over the garden, and everything in one sways together, a little out of step.
                half give = blade ? input.uv.x * input.uv.x : saturate(input.uv.y * 2 - 1);
                float2 gust = sin(root.xz * float2(0.16, 0.13) + _Time.y * float2(1.3, 1.1)) + 0.45 * sin(world.xz * 0.9 + _Time.y * float2(3.1, 2.7));
                world.xz += gust * (_Breeze * give);

                half4 land = LandAt(root.xz);
                if (blade)
                {
                    half3 lawn = SAMPLE_TEXTURE2D_LOD(_Lawn, sampler_Lawn, root.xz / _LawnSize, 1).rgb * Patchy(land.a);
                    output.colour = lawn * lerp(half3(0.80, 0.86, 0.84), _Tip.rgb, input.uv.x);
                    // As light as the ground it grows from, or it would look stuck on.
                    normal = normalize(TransformObjectToWorldDir(float3(0, 1, 0)));
                }
                else output.colour = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, float2(input.uv.x, 0.5), 0).rgb;

                output.positionCS = TransformWorldToHClip(world);
                output.world = world;
                output.normal = normal;
                output.shade = SampleSH(normal);
                output.land = land;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target0
            {
                half facing = dot(normalize(input.normal), _MainLightPosition.xyz);
                half3 colour = Lit(input.colour, facing, min(input.land.r, SunAt(input.world)), input.shade, input.land.g, _Deep.rgb);
                return half4(BlendDistanceFog(colour, input.positionCS), 1);
            }
            ENDHLSL
        }
    }
}
