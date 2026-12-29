// A wall of light with waves that rise. Bright at the edges, so its shape stays clear.
Shader "RTS/MagicWall"
{
    Properties
    {
        [HDR] _BaseColor("Color", Color) = (1, 0.2, 0.15, 0.7)
        _Speed("Speed of the waves", Float) = 0.35
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Speed;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.uv = uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float time = _Time.y * _Speed;

                // Lines that rise and bend a little.
                float bend = sin(uv.x * 9.0 + time * 4.0) * 0.05
                    + sin(uv.x * 23.0 - time * 7.0) * 0.02;
                float waves = sin((uv.y + bend - time) * 26.0) * 0.5 + 0.5;
                waves *= waves * waves;

                float2 toEdge = min(uv, 1.0 - uv);
                float edge = 1.0 - saturate(min(toEdge.x, toEdge.y) * 9.0);

                half strength = 0.6 + 0.4 * waves + 0.4 * edge * edge;
                return half4(
                    _BaseColor.rgb * (0.7 + strength),
                    saturate(_BaseColor.a * strength)
                );
            }
            ENDHLSL
        }
    }
}
