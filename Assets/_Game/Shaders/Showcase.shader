// A character seen close, in the main menu: its surface relief and shine are read from the model's own maps,
// under a warm key light, a cool fill and a coloured edge from behind. In play the simpler Character shader is used.
Shader "Shadow Strike/Showcase"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour", 2D) = "white" {}
        [Normal] _BumpMap("Relief", 2D) = "bump" {}
        _SurfaceMap("Roughness (G), metal (B)", 2D) = "white" {}
        _GlowMap("Glow mask", 2D) = "black" {}
        [HDR] _GlowColor("Glow", Color) = (0,0,0,0)
        [HDR] _RimColor("Edge", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_SurfaceMap); SAMPLER(sampler_SurfaceMap);
            TEXTURE2D(_GlowMap); SAMPLER(sampler_GlowMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _GlowColor, _RimColor;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half3 normalWS : TEXCOORD1; half4 tangentWS : TEXCOORD2; half3 viewWS : TEXCOORD3; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 at = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(at);
                o.uv = v.uv;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.tangentWS = half4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale());
                o.viewWS = GetWorldSpaceNormalizeViewDir(at);
                return o;
            }

            // One light on a surface of this colour, roughness and metalness.
            half3 Lit(half3 colour, half rough, half metal, half3 n, half3 view, half3 from, half3 light)
            {
                half3 middle = normalize(from + view);
                half facing = saturate(dot(n, from)), wrapped = saturate((dot(n, from) + 0.25) / 1.25);
                half power = exp2(9 * (1 - rough) + 2);
                half shine = pow(saturate(dot(n, middle)), power) * (power + 2) * 0.04 * facing * (1.2 - rough);
                half3 tint = lerp(half3(0.06, 0.06, 0.06), colour, metal);
                return (colour * (1 - metal * 0.65) * wrapped + tint * shine * 4) * light;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 normal = normalize(i.normalWS) * (front ? 1 : -1);
                half3 tangent = normalize(i.tangentWS.xyz);
                half3 bitangent = cross(normal, tangent) * i.tangentWS.w;
                half3 relief = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv));
                half3 n = normalize(tangent * relief.x + bitangent * relief.y + normal * relief.z);
                half3 view = normalize(i.viewWS);
                half3 colour = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half3 surface = SAMPLE_TEXTURE2D(_SurfaceMap, sampler_SurfaceMap, i.uv).rgb;
                half rough = clamp(surface.g, 0.12, 1), metal = surface.b;

                half3 result = colour * half3(0.16, 0.18, 0.26) * (n.y * 0.4 + 0.75);
                result += Lit(colour, rough, metal, n, view, normalize(half3(0.45, 0.62, -0.64)), half3(1.35, 1.24, 1.1));
                result += Lit(colour, rough, metal, n, view, normalize(half3(-0.8, 0.2, -0.45)), half3(0.28, 0.38, 0.62));
                result += Lit(colour, rough, metal, n, view, normalize(half3(-0.35, 0.5, 0.79)), half3(0.55, 0.7, 0.9));
                half edge = pow(1 - saturate(dot(normal, view)), 3);
                result += _RimColor.rgb * edge * 0.8 + _GlowColor.rgb * SAMPLE_TEXTURE2D(_GlowMap, sampler_GlowMap, i.uv).r;
                return half4(result, 1);
            }
            ENDHLSL
        }
    }
}
