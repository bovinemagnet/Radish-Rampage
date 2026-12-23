// The sky: a gradient, with hills and clouds from a picture that goes round it twice.
Shader "Radish Rampage/Sky"
{
    Properties
    {
        [NoScaleOffset] _Band ("Hills and clouds", 2D) = "black" {}
        _Horizon ("Horizon", Color) = (0.8, 0.9, 0.9, 1)
        _Middle ("Middle", Color) = (0.5, 0.8, 0.9, 1)
        _Top ("Top", Color) = (0.3, 0.6, 0.9, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Band);
            SAMPLER(sampler_Band);

            CBUFFER_START(UnityPerMaterial)
                half4 _Horizon;
                half4 _Middle;
                half4 _Top;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = TransformObjectToHClip(input.position.xyz);
                output.direction = input.position.xyz;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                // 0 at the horizon and 1 at 45 degrees up.
                float up = asin(clamp(direction.y, -1.0, 1.0)) * (4.0 / PI);
                half3 colour = lerp(_Horizon.rgb, _Middle.rgb, smoothstep(0.0, 0.4, up));
                colour = lerp(colour, _Top.rgb, smoothstep(0.3, 1.4, up));
                float round = atan2(direction.x, direction.z) / PI;
                // Always the full-size picture: the jump where the two ends meet would otherwise show as a line.
                half4 band = SAMPLE_TEXTURE2D_LOD(_Band, sampler_Band, float2(round, saturate(up)), 0);
                return half4(lerp(colour, band.rgb, band.a), 1.0);
            }
            ENDHLSL
        }
    }
}
