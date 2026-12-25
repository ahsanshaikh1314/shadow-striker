// What a guard sees, drawn on the ground: hardly more than a breath of colour by its feet, and a thin line where
// its sight ends. It fades away for guards too far off to matter (_Fade, set by VisionConeVisual).
Shader "Shadow Strike/Sight"
{
    Properties
    {
        [MainColor] _BaseColor("Colour", Color) = (1, 0.2, 0.2, 0.3)
        _Fade("Fade", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-5" }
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
                half _Fade;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; half reach : TEXCOORD0; };

            Varyings vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.reach = uv.y; // 0 at the guard, 1 as far as it can see; a wall in between keeps it below 1
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half near = 1 - i.reach;
                half wash = 0.1 + 0.42 * near * near, rim = smoothstep(0.978, 0.988, i.reach) * 0.75;
                return half4(_BaseColor.rgb, saturate(_BaseColor.a * (wash + rim)) * _Fade);
            }
            ENDHLSL
        }
    }
}
