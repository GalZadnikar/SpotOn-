// Mono skin: black and white patterns instead of colours. A face that points up carries the pattern
// (checker, solid ink, stripes, solid paper or dots); everything else is ink, which gives every piece
// its dark sides and, through the rounded top edge, its outline. Unlit.
Shader "ExpandPuzzle/Mono Pattern"
{
    Properties
    {
        _BaseColor ("Colour (not used: the game tints every material)", Color) = (1, 1, 1, 1)
        _Ink ("Ink", Color) = (0.106, 0.106, 0.122, 1)
        _Paper ("Paper", Color) = (1, 1, 1, 1)
        _Pattern ("Pattern: 0 checker, 1 ink, 2 stripes, 3 paper, 4 dots", Float) = 0
        _Squares ("Squares per cell", Float) = 4
        _TopMin ("Pattern on faces pointing up more than", Range(0, 1)) = 0.92
        _Anchor ("0 = pattern fixed to the mesh, 1 = fixed to the object's place in the world", Range(0, 1)) = 0
        _SideShade ("Sides: how much darker than the ink", Range(0, 1)) = 0.45
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Pattern"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _Ink;
                half4 _Paper;
                half _Pattern, _Squares, _TopMin, _Anchor, _SideShade;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 cell : TEXCOORD0; half3 normalWS : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                float3 origin = TransformObjectToWorld(float3(0, 0, 0));
                o.cell = lerp(v.positionOS.xz, positionWS.xz - origin.xz, _Anchor);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // Cells are centred on whole numbers, so half a cell is added before the squares are counted.
                float2 p = (i.cell + 0.5) * _Squares;
                float2 w = max(fwidth(p), 0.0001);
                half ink;
                if (_Pattern < 0.5)
                {
                    // Checker: the two square waves multiply; soft across one pixel.
                    float2 q = (abs(frac(p * 0.5) - 0.5) - 0.25) / (w * 0.5);
                    half cx = saturate(q.x + 0.5), cy = saturate(q.y + 0.5);
                    ink = cx * cy + (1.0 - cx) * (1.0 - cy);
                }
                else if (_Pattern < 1.5) ink = 1.0;
                else if (_Pattern < 2.5)
                {
                    // Diagonal stripes, as wide as two thirds of a checker square.
                    float d = (p.x + p.y) * 0.75;
                    float wd = max(fwidth(d), 0.0001);
                    ink = saturate((abs(frac(d * 0.5) - 0.5) - 0.25) / (wd * 0.5) + 0.5);
                }
                else if (_Pattern < 3.5) ink = 0.0;
                else
                {
                    float2 f = frac(p * 0.75) - 0.5;
                    float r = length(f);
                    ink = saturate((0.27 - r) / max(fwidth(r), 0.0001) + 0.5);
                }

                half3 inkTop = _Ink.rgb + (_Pattern > 0.5 && _Pattern < 1.5 ? 0.055 : 0.0);   // solid ink: the top a touch lighter than its sides
                half3 top = lerp(_Paper.rgb, inkTop, ink);
                half3 side = _Ink.rgb * (1.0 - _SideShade);
                half ny = normalize(i.normalWS).y;
                half up = smoothstep(_TopMin - 0.03, _TopMin + 0.03, ny);
                return half4(lerp(side, top, up), 1.0);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    FallBack Off
}
