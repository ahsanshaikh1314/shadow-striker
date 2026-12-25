// The floor: paving, gravel and packed earth in patches. The picture (Tools/Ground) is read by place in the world,
// not by object, so it runs on through doorways and from room to room without a seam. Where two surfaces meet, the
// lower one fills the joints of the higher first, as real gravel would.
Shader "Shadow Strike/Ground"
{
    Properties
    {
        [MainTexture] _BaseMap("Surfaces and noise", 2D) = "white" {}
        _Stone("Paving", Color) = (0.2, 0.25, 0.4, 1)
        _Gravel("Gravel", Color) = (0.25, 0.28, 0.35, 1)
        _Earth("Earth", Color) = (0.12, 0.2, 0.22, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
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
                half4 _Stone, _Gravel, _Earth;
            CBUFFER_END
            float _GroundShift; // how far endless mode has moved the world back, so that the pattern stays put

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 at : TEXCOORD0; half top : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 at = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(at);
                o.at = at.xz + float2(0, _GroundShift);
                o.top = v.normalOS.y > 0.5 ? 1 : 0.35;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // The sizes, 8, 15 and 24 m, fit into 120 m together: see GroundPattern.
                half3 surface = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.at / 8).rgb * 1.7;
                half first = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.at / 15).a;
                half second = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.at.yx / 24 + 0.37).a;
                half gravel = smoothstep(0.52, 0.64, first + (0.75 - surface.r) * 0.35);
                half earth = smoothstep(0.6, 0.74, second + (0.8 - lerp(surface.r, surface.g, gravel)) * 0.3);
                half3 colour = lerp(lerp(_Stone.rgb * surface.r, _Gravel.rgb * surface.g * 1.3, gravel), _Earth.rgb * surface.b, earth);
                // Broad drifts of light and dark keep a wide floor from looking like one sheet.
                colour *= 0.82 + 0.36 * lerp(second, first, 0.35);
                return half4(colour * GetMainLight().color * i.top * 0.72, 1);
            }
            ENDHLSL
        }
    }
}
