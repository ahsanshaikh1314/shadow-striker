// A figure that is not quite there: see-through, faint in the middle and bright round its edges, so that the
// shape of the body still reads.
Shader "Shadow Strike/Decoy"
{
    Properties
    {
        [MainColor] _BaseColor("Colour", Color) = (0.55, 0.78, 1, 0.3)
        _Rim("Edge light", Range(0, 3)) = 1.3
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On // so that the far side of the body does not show through the near one
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Rim;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; float3 view : TEXCOORD1; float height : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 at = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(at);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.view = _WorldSpaceCameraPos - at;
                o.height = at.y;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half edge = 1 - saturate(dot(normalize(i.normalWS), normalize(i.view)));
                edge *= edge;
                half band = 0.85 + 0.15 * sin(i.height * 26 - _Time.y * 7); // a slow shimmer climbing it
                half3 colour = _BaseColor.rgb * (1 + edge * _Rim);
                return half4(colour, saturate((_BaseColor.a + edge * 0.6) * band));
            }
            ENDHLSL
        }
    }
}
