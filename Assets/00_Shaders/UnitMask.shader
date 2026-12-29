// Marks the pixels where we can see a unit, so Silhouette.shader skips those.
Shader "RTS/UnitMask"
{
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            // The last of everything that is not see-through.
            "Queue" = "AlphaTest+50"
        }

        Pass
        {
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            ColorMask 0

            Stencil
            {
                Ref 1
                WriteMask 1
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 vert(float3 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS);
            }

            half4 frag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
