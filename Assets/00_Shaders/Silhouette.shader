// Draws a unit in one color, only where something else is in front of it.
Shader "RTS/Silhouette"
{
    Properties
    {
        _SilhouetteColor("Color", Color) = (0.15, 0.5, 1, 0.6)
        // Otherwise feet that stand in the grass or on a road would show.
        _Distance("Meters behind something", Float) = 0.7
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            // Before other see-through things, and after all masks.
            "Queue" = "Transparent-400"
        }

        Pass
        {
            ZWrite Off
            ZTest Greater
            Blend SrcAlpha OneMinusSrcAlpha

            // Every pixel once, also when units stand behind each other.
            Stencil
            {
                Ref 1
                ReadMask 1
                WriteMask 1
                Comp NotEqual
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _SilhouetteColor;
                float _Distance;
            CBUFFER_END

            float4 vert(float3 positionOS : POSITION) : SV_POSITION
            {
                float3 positionVS = TransformWorldToView(
                    TransformObjectToWorld(positionOS)
                );
                float4 positionCS = TransformWViewToHClip(positionVS);

                // The same spot on the screen, but as deep as if it were closer.
                positionVS -= normalize(positionVS) * _Distance;
                float4 closer = TransformWViewToHClip(positionVS);
                positionCS.z = closer.z / closer.w * positionCS.w;

                return positionCS;
            }

            half4 frag() : SV_Target
            {
                return _SilhouetteColor;
            }
            ENDHLSL
        }
    }
}
