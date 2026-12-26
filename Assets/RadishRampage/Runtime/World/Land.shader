// The ground and its walls: lit like Unity's Simple Lit without the shine, and shaded by the land itself from one small
// picture of the whole garden. It opens a hole wherever the ground comes between the camera and Radish.
Shader "Radish Rampage/Land"
{
    Properties
    {
        [MainTexture] _BaseMap("Picture", 2D) = "white" {}
        [MainColor] _BaseColor("Colour", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _Detail("Close up, grey is no change", 2D) = "grey" {}
        _DetailSize("Metres that one close-up picture covers", Float) = 5
        _DetailStrength("How much it shows", Range(0, 1)) = 0.5
        _Worn("Where it is worn", Color) = (0.6, 0.45, 0.3, 1)
        _Deep("Colour of the shade", Color) = (0.5, 0.5, 0.7, 1)
        _Mound("Ground that slopes, and how much of it shows", Color) = (0, 0, 0, 0)
        _Cap("On top of the rocks, and how much of it shows", Color) = (0, 0, 0, 0)
        [Toggle(_WALL)] _Wall("Is a wall", Float) = 0
        [NoScaleOffset] _Foot("For a wall: the ground it stands on", 2D) = "white" {}
        _FootWorn("Where that is worn, and how far the ground creeps up the wall", Color) = (0, 0, 0, 0)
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
            #pragma target 2.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            // Only while there is a hole. A phone draws ground that may have holes in it more slowly, all over.
            #pragma multi_compile_fragment _ _SEE_THROUGH
            #pragma shader_feature_local _WALL
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Daylight.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Detail); SAMPLER(sampler_Detail);
            TEXTURE2D(_Foot);
            // Where Radish's feet are, and how wide the hole is across her, in metres. No width, no hole.
            float4 _Radish;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _Worn;
                half4 _Deep;
                half4 _Mound;
                half4 _Cap;
                half4 _FootWorn;
                float _DetailSize;
                half _DetailStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                float4 place : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 place : TEXCOORD1;
                float3 world : TEXCOORD2;
                half3 normal : TEXCOORD3;
                half3 shade : TEXCOORD4;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.position.xyz);
                output.positionCS = TransformWorldToHClip(world);
                output.uv = input.uv;
                output.place = input.place;
                output.world = world;
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.shade = SampleSH(output.normal);
            #ifdef _WALL
                // The shade is a little lighter from one side, or a cliff that looks away from the sun would be flat.
                output.shade *= 1.0 + 0.32 * dot(output.normal.xz, normalize(half2(-_MainLightPosition.z, _MainLightPosition.x)));
            #endif
                return output;
            }

            // 0 where the ground is solid, and 1 where it has gone.
            half Gone(float3 place)
            {
                const float middle = 0.7;
                float3 eye = GetCameraPositionWS();
                float3 feet = _Radish.xyz - eye, from = place - eye;
                float far = max(length(feet.xz), 0.01);
                float along = dot(from.xz, feet.xz) / far;
                // Where a line from the camera through this place goes by her, on an upright plane that she
                // stands in. That keeps the hole the same size on the screen, however near the camera the wall is.
                float3 past = from * (far / max(along, 0.01)) - feet;
                half near = saturate((_Radish.w - distance(past, float3(0, middle, 0))) * 1.5);
                // The ground she stands on stays, from just in front of her, and so does everything behind her.
                const float front = 0.45;
                half above = saturate((from.y * (far - front) / max(along, 0.01) - feet.y) * 5.0);
                return along < far - 0.2 ? near * above : 0;
            }

            // Bare where paws have worn it, in patches with ragged edges.
            half Worn(half4 land, half detail)
            {
                return smoothstep(0.52, 0.60, land.b + (detail - 0.5) * 0.7);
            }

            half4 Fragment(Varyings input) : SV_Target0
            {
                // Fine dots, because a see-through wall would have to be drawn after everything else.
            #ifdef _SEE_THROUGH
                clip(InterleavedGradientNoise(input.positionCS.xy, 0) - Gone(input.world));
            #endif
                half3 colour = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                half sunny = 1, open;
                half3 shade = input.shade;
                half3 normal = normalize(input.normal);

            #ifdef _WALL
                half detail = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, input.uv * 8.0 / _DetailSize).r;
                // Damp under the turf, dim at the foot.
                half below = smoothstep(0.15, 0.95, input.place.x + (detail - 0.5) * 0.9);
                colour *= lerp(_Worn.rgb, half3(1, 1, 1), below);
                open = lerp(0.55, 1.0, saturate(input.place.y * 0.45 + 0.05));
                // The ground creeps up its foot, so that nobody sees where one stops and the other begins.
                half4 land = LandAt(input.world.xz);
                half creep = _FootWorn.a * (1.0 - smoothstep(0.3, 0.7, input.place.y + (land.b - 0.5) * 0.9 + (detail - 0.5) * 0.3));
                half3 foot = SAMPLE_TEXTURE2D(_Foot, sampler_BaseMap, input.world.xz / 32.0).rgb * Patchy(land.a);
                colour = lerp(colour, lerp(foot, _FootWorn.rgb, Worn(land, detail)), creep);
                open = lerp(open, land.g, creep);
                sunny = lerp(1.0, land.r, creep);
            #else
                half detail = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, input.uv * 32.0 / _DetailSize).r;
                half4 land = LandAt(input.place.xy);
                sunny = land.r;
                open = land.g;
                colour *= Patchy(land.a);
                colour = lerp(colour, _Worn.rgb, Worn(land, detail));
                // Nobody lays slabs on a slope, so what slopes is a heap of something else.
                // Its edge is as sharp as the dots on the screen allow, or a very shallow one would be a smear.
                float over = input.place.w - 0.024 + (land.b - 0.5) * 0.02;
                half heap = _Mound.a * saturate(over / max(fwidth(over) * 1.5, 0.0004) + 0.5);
                colour = lerp(colour, _Mound.rgb * Patchy(land.a) * (0.65 + 0.7 * detail), heap);
                colour = lerp(colour, _Cap.rgb, _Cap.a * input.place.z);
            #endif
                colour *= 1.0 + (detail - 0.5) * 2.0 * _DetailStrength;

                half facing = dot(normal, _MainLightPosition.xyz);
            #ifdef _WALL
                // Single facets of a cliff in the shade would otherwise catch the sun, and look like scratches.
                facing *= smoothstep(0.08, 0.4, facing);
                // Where the ground creeps up it, it is lit like the ground, or single facets would show through.
                half3 ground = half3(input.place.z, sqrt(saturate(1 - dot(input.place.zw, input.place.zw))), input.place.w);
                facing = lerp(facing, dot(ground, _MainLightPosition.xyz), creep);
                shade = lerp(shade, SampleSH(ground), creep);
            #endif
                colour = Lit(colour, facing, min(sunny, SunAt(input.world)), shade, open, _Deep.rgb);
                return half4(BlendDistanceFog(colour, input.positionCS), 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Simple Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Simple Lit/DepthNormals"
    }
}
