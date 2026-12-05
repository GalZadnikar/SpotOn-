// Watercolor skin: everything solid that is not the blob (board, tiles, pumps). Unlit paint in world space:
// mottled pigment, tone clusters drifting like clouds (the same as on the blob, see WatercolorWash.shader),
// soft shading from the surface's tilt only, and on the board's top (_Sky) big pale clouds and a few sparkles.
Shader "ExpandPuzzle/Watercolor Solid"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _NoiseScale ("Noise scale (per cell)", Range(0.05, 1)) = 0.22
        _Mottle ("Pigment mottling", Range(0, 1)) = 0.3
        _CloudSpeed ("Clouds: drift speed", Range(0, 6)) = 2.6
        _CloudDark ("Clouds: deep tone clusters", Range(0, 1)) = 0.3
        _CloudLight ("Clouds: light tone clusters", Range(0, 1)) = 0.2
        _HueSpread ("Clouds: hue shift (radians, keep small)", Range(0, 0.5)) = 0.05
        _SoftShade ("Shade on sides", Range(0, 1)) = 0.2
        _Sky ("Sky: pale clouds (board top = 1)", Range(0, 1)) = 0
        _SkyCloud ("Sky: cloud colour", Color) = (1, 0.99, 0.98, 1)
        _SkyBlush ("Sky: blush colour", Color) = (0.95, 0.84, 0.97, 1)
        _Sparkle ("Sky: sparkles", Range(0, 2)) = 0.5
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Paint"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_WatercolorNoise);  SAMPLER(sampler_WatercolorNoise);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _SkyCloud;
                half4 _SkyBlush;
                half _NoiseScale, _Mottle, _CloudSpeed, _CloudDark, _CloudLight, _HueSpread, _SoftShade, _Sky, _Sparkle;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half3 HueTurn(half3 c, half angle)
            {
                half s, co;
                sincos(angle, s, co);
                half3 k = half3(0.57735, 0.57735, 0.57735);
                return c * co + cross(k, c) * s + k * dot(k, c) * (1.0 - co);
            }

            float3 Hash3(float2 p)
            {
                float3 q = float3(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)), dot(p, float2(419.2, 371.9)));
                return frac(sin(q) * 43758.5453);
            }

            half Sparkles(float2 p, float density, float2 drift)
            {
                p = p * density + drift * _Time.y;
                float2 id = floor(p);
                float2 f = p - id;
                float3 h = Hash3(id);
                float2 c = 0.2 + 0.6 * h.xy;
                float size = lerp(0.03, 0.14, h.z * h.z);
                half dotv = smoothstep(size, 0.0, length(f - c));
                half twinkle = 0.5 + 0.5 * sin(_Time.y * (0.8 + 2.0 * h.x) + h.y * 40.0);
                return dotv * twinkle * step(0.7, h.z + h.x * 0.5);
            }

            half4 frag(Varyings i) : SV_Target
            {
                // Sides borrow the pattern of the top, slid along by their height.
                float2 p = i.positionWS.xz + i.positionWS.y * float2(0.37, 0.61);
                float2 nuv = p * _NoiseScale;
                half4 n1 = SAMPLE_TEXTURE2D(_WatercolorNoise, sampler_WatercolorNoise, nuv);
                half4 n2 = SAMPLE_TEXTURE2D(_WatercolorNoise, sampler_WatercolorNoise, nuv * 2.7 + 0.37);

                half3 col = _BaseColor.rgb;
                col *= 1.0 + ((n1.g - 0.5) + (n2.r - 0.5) * 0.5) * _Mottle;

                float t = _Time.y * _CloudSpeed;
                half c1 = SAMPLE_TEXTURE2D(_WatercolorNoise, sampler_WatercolorNoise, nuv * 0.7 + t * float2(0.013, 0.007) + (n1.gr - 0.5) * 0.12).r;
                half c2 = SAMPLE_TEXTURE2D(_WatercolorNoise, sampler_WatercolorNoise, nuv * 1.25 + 0.61 + t * float2(-0.009, 0.012)).g;
                half pile = c1 * 0.55 + c2 * 0.45;
                col = max(HueTurn(col, (c1 - c2) * 1.5 * _HueSpread), 0.0);
                col *= 1.0 - _CloudDark * (1.0 - 0.85 * _Sky) * smoothstep(0.5, 0.85, pile);   // the sky keeps clear of grey patches
                col = lerp(col, col * 1.2 + 0.06, _CloudLight * smoothstep(0.46, 0.22, pile));

                // Sky: big pale clouds and a blush drifting over the board's top, far slower and larger than the pigment.
                if (_Sky > 0.001)
                {
                    half s1 = SAMPLE_TEXTURE2D(_WatercolorNoise, sampler_WatercolorNoise, p * 0.031 + t * float2(0.0021, 0.0012)).r;
                    half s2 = SAMPLE_TEXTURE2D(_WatercolorNoise, sampler_WatercolorNoise, p * 0.067 + 0.43 + t * float2(-0.0017, 0.0026)).g;
                    half wisp = SAMPLE_TEXTURE2D(_WatercolorNoise, sampler_WatercolorNoise, p * 0.19 + t * float2(0.004, -0.002)).b;
                    col = lerp(col, _SkyBlush.rgb, smoothstep(0.62, 0.25, s2) * 0.5 * _Sky);
                    half cloud = smoothstep(0.42, 0.8, s1 * 0.55 + s2 * 0.25 + wisp * 0.2);
                    col = lerp(col, _SkyCloud.rgb, cloud * 0.7 * _Sky);
                    half sp = Sparkles(p, 0.9, float2(0.03, 0.02)) + 0.6 * Sparkles(p + 3.7, 2.1, float2(-0.03, 0.04));
                    col += sp * _Sparkle * _Sky * half3(1.0, 0.98, 0.9);
                }

                // Soft light from above and a little from the front, so round things keep their volume.
                half lit = dot(normalize(i.normalWS), half3(-0.26, 0.86, -0.43)) * 0.5 + 0.5;
                col *= 1.0 - _SoftShade * 1.6 * (1.0 - lit);
                col *= 0.96 + 0.08 * n2.a;
                return half4(saturate(col), 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
