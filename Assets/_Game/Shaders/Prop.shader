// Weapons, crates, vents and other pieces made in code. Colour comes from the vertices, so one material
// serves them all; a vertex's alpha is how strongly it glows.
Shader "Shadow Strike/Prop"
{
    Properties
    {
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Glow("Glow strength", Range(0, 6)) = 1.25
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
                half _Glow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 colour : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; half4 colour : COLOR; half3 normalWS : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.colour = v.colour;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                Light sun = GetMainLight();
                half lit = dot(n, sun.direction) * 0.5 + 0.5;
                half3 light = sun.color * (lit * lit) + half3(0.16, 0.18, 0.25);
                half3 colour = i.colour.rgb * _BaseColor.rgb;
                half3 result = lerp(colour * light, i.colour.rgb * _Glow, i.colour.a) + _EmissionColor.rgb;
                return half4(result, 1);
            }
            ENDHLSL
        }
    }
}
