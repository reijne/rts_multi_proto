// A bar in one color above a unit or a building, without light and shadow.
Shader "RTS/HealthBar"
{
    Properties
    {
        _BarColor("Color", Color) = (0, 1, 0, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            // After the shapes of hidden units and the fog of war. A bar that is
            // drawn earlier counts as something in front of the units behind it.
            "Queue" = "Transparent+110"
        }

        Pass
        {
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            half4 _BarColor;

            struct Corner
            {
                float3 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 vert(Corner corner) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(corner);
                return TransformObjectToHClip(corner.positionOS);
            }

            half4 frag() : SV_Target
            {
                return _BarColor;
            }
            ENDHLSL
        }
    }
}
