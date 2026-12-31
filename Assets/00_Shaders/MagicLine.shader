// Two threads of light that wind around each other, with sparks that run along
// them. A new color comes in from the start of the line.
Shader "RTS/MagicLine"
{
    Properties
    {
        [HDR] _BaseColor("Color", Color) = (1, 0.1, 0.05, 1)
        _Speed("Speed of the sparks, in meters per second", Float) = 12
        // Set by GateCrystal.cs.
        [HideInInspector] [HDR] _OldColor("Color that is still there", Color) = (1, 0.1, 0.05, 1)
        [HideInInspector] _Front("How far the new color is", Range(0, 1)) = 1
        [HideInInspector] _Length("Length in meters", Float) = 60
        [HideInInspector] _Strength("Strength", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            // After the fog of war, so it also shows the way in the dark.
            "Queue" = "Transparent+150"
        }

        Pass
        {
            // Half covers what is behind it, half adds light to it, so it shows
            // on bright grass and in the dark.
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _OldColor;
                float _Speed;
                float _Front;
                float _Length;
                half _Strength;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                // It sways a little, but not at the ends.
                float3 world = TransformObjectToWorld(positionOS);
                float free = sin(saturate(uv.x) * PI);
                world.y += sin(_Time.y * 1.4 + uv.x * _Length * 0.18) * 0.35 * free;

                Varyings output;
                output.positionCS = TransformWorldToHClip(world);
                output.uv = uv;
                return output;
            }

            half thread(float distance)
            {
                return exp(-distance * distance * 300.0);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float along = input.uv.x * _Length;
                float across = input.uv.y - 0.5;

                float bend = sin(along * 0.8 - _Time.y * 2.5) * 0.24;
                half threads = max(thread(across - bend), thread(across + bend));
                half glow = exp(-across * across * 24.0) * 0.28;

                // Every spark has a tail behind it.
                float spark = frac((along - _Time.y * _Speed) / 9.0);
                spark *= spark;
                spark *= spark * spark;
                half core = exp(-across * across * 90.0) * spark;

                // Where the new color meets the old one.
                float toFront = along - _Front * _Length;
                half3 color = lerp(_BaseColor.rgb, _OldColor.rgb, smoothstep(-0.5, 0.5, toFront));
                half burst = exp(-toFront * toFront * 0.3 - across * across * 14.0)
                    * step(_Front, 0.999);

                half edge = saturate(1.0 - abs(across) * 2.0);
                half strength = saturate(threads + glow + core + burst) * _Strength;
                strength *= smoothstep(0.0, 0.3, edge);
                half white = saturate(threads * 0.3 + core * 0.8 + burst);

                return half4(
                    lerp(color, 1.0, white * 0.5) * strength,
                    strength * 0.85
                );
            }
            ENDHLSL
        }
    }
}
