// Darkens every pixel on the screen by how well we see that spot on the map.
Shader "RTS/FogOfWar"
{
    Properties
    {
        _Color("Color", Color) = (0.03, 0.04, 0.06, 1)
        // Set by FogOfWar.cs.
        [HideInInspector] _FogTexture("Darkness", 2D) = "black" {}
        [HideInInspector] _FogArea("Area", Vector) = (0, 0, 0, 0)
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
                float2 fogUV = (world.xz - _FogArea.xy) * _FogArea.z;
                half darkness = SAMPLE_TEXTURE2D(_FogTexture, sampler_FogTexture, fogUV).a;

                return half4(_Color.rgb, darkness);
            }
            ENDHLSL
        }
    }
}
