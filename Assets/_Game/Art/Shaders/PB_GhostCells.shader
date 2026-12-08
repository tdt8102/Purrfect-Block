Shader "PB/GhostCells"
{
    // One mesh of 64 quads. Vertex colour = tint (rgb) + opacity (a); UV1.x = style:
    // 0 none, 1 valid ghost (solid soft border), 2 invalid ghost (dashed border + cross), 3 near-complete line glow.
    Properties { }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-5" }
        Pass
        {
            Name "Ghost"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : TEXCOORD0; float2 uv : TEXCOORD1; half style : TEXCOORD2; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.color = i.color; o.uv = i.uv; o.style = i.uv1.x;
                return o;
            }

            float RoundBox(float2 p, float2 b, float r)
            {
                float2 q = abs(p) - b + r;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (i.style < 0.5h) discard;
                float2 p = i.uv - 0.5;
                float d = RoundBox(p, float2(0.46, 0.46), 0.16);
                float fillMask = 1.0 - smoothstep(-0.01, 0.01, d);
                float ring = 1.0 - smoothstep(0.0, 0.02, abs(d + 0.045) - 0.022);

                half alpha;
                if (i.style < 1.5h)        // valid
                {
                    alpha = fillMask * 0.30 + ring * 0.85;
                }
                else if (i.style < 2.5h)   // invalid: dashed ring + cross mark (not colour alone)
                {
                    float dash = step(frac((p.x + p.y) * 7.0), 0.55);
                    float cross = max(1.0 - smoothstep(0.0, 0.025, abs(p.x - p.y) - 0.012), 1.0 - smoothstep(0.0, 0.025, abs(p.x + p.y) - 0.012));
                    cross *= step(max(abs(p.x), abs(p.y)), 0.22);
                    alpha = fillMask * 0.18 + ring * dash * 0.9 + cross * 0.85;
                }
                else                       // near-complete line: warm glow
                {
                    alpha = fillMask * 0.34 * (0.7 + 0.3 * (1.0 - length(p) * 1.6));
                }
                return half4(i.color.rgb, saturate(alpha) * i.color.a);
            }
            ENDHLSL
        }
    }
}
