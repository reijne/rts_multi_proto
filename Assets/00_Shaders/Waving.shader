// Cloth in the wind, and the wings of birds. Every point moves along its normal,
// the more the further it is from where it is attached.
//
// The second uv has how much a point moves, and how many meters it is from where
// it is attached. The tangent points away from there.
Shader "RTS/Waving"
{
    Properties
    {
        [MainTexture] _BaseMap("Colors", 2D) = "white" {}
        _Height("How far it moves, in meters", Float) = 0.2
        _WavesPerMeter("Waves per meter", Float) = 0.35
        _Speed("Waves per second", Float) = 0.6
        [ToggleUI] _OneSide("Only to the front, because there is a wall behind it", Float) = 1
        [ToggleUI] _Wind("Every place has its own wind", Float) = 1
        _Phase("Where the wave starts", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float _Height;
            float _WavesPerMeter;
            float _Speed;
            float _OneSide;
            float _Wind;
            float _Phase;
        CBUFFER_END

        struct Attributes
        {
            float3 position : POSITION;
            float3 normal : NORMAL;
            float4 tangent : TANGENT;
            float2 uv : TEXCOORD0;
            float2 loose : TEXCOORD1;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 world : TEXCOORD0;
            half3 normal : TEXCOORD1;
            float2 uv : TEXCOORD2;
        };

        Varyings move(Attributes input)
        {
            float3 world = TransformObjectToWorld(input.position);
            float3 normal = TransformObjectToWorldNormal(input.normal);
            float3 away = TransformObjectToWorldDir(input.tangent.xyz);

            float3 place = TransformObjectToWorld(float3(0, 0, 0));
            float wind = _Wind * dot(place.xz, float2(1.7, 1.1));
            float gust = 1.0 - _Wind * (0.35 + 0.35 * sin(_Time.y * 0.7 + wind));

            float phase = TWO_PI * (_Time.y * _Speed - input.loose.y * _WavesPerMeter)
                + wind + _Phase;
            float height = _Height * gust * input.loose.x;
            float wave = sin(phase);
            world += normal * (height * lerp(wave, wave * 0.5 + 0.5, _OneSide));

            // The light has to follow the folds.
            float slope = -height * cos(phase) * TWO_PI * _WavesPerMeter
                * lerp(1.0, 0.5, _OneSide);

            Varyings output;
            output.world = world;
            output.positionCS = TransformWorldToHClip(world);
            output.normal = normalize(normal - away * slope);
            output.uv = input.uv;
            return output;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex move
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            half4 frag(Varyings input, bool isFront : SV_IsFrontFace) : SV_Target
            {
                half3 normal = normalize(input.normal) * (isFront ? 1.0 : -1.0);
                half3 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;

                Light sun = GetMainLight(
                    TransformWorldToShadowCoord(input.world),
                    input.world,
                    half4(1, 1, 1, 1)
                );
                half3 light = SampleSH(normal)
                    + sun.color * (saturate(dot(normal, sun.direction)) * sun.shadowAttenuation);
                return half4(color * light, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            Varyings vert(Attributes input)
            {
                Varyings output = move(input);
                output.positionCS = ApplyShadowClamping(TransformWorldToHClip(
                    ApplyShadowBias(output.world, output.normal, _LightDirection)
                ));
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex move
            #pragma fragment frag

            half4 frag(Varyings input) : SV_Target
            {
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma vertex move
            #pragma fragment frag

            half4 frag(Varyings input, bool isFront : SV_IsFrontFace) : SV_Target
            {
                return half4(normalize(input.normal) * (isFront ? 1.0 : -1.0), 0);
            }
            ENDHLSL
        }
    }
}
