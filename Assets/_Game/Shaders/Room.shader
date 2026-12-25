// Floors, walls, crates and gates. The colour is one cell of a zone's palette; a cell's alpha makes it glow.
// Walls darken toward the floor, which seats them without any real shadow.
Shader "Shadow Strike/Room"
{
    Properties
    {
        [MainTexture] _BaseMap("Palette", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Glow("Glow strength", Range(0, 6)) = 1.3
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

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Glow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half3 normalWS : TEXCOORD1; half height : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 at = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(at);
                o.uv = v.uv;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.height = at.y;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 cell = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 n = normalize(i.normalWS);
                Light sun = GetMainLight();
                half lit = dot(n, sun.direction) * 0.5 + 0.5;
                half3 light = sun.color * (lit * lit * 0.85) + half3(0.16, 0.18, 0.25);
                half foot = lerp(saturate(i.height * 0.75 + 0.45), 1, saturate(n.y));
                half3 result = lerp(cell.rgb * light * foot, cell.rgb * _Glow, cell.a) * _BaseColor.rgb;
                return half4(result, 1);
            }
            ENDHLSL
        }
    }
}
