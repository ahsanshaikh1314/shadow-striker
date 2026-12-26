// Where a blow is about to land: a light wash with a clear edge, so that the ground, and other warnings, still show.
Shader "Shadow Strike/Warning"
{
    Properties
    {
        [MainColor] _BaseColor("Colour", Color) = (1, 0.15, 0.12, 0.45)
        _Rim("Edge strength", Range(0, 1)) = 0.85
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Rim;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; half across : TEXCOORD0; };

            Varyings vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.across = uv.x; // 0 and 1 at the edges, see AttackTelegraph
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half out_ = abs(i.across * 2 - 1), width = max(fwidth(out_) * 2.2, 0.03);
                half rim = smoothstep(1 - width * 1.6, 1 - width * 0.6, out_), beat = 0.85 + 0.15 * sin(_Time.y * 11);
                return half4(_BaseColor.rgb * (1 + rim * 0.5), saturate(_BaseColor.a * (0.4 + 0.22 * out_ * out_) * beat + rim * _Rim));
            }
            ENDHLSL
        }
    }
}
