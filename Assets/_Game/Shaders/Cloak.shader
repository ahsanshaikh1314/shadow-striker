// The player while nothing can see it: clear as glass, with a bright edge and bands of light that climb it.
Shader "Shadow Strike/Cloak"
{
    Properties
    {
        [MainColor] _BaseColor("Body", Color) = (0.2, 0.8, 0.85, 0.12)
        [HDR] _EdgeColor("Edge", Color) = (0.3, 1.9, 1.8, 1)
        _EdgePower("Edge sharpness", Range(0.5, 6)) = 1.8
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _EdgeColor;
            half _EdgePower;
        CBUFFER_END
        ENDHLSL

        // Depth first, so that an arm behind the body does not show through it.
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ColorMask 0
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; float3 at : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.at = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.at);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half edge = pow(1 - saturate(dot(normalize(i.normalWS), GetWorldSpaceNormalizeViewDir(i.at))), _EdgePower);
                half band = smoothstep(0.82, 1, sin(i.at.y * 14 - _Time.y * 5) * 0.5 + 0.5) * 0.3;
                half shine = saturate(edge + band);
                return half4(lerp(_BaseColor.rgb, _EdgeColor.rgb, shine), saturate(_BaseColor.a + shine * _EdgeColor.a));
            }
            ENDHLSL
        }
    }
}
