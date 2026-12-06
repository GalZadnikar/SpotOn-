// Watercolor skin of the blob (Skins.Skin = Watercolor, BlobView.Watercolor.cs).
// A stack of flat quads: the top one is the paint, the ones under it (vertex colour r < 1) are its dimmed sides. _MainTex: rgb = the cells' colours run into each other, a = soft coverage
// (0.5 exactly on the outline). Noise frays the outline, mottles the pigment and warps the colours; on top a faint
// grid, drifting sparkles, a darker wash peeking out underneath and a white bloom round the edge (_Glow).
// The outline is alive: the fray is two noise layers sliding across each other plus a slow swell, so the edge ripples in place.
// Splashes: a few bold spots of the same colour family, some deep (crimson: #741B34), some rosy (#D1395D).
Shader "ExpandPuzzle/Watercolor Wash"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Colour (rgb) + coverage (a)", 2D) = "white" {}
        _Cells ("Size in cells (xy), first cell (zw)", Vector) = (1, 1, 0, 0)
        _NoiseScale ("Noise scale (per cell)", Range(0.05, 1)) = 0.22
        _Fray ("Edge fray", Range(0, 0.5)) = 0.1
        _FraySpeed ("Edge: how fast the fray ripples (0 = still)", Range(0, 8)) = 2.4
        _EdgeFloat ("Edge: slow swell in and out", Range(0, 0.4)) = 0.1
        _Soft ("Edge softness", Range(0.005, 0.3)) = 0.07
        _Warp ("Colour warp (cells)", Range(0, 0.6)) = 0.22
        _Mottle ("Pigment mottling", Range(0, 1)) = 0.5
        _CloudSpeed ("Clouds: drift speed", Range(0, 6)) = 2.6
        _CloudDark ("Clouds: deep tone clusters", Range(0, 1)) = 0.45
        _CloudLight ("Clouds: light tone clusters", Range(0, 1)) = 0.2
        _HueSpread ("Clouds: hue shift (radians, keep small)", Range(0, 0.5)) = 0.06
        _Splash ("Splashes: strength", Range(0, 1)) = 0.85
        _SplashSize ("Splashes: size (smaller number = bigger spots)", Range(0.2, 2)) = 0.55
        _SplashAmount ("Splashes: how much of the paint they cover", Range(0, 1)) = 0.36
        _SplashDeep ("Splashes: deep spot brightness", Range(0, 1)) = 0.26
        _SplashRosy ("Splashes: rosy spot brightness", Range(0, 1.5)) = 0.8
        _SplashHue ("Splashes: hue turn (radians; red goes towards pink)", Range(0, 0.6)) = 0.16
        _EdgeDark ("Pigment pooling at the edge", Range(0, 1)) = 0.22
        _Opacity ("Opacity", Range(0, 1)) = 0.94
        _Grid ("Grid lines", Range(0, 1)) = 0.15
        _GridWidth ("Grid line width (cells)", Range(0.005, 0.08)) = 0.02
        _Sparkle ("Sparkles", Range(0, 2)) = 0.8
        _ShadowOffset ("Under-wash offset (cells)", Vector) = (-0.06, -0.1, 0, 0)
        _ShadowAlpha ("Under-wash strength", Range(0, 1)) = 0
        _ShadowTint ("Under-wash tint", Color) = (0.62, 0.34, 0.46, 1)
        _SideTint ("Sides: tint", Color) = (0.62, 0.5, 0.56, 1)
        _SideFloor ("Sides: extra dimming at the floor", Range(0, 1)) = 0.25
        _Glow ("Glow", Range(0, 2)) = 0.25
        _GlowColor ("Glow colour", Color) = (1, 0.98, 0.9, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Wash"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha     // premultiplied, so the glow can be additive in the same pass
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);          SAMPLER(sampler_MainTex);
            TEXTURE2D(_WatercolorNoise);  SAMPLER(sampler_WatercolorNoise);

            CBUFFER_START(UnityPerMaterial)
                float4 _Cells;
                float4 _ShadowOffset;
                half4 _ShadowTint;
                half4 _GlowColor;
                half4 _SideTint;
                half _SideFloor;
                half _CloudSpeed, _CloudDark, _CloudLight, _HueSpread;
                half _FraySpeed, _EdgeFloat;
                half _Splash, _SplashSize, _SplashAmount, _SplashDeep, _SplashRosy, _SplashHue;
                half _NoiseScale, _Fray, _Soft, _Warp, _Mottle, _EdgeDark, _Opacity, _Grid, _GridWidth, _Sparkle, _ShadowAlpha, _Glow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half layer : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.layer = v.color.r;
                return o;
            }

            float3 Hash3(float2 p)
            {
                float3 q = float3(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)), dot(p, float2(419.2, 371.9)));
                return frac(sin(q) * 43758.5453);
            }

            // Turns a colour round the grey axis: red towards orange and yellow (+) or towards pink (-).
            half3 HueTurn(half3 c, half angle)
            {
                half s, co;
                sincos(angle, s, co);
                half3 k = half3(0.57735, 0.57735, 0.57735);
                return c * co + cross(k, c) * s + k * dot(k, c) * (1.0 - co);
            }

            // Soft dots, one in some of the squares of a grid that drifts slowly; each twinkles in its own time.
            half Sparkles(float2 p, float density, float2 drift)
            {
                p = p * density + drift * _Time.y;
                float2 id = floor(p);
                float2 f = p - id;
                float3 h = Hash3(id);
                float2 c = 0.2 + 0.6 * h.xy;
                float size = lerp(0.03, 0.16, h.z * h.z);
                half dotv = smoothstep(size, 0.0, length(f - c));
                half twinkle = 0.5 + 0.5 * sin(_Time.y * (0.8 + 2.0 * h.x) + h.y * 40.0);
                return dotv * twinkle * step(0.45, h.z + h.x * 0.5);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 cell = i.uv * _Cells.xy + _Cells.zw;          // in cells; whole numbers are the lines between cells
                float2 nuv = cell * _NoiseScale;
                half4 n1 = SAMPLE_TEXTURE2D(_WatercolorNoise, sampler_WatercolorNoise, nuv);
                half4 n2 = SAMPLE_TEXTURE2D(_WatercolorNoise, sampler_WatercolorNoise, nuv * 2.7 + 0.37);

                // r, g: big soft blotches; b: fibres; a: fine grain.
                float2 warp = (float2(n1.r, n1.g) - 0.5) * _Warp / _Cells.xy;
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + warp);
                // The fray moves: two fibre layers slide across each other in opposite directions, so the frayed edge
                // ripples in place instead of drifting off; a much bigger, slower layer lets whole stretches of the
                // outline swell and sink a little.
                float ft = _Time.y * _FraySpeed;
                half4 fa = SAMPLE_TEXTURE2D(_WatercolorNoise, sampler_WatercolorNoise, nuv * 2.7 + 0.37 + ft * float2(0.011, 0.006));
                half4 fb = SAMPLE_TEXTURE2D(_WatercolorNoise, sampler_WatercolorNoise, nuv * 2.3 + 0.81 - ft * float2(0.008, 0.012));
                half swell = SAMPLE_TEXTURE2D(_WatercolorNoise, sampler_WatercolorNoise, nuv * 1.1 + 0.19 + ft * float2(-0.0035, 0.0045)).g;
                half fray = ((fa.b - 0.5) * 0.75 + (fb.b - 0.5) * 0.75 + (n1.b - 0.5) * 0.3 + (fa.a - 0.5) * 0.35) * _Fray
                          + (swell - 0.5) * _EdgeFloat;

                half cov = c.a + fray;
                half alpha = smoothstep(0.5 - _Soft, 0.5 + _Soft, cov);

                // Pigment: lighter and darker patches, a little warmer or cooler, darker where it pooled at the edge.
                half3 col = c.rgb;
                half blot = (n1.g - 0.5) + (n2.r - 0.5) * 0.5;
                col *= 1.0 + blot * _Mottle;
                col += (n1.r - 0.5) * _Mottle * half3(0.22, 0.04, -0.2);
                // Clouds: two layers of big blotches drifting across each other, so clusters form, move and dissolve.
                // Where they pile up the pigment is deeper (red: maroon), where both are thin it is washed out (lighter).
                // The colour stays in its own family: the hue only turns a touch.
                float t = _Time.y * _CloudSpeed;
                half c1 = SAMPLE_TEXTURE2D(_WatercolorNoise, sampler_WatercolorNoise, nuv * 0.7 + t * float2(0.013, 0.007) + (n1.gr - 0.5) * 0.12).r;
                half c2 = SAMPLE_TEXTURE2D(_WatercolorNoise, sampler_WatercolorNoise, nuv * 1.25 + 0.61 + t * float2(-0.009, 0.012)).g;
                half pile = c1 * 0.55 + c2 * 0.45;
                col = max(HueTurn(col, (c1 - c2) * 1.5 * _HueSpread), 0.0);
                col *= 1.0 - _CloudDark * smoothstep(0.5, 0.85, pile);
                col = lerp(col, col * 1.2 + 0.06, _CloudLight * smoothstep(0.46, 0.22, pile));
                // Splashes: a few bold spots, still the same colour family. Deep ones (crimson -> #741B34) and rosy ones
                // (crimson -> #D1395D) each come from their own slow blotch layer; the fibre noise roughens their rims.
                float2 suv = nuv * _SplashSize;
                half rim = (n2.b - 0.5) * 0.1;
                half sDeep = SAMPLE_TEXTURE2D(_WatercolorNoise, sampler_WatercolorNoise, suv + 0.27 + t * float2(0.0022, -0.0016) + (n1.rg - 0.5) * 0.05).g + rim;
                half sRosy = SAMPLE_TEXTURE2D(_WatercolorNoise, sampler_WatercolorNoise, suv * 1.13 + 0.71 + t * float2(-0.0018, 0.0021) + (n1.gr - 0.5) * 0.05).r + rim;
                half edge = 1.0 - _SplashAmount;
                half3 turned = max(HueTurn(col, -_SplashHue), 0.0);
                col = lerp(col, turned * _SplashRosy, _Splash * 0.9 * smoothstep(edge + 0.03, edge + 0.11, sRosy));
                col = lerp(col, turned * _SplashDeep, _Splash * smoothstep(edge, edge + 0.07, sDeep));
                col *= 1.0 - _EdgeDark * (1.0 - smoothstep(0.5, 0.78, cov));
                col *= 0.94 + 0.12 * n2.a;
                col = saturate(col);

                // A layer under the paint: the same frayed paint, dimmed, and nothing drawn on it.
                if (i.layer < 0.999)
                {
                    half3 side = col * _SideTint.rgb * (1.0 - _SideFloor * (1.0 - i.layer));
                    return half4(side * alpha, alpha);
                }

                // Grid, only where there is paint.
                float2 g = 0.5 - abs(frac(cell) - 0.5);
                half grid = 1.0 - smoothstep(_GridWidth * 0.5, _GridWidth * 1.5, min(g.x, g.y));
                col = lerp(col, half3(1, 1, 1), grid * _Grid * smoothstep(0.55, 0.8, c.a));

                half sp = Sparkles(cell, 2.3, float2(0.05, 0.03)) + 0.6 * Sparkles(cell + 7.3, 5.1, float2(-0.04, 0.06));
                col += sp * _Sparkle * half3(1.0, 0.97, 0.85);

                alpha *= _Opacity;

                // A darker wash under the paint, a little to one side.
                half cs = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + warp - _ShadowOffset.xy / _Cells.xy).a + fray * 1.3;
                half sAlpha = smoothstep(0.5 - _Soft * 1.6, 0.5 + _Soft * 1.6, cs) * _ShadowAlpha;
                half3 sCol = c.rgb * _ShadowTint.rgb * (0.85 + 0.3 * n1.g);

                // Bloom: strongest just outside the outline, fading out over the soft part of the coverage.
                half halo = saturate((c.a - 0.22) * 3.6);
                halo = halo * halo * (1.0 - alpha * 0.93);
                half3 glow = _GlowColor.rgb * halo * _Glow;

                half3 rgb = sCol * sAlpha * (1.0 - alpha) + col * alpha + glow;
                half a = alpha + sAlpha * (1.0 - alpha);
                return half4(rgb, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
