// Fighters: soft light so that dark armour still reads from above, a coloured edge that says whose side
// they are on, parts that glow, and a flash when hurt (_EmissionColor, set from code).
Shader "Shadow Strike/Character"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _GlowMap("Glow mask", 2D) = "black" {}
        [HDR] _GlowColor("Glow", Color) = (0,0,0,0)
        [HDR] _RimColor("Edge", Color) = (0,0,0,0)
        _RimPower("Edge sharpness", Range(0.5, 8)) = 3
        [HDR] _EmissionColor("Flash", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off // the statues were cut free of their swords, which leaves a few open edges

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_GlowMap); SAMPLER(sampler_GlowMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor, _GlowColor, _RimColor, _EmissionColor;
                half _RimPower;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half3 normalWS : TEXCOORD1; half3 viewWS : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 at = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(at);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetWorldSpaceNormalizeViewDir(at);
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 n = normalize(i.normalWS) * (front ? 1 : -1);
                half3 view = normalize(i.viewWS);
                half3 colour = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                half glow = SAMPLE_TEXTURE2D(_GlowMap, sampler_GlowMap, i.uv).r;
                Light sun = GetMainLight();
                half lit = dot(n, sun.direction) * 0.5 + 0.5;
                half3 light = sun.color * (lit * lit) + half3(0.20, 0.22, 0.30) * (n.y * 0.35 + 0.65);
                half sheen = pow(saturate(dot(n, normalize(sun.direction + view))), 24) * 0.35;
                half edge = pow(1 - saturate(dot(n, view)), _RimPower);
                half3 result = colour * light + sheen * sun.color * (colour + 0.08) + _RimColor.rgb * edge + _GlowColor.rgb * glow + _EmissionColor.rgb;
                return half4(result, 1);
            }
            ENDHLSL
        }
    }
}
