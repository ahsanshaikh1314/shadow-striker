// A window: clear in the middle, a touch brighter toward the top, with two slanting streaks of reflected light.
// Only one face is drawn and nothing else shares its plane, so it cannot flicker.
Shader "Shadow Strike/Glass"
{
    Properties
    {
        [MainColor] _BaseColor("Tint", Color) = (0.45, 0.82, 1, 0.14)
        _Streak("Streak", Color) = (0.85, 0.97, 1, 0.3)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-8" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _Streak;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 at : TEXCOORD0; };

            Varyings vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.at = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.at);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half slant = frac((i.at.x + i.at.z) * 0.42 + i.at.y * 0.55);
                half streak = smoothstep(0.02, 0.0, abs(slant - 0.2) - 0.055) + 0.6 * smoothstep(0.02, 0.0, abs(slant - 0.36) - 0.018);
                half high = saturate(i.at.y / 1.5);
                half4 colour = lerp(_BaseColor, _Streak, saturate(streak));
                colour.a += high * high * 0.09;
                return colour;
            }
            ENDHLSL
        }
    }
}
