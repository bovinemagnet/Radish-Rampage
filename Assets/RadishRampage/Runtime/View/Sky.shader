// The sky: a gradient, clouds that drift, and the country beyond the garden. In the greenhouse, all of it through glass.
Shader "Radish Rampage/Sky"
{
    Properties
    {
        [NoScaleOffset] _Country ("Hills, all the way round, from 6 degrees below the horizon to 22.5 above", 2D) = "black" {}
        [NoScaleOffset] _Clouds ("Clouds, half of the way round", 2D) = "black" {}
        _Drift ("How fast the clouds drift, in turns a second", Float) = 0.0006
        _Horizon ("Horizon", Color) = (0.8, 0.9, 0.9, 1)
        _Middle ("Middle", Color) = (0.5, 0.8, 0.9, 1)
        _Top ("Top", Color) = (0.3, 0.6, 0.9, 1)
        [Toggle(_GLASS)] _Glass ("Through glass", Float) = 0
        _Ribs ("Ribs between the panes", Color) = (0.8, 0.85, 0.95, 1)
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
            #pragma shader_feature_local_fragment _GLASS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Country);
            SAMPLER(sampler_Country);
            TEXTURE2D(_Clouds);
            SAMPLER(sampler_Clouds);

            CBUFFER_START(UnityPerMaterial)
                half4 _Horizon;
                half4 _Middle;
                half4 _Top;
                half4 _Ribs;
                float _Drift;
                float _Glass;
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

            // How much of a rib covers this place, for ribs this many apart, all measured in degrees.
            float Rib(float at, float apart, float wide)
            {
                float away = abs(at - round(at / apart) * apart);
                return 1.0 - smoothstep(wide - 0.045, wide + 0.045, away);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                // 0 at the horizon and 1 at 45 degrees up.
                float up = asin(clamp(direction.y, -1.0, 1.0)) * (4.0 / PI);
                half3 colour = lerp(_Horizon.rgb, _Middle.rgb, smoothstep(0.0, 0.4, up));
                colour = lerp(colour, _Top.rgb, smoothstep(0.3, 1.4, up));
                float turn = atan2(direction.x, direction.z) / TWO_PI;
                // Always the full-size pictures: the jump where the two ends meet would otherwise show as a line.
                half4 clouds = SAMPLE_TEXTURE2D_LOD(_Clouds, sampler_Clouds, float2((turn + _Time.y * _Drift) * 2.0, saturate(up)), 0);
                half4 country = SAMPLE_TEXTURE2D_LOD(_Country, sampler_Country, float2(turn, saturate((up * 45.0 + 6.0) / 28.5)), 0);
                colour = lerp(colour, clouds.rgb, clouds.a * step(up, 0.995));
                // Lower than that there is only haze.
                country.rgb = lerp(_Horizon.rgb, country.rgb, smoothstep(-0.13, -0.07, up));
                colour = lerp(colour, country.rgb, country.a * step(up, 0.495));
                #if defined(_GLASS)
                    float2 at = float2(turn * 360.0, up * 45.0);
                    float level = max(0.0, direction.y), flat = sqrt(1.0 - level * level);
                    // Some panes are cleaner than others.
                    float2 pane = floor(float2(at.x / 11.25, at.y / 15.0));
                    colour = lerp(colour, _Ribs.rgb, 0.13 * frac(sin(dot(pane, float2(12.99, 78.23))) * 437.6));
                    // The light catches one edge of each rib, and the other is in the shade.
                    float ribs = max(Rib(at.x, 45.0, 0.62 / flat), max(Rib(at.x, 11.25, 0.26 / flat), Rib(at.y, 15.0, 0.3) * step(7.0, at.y)));
                    float shade = max(Rib(at.x - 0.3 / flat, 45.0, 0.62 / flat), max(Rib(at.x - 0.13 / flat, 11.25, 0.26 / flat), Rib(at.y + 0.14, 15.0, 0.3) * step(7.0, at.y)));
                    colour = lerp(colour, _Ribs.rgb * 0.5, shade);
                    colour = lerp(colour, lerp(_Ribs.rgb, _Horizon.rgb, 0.25), ribs);
                #endif
                return half4(colour, 1.0);
            }
            ENDHLSL
        }
    }
}
