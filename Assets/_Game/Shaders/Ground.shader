// The floor: paving, gravel and packed earth in patches. The pictures (Tools/Ground) are read by place in the world,
// not by object, so they run on through doorways and from room to room without a seam. Where two surfaces meet, the
// lower one fills the joints of the higher first, as real gravel would.
// Each surface has a normal map, lit by a low light so that stones stand proud and grit has grain. The joints are
// read a little further along the line of sight, so they sink as the camera passes. Water gathers where the noise
// says, joints first, with the stone tops standing out at its rim, and lies flat with a slow ripple.
// The player's "floor shine" setting adds what glints: stone, and the sky and light on water.
Shader "Shadow Strike/Ground"
{
    Properties
    {
        [MainTexture] _BaseMap("Surfaces and noise", 2D) = "white" {}
        _NormalMap("Paving (rg) and gravel (ba) normals", 2D) = "gray" {}
        _ReliefMap("Earth (rg) and water (ba) normals", 2D) = "gray" {}
        _Stone("Paving", Color) = (0.2, 0.25, 0.4, 1)
        _Gravel("Gravel", Color) = (0.25, 0.28, 0.35, 1)
        _Earth("Earth", Color) = (0.12, 0.2, 0.22, 1)
        _Relief("How rough", Range(0, 2)) = 1.2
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
            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
            TEXTURE2D(_ReliefMap); SAMPLER(sampler_ReliefMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _Stone, _Gravel, _Earth;
                half _Relief;
            CBUFFER_END
            float _GroundShift; // how far endless mode has moved the world back, so that the pattern stays put
            float _GroundShine; // the player's setting

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 at : TEXCOORD0; half top : TEXCOORD1; float3 view : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 at = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(at);
                o.at = at.xz + float2(0, _GroundShift);
                o.view = _WorldSpaceCameraPos - at;
                o.top = v.normalOS.y > 0.5 ? 1 : 0.35;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // The sizes, 4, 5, 8, 12, 15 and 24 m, fit into 120 m together: see GroundPattern.
                half3 view = normalize(i.view);
                half flatTop = step(0.5, i.top);
                half3 surface = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.at / 8).rgb * 1.7;
                half first = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.at / 15).a;
                half second = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.at.yx / 24 + 0.37).a;
                half gravel = smoothstep(0.52, 0.64, first + (0.75 - surface.r) * 0.35);
                half earth = smoothstep(0.6, 0.74, second + (0.8 - lerp(surface.r, surface.g, gravel)) * 0.3);

                // How light a spot is says how high it is: joints are dark and low, faces light and high. What is low
                // lies a few centimetres under the floor, and is seen that much further along the line of sight.
                half down = saturate(1 - lerp(lerp(surface.r, surface.g, gravel), surface.b, earth));
                float2 at = i.at - view.xz / max(view.y, 0.35) * (down * 0.05 * flatTop);
                surface = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, at / 8).rgb * 1.7;
                half height = lerp(lerp(surface.r, surface.g, gravel), surface.b, earth);

                half3 colour = lerp(lerp(_Stone.rgb * surface.r, _Gravel.rgb * surface.g * 1.3, gravel), _Earth.rgb * surface.b, earth);
                // Broad drifts of light and dark keep a wide floor from looking like one sheet.
                colour *= 0.82 + 0.36 * lerp(second, first, 0.35);

                half4 leans = SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, at / 8) * 2 - 1;
                half2 dirt = SAMPLE_TEXTURE2D(_ReliefMap, sampler_ReliefMap, at / 8).rg * 2 - 1;
                half2 slope = lerp(lerp(leans.rg, leans.ba, gravel), dirt, earth) * _Relief;

                // Water: two sets of ripples crossing one another, slowly.
                half level = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.at / 12 + 0.61).a;
                half pool = smoothstep(0.55, 0.75, level) * (1 - earth) * flatTop;
                half wet = smoothstep(-0.06, 0.06, pool * 1.45 - 0.25 - height) * step(0.001, pool);
                half2 ripple = SAMPLE_TEXTURE2D(_ReliefMap, sampler_ReliefMap, i.at / 4 + _Time.y * float2(0.021, 0.013)).ba
                    + SAMPLE_TEXTURE2D(_ReliefMap, sampler_ReliefMap, i.at.yx / 5 - _Time.y * float2(0.017, 0.023)).ba - 1;
                slope = lerp(slope, ripple * 1.5, wet);
                half3 n = half3(slope.x, sqrt(max(0.2, 1 - dot(slope, slope))), slope.y);
                n = normalize(n);

                // A low light from the north-west: level ground comes out as bright as it is painted.
                half3 low = half3(-0.619, 0.646, 0.446);
                half shade = 0.3 + 0.7 * saturate(dot(n, low)) / low.y;
                colour *= lerp(1, min(shade, 1.55), flatTop * (1 - wet)); // water takes no shade, only glints
                colour *= lerp(1, 0.82 + 0.18 * saturate(height * 1.5 - 0.3), flatTop * (1 - wet)); // the joints hold shadow

                colour *= 1 - 0.18 * smoothstep(0, 0.5, pool); // damp round the water,
                colour *= 1 - 0.5 * wet;                       // and dark under it

                half3 sun = GetMainLight().color;
                half3 glint = 0;
                if (_GroundShine > 0.5 && i.top > 0.5)
                {
                    // The glint's light stands ahead of the camera: the sun is behind it and would never flash back.
                    half3 h = normalize(half3(0.24, 0.74, 0.63) + view);
                    half gloss = lerp(lerp(0.035, 0.012, gravel), 0, earth) * (1 - wet);
                    half shine = pow(saturate(dot(n, h)), lerp(28, 14, gravel)) * gloss;
                    // Water flashes only where a ripple tips it just so: its light stands lower than the stones'.
                    half3 low_h = normalize(half3(0.3, 0.55, 0.78) + view);
                    half tipped = saturate(dot(n, low_h));
                    shine += (pow(tipped, 260) * 0.3 + pow(tipped, 48) * 0.05) * wet; // sharp flashes over a soft sheen
                    glint = shine * half3(0.55, 0.68, 0.9) * sun;
                    // And it mirrors a little sky, more the flatter it is looked along.
                    half grazing = 1 - saturate(dot(n, view));
                    glint += half3(0.05, 0.08, 0.15) * (0.08 + grazing * grazing) * wet * sun;
                    glint += half3(0.05, 0.07, 0.11) * (wet * (1 - wet) * 4) * sun; // the bright lip where water meets stone
                }
                return half4(colour * sun * i.top * 0.72 + glint, 1);
            }
            ENDHLSL
        }
    }
}
