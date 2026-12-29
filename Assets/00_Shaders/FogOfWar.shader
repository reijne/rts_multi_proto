// Darkens every pixel on the screen by how well we see that spot on the map.
Shader "RTS/FogOfWar"
{
    Properties
    {
        _Color("Color", Color) = (0.03, 0.04, 0.06, 1)
        // The sea around the map holds no secrets, so we always see it.
        _SeaDarkness("Darkness around the map", Range(0, 1)) = 0.1
        _SeaDistance("Meters until the sea is clear", Float) = 18
        _SeaHeight("Height of the sea", Float) = -3.5
        // Set by FogOfWar.cs.
        [HideInInspector] _FogTexture("Darkness", 2D) = "black" {}
        [HideInInspector] _FogArea("Area", Vector) = (0, 0, 0, 0)
        [HideInInspector] _MapArea("Map", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+100"
        }

        Pass
        {
            ZTest Always
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                // The corner of the area (x, z), and one divided by its size.
                float4 _FogArea;
                // The lowest and the highest corner of the map (x, z).
                float4 _MapArea;
                half _SeaDarkness;
                float _SeaDistance;
                float _SeaHeight;
            CBUFFER_END

            TEXTURE2D(_FogTexture);
            SAMPLER(sampler_FogTexture);

            struct Attributes
            {
                float3 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vert(Attributes input)
            {
                // The mesh already has the size of the screen.
                Varyings output;
                output.positionCS = float4(input.positionOS.xy, UNITY_NEAR_CLIP_VALUE, 1);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float depth = SampleSceneDepth(screenUV);
                #if !UNITY_REVERSED_Z
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif

                float3 world = ComputeWorldSpacePosition(screenUV, depth, UNITY_MATRIX_I_VP);

                // Water is not in the depth texture, only what lies below it.
                float3 view = world - _WorldSpaceCameraPos;
                if (world.y < _SeaHeight)
                    world -= view * ((world.y - _SeaHeight) / view.y);

                float2 fogUV = (world.xz - _FogArea.xy) * _FogArea.z;
                half darkness = SAMPLE_TEXTURE2D(_FogTexture, sampler_FogTexture, fogUV).a;

                float2 outside = max(
                    max(_MapArea.xy - world.xz, world.xz - _MapArea.zw),
                    0
                );
                half clear = smoothstep(0, _SeaDistance, length(outside));
                darkness = lerp(darkness, min(darkness, _SeaDarkness), clear);

                return half4(_Color.rgb, darkness);
            }
            ENDHLSL
        }
    }
}
