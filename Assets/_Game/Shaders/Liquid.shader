// Standing liquid, such as a poison pool: see-through, with slow ripples from the ground's water normal map,
// lit by the same low light as the floor, flashing where a ripple tips toward it and paling toward grazing.
Shader "Shadow Strike/Liquid"
{
    Properties
    {
        [MainColor] _BaseColor("Colour", Color) = (0.36, 0.78, 0.16, 0.62)
        _ReliefMap("Water normals (ba)", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_ReliefMap); SAMPLER(sampler_ReliefMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            float _GroundShift;

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 at : TEXCOORD0; float3 view : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 at = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(at);
                o.at = at.xz + float2(0, _GroundShift);
                o.view = _WorldSpaceCameraPos - at;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 view = normalize(i.view);
                // 2.4 and 3 m fit into 120 m, see GroundPattern.
                half2 ripple = SAMPLE_TEXTURE2D(_ReliefMap, sampler_ReliefMap, i.at / 2.4 + _Time.y * float2(0.03, 0.021)).ba
                    + SAMPLE_TEXTURE2D(_ReliefMap, sampler_ReliefMap, i.at.yx / 3 - _Time.y * float2(0.026, 0.037)).ba - 1;
                half2 slope = ripple * 2.2;
                half3 n = normalize(half3(slope.x, 1, slope.y));
                half3 low = half3(-0.619, 0.646, 0.446);
                half shade = 0.45 + 0.55 * saturate(dot(n, low)) / low.y;
                half3 h = normalize(half3(0.3, 0.55, 0.78) + view);
                half tipped = saturate(dot(n, h));
                half flash = pow(tipped, 200) * 0.8 + pow(tipped, 40) * 0.12;
                half grazing = 1 - saturate(dot(n, view));
                half3 colour = _BaseColor.rgb * shade + flash * half3(0.75, 1, 0.7) + grazing * grazing * 0.18;
                return half4(colour, saturate(_BaseColor.a + flash));
            }
            ENDHLSL
        }
    }
}
