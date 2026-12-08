Shader "PB/ContactShadow"
{
    Properties
    {
        _Color("Shadow colour", Color) = (0.18, 0.10, 0.06, 1)
        _Alpha("Alpha", Range(0, 1)) = 0.42
        _Softness("Edge softness", Range(0.02, 0.5)) = 0.22
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" }
        Pass
        {
            Name "Blob"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Alpha;
                half _Softness;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // Soft rounded square, cheap and resolution independent.
                float2 p = abs(i.uv - 0.5) * 2.0;
                float d = max(p.x, p.y);
                float a = 1.0 - smoothstep(1.0 - _Softness * 2.0, 1.0, d);
                a *= a;
                return half4(_Color.rgb, a * _Alpha);
            }
            ENDHLSL
        }
    }
}
