// Forged weapons. Colour comes from the vertices, as for props, but a vertex's alpha is how polished it is:
// nothing is cord and wood, one is a mirror. There is no reflection probe to read on a phone, so the steel is
// given a room to reflect: a pale sky, a dark floor, a bright band between them and two lamps that pick out
// edges and ridges as the hand turns, and a band of light that slides along the blade (which lies along z).
// A part polished all the way is a cutting edge, and stays bright from any side.
Shader "Shadow Strike/Steel"
{
    Properties
    {
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [HDR] _EmissionColor("Flash", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _EmissionColor;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 colour : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; half4 colour : COLOR; half3 normalWS : TEXCOORD0; float3 view : TEXCOORD1; float along : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 at = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(at);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.view = _WorldSpaceCameraPos - at;
                o.colour = v.colour;
                o.along = v.positionOS.z;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                half3 v = normalize(i.view);
                Light sun = GetMainLight();
                half3 colour = i.colour.rgb * _BaseColor.rgb;

                half lit = dot(n, sun.direction) * 0.5 + 0.5;
                half3 soft = colour * (sun.color * (lit * lit) + half3(0.16, 0.18, 0.25));

                half3 r = reflect(-v, n);
                half band = saturate(1 - abs(r.y - 0.3) * 3);
                half3 room = lerp(half3(0.12, 0.12, 0.17), half3(0.9, 1.0, 1.2), smoothstep(-0.2, 0.8, r.y)) + half3(0.75, 0.72, 0.66) * (band * band);
                half glint = pow(saturate(dot(r, half3(-0.53, 0.65, -0.55))), 40) * 1.6 + pow(saturate(dot(r, half3(0.67, 0.55, 0.5))), 22) * 0.7;
                half edge = pow(1 - saturate(dot(n, v)), 4);
                half sheen = saturate(sin(i.along * 8 + dot(r, half3(4, 5, 3))));
                sheen *= sheen * sheen;
                half keen = step(0.99, i.colour.a);
                half3 mirror = colour * (room * (0.7 + 0.3 * sun.color) + glint + sheen * 0.7 + keen * 0.4) + glint * 0.25 + edge * 0.22;

                return half4(lerp(soft, mirror, i.colour.a) + _EmissionColor.rgb, 1);
            }
            ENDHLSL
        }
    }
}
