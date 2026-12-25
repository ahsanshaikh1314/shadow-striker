// What a guard sees, drawn on the ground: a light wash that thins with distance and a clear line where its sight
// ends. Light enough that the ground, and any attack warning, still shows through.
Shader "Shadow Strike/Sight"
{
    Properties
    {
        [MainColor] _BaseColor("Colour", Color) = (1, 0.2, 0.2, 0.3)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-5" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; half reach : TEXCOORD0; };

            Varyings vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.reach = uv.y; // 0 at the guard, 1 as far as it can see; a wall in between keeps it below 1
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half wash = lerp(0.62, 0.3, i.reach), rim = smoothstep(0.955, 0.975, i.reach) * 1.6;
                return half4(_BaseColor.rgb * (1 + rim * 0.3), saturate(_BaseColor.a * (wash + rim)));
            }
            ENDHLSL
        }
    }
}
