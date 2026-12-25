// Walls, crates and gates. The colour is one cell of a zone's palette (its alpha makes it glow); what it is made of
// comes from a second picture (Tools/Ground/walls.py), read by place in the world: masonry for walls, boards for
// crates and painted posts. Dirt and moss climb from the ground, water has run down from the caps.
Shader "Shadow Strike/Room"
{
    Properties
    {
        [MainTexture] _BaseMap("Palette", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [NoScaleOffset] _Surface("Masonry, boards, dirt, noise", 2D) = "gray" {}
        _Grime("Dirt and moss", Color) = (0.1, 0.14, 0.12, 1)
        _Glow("Glow strength", Range(0, 6)) = 1.9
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
            TEXTURE2D(_Surface); SAMPLER(sampler_Surface);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor, _Grime;
                half _Glow;
            CBUFFER_END
            float _GroundShift; // see GroundPattern: every size here must fit into 120 m

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;       // palette, then the surface in metres
                half4 normalWS : TEXCOORD1;  // and the height above the floor
                half2 made : TEXCOORD2;      // how much masonry, how much wood
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 at = TransformObjectToWorld(v.positionOS.xyz);
                half3 n = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(at);
                o.normalWS = half4(n, at.y);
                at.z += _GroundShift;
                half3 size = abs(n);
                o.uv.zw = size.y > 0.6 ? at.xz : size.x > size.z ? at.zy : at.xy;
                o.uv.xy = v.uv;
                // Cells of the palette, named in StageKit: 1 boards of a wall, 5 trims, 6 ledges; 2 crates, 10 their bands, 4 gates.
                int2 cell = int2(v.uv * 4);
                int index = cell.x + cell.y * 4;
                o.made.x = index == 1 || index == 5 || index == 6 ? 1 : 0;
                o.made.y = index == 2 || index == 10 ? 1 : index == 4 ? 0.45 : 0;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 cell = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy);
                half4 surface = SAMPLE_TEXTURE2D(_Surface, sampler_Surface, i.uv.zw / 4);
                half broad = SAMPLE_TEXTURE2D(_Surface, sampler_Surface, i.uv.zw * float2(1.0 / 15, 1.0 / 30) + 0.31).a;
                half3 n = normalize(i.normalWS.xyz);
                half up = saturate(n.y), height = i.normalWS.w;

                half relief = lerp(1, surface.r * 1.9 + 0.12, i.made.x) * lerp(1, surface.g * 1.9 + 0.1, i.made.y);
                half3 colour = cell.rgb * relief;
                // Dirt gathers low on a wall and, thinner, on top of it; elsewhere it runs down in broad stains.
                half dirt = smoothstep(0.5, 0.78, surface.b + lerp(0.38 - height * 0.62, -0.02, up));
                colour = lerp(colour, _Grime.rgb * (0.45 + surface.r * 1.2), dirt * i.made.x * 0.85);
                colour *= lerp(1, 0.7 + 0.62 * broad, max(i.made.x, i.made.y * 0.6));

                Light sun = GetMainLight();
                half lit = dot(n, sun.direction) * 0.5 + 0.5;
                half3 light = sun.color * (lit * lit * 0.85) + half3(0.16, 0.18, 0.25);
                half foot = lerp(saturate(height * 0.75 + 0.45), 1, up);
                half3 result = lerp(colour * light * foot, cell.rgb * _Glow, cell.a) * _BaseColor.rgb;
                return half4(result, 1);
            }
            ENDHLSL
        }
    }
}
