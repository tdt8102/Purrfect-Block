Shader "PB/CatFace"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Expression atlas", 2D) = "white" {}
        _AtlasST("Atlas cell (xy scale, zw offset)", Vector) = (0.25, 0.5, 0, 0)
        _Brightness("Brightness", Range(0.5, 1.5)) = 1.0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Name "Face"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _AtlasST;
                half _Brightness;
            CBUFFER_END
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half3 normalWS : TEXCOORD1; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv * _AtlasST.xy + _AtlasST.zw;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                Light l = GetMainLight();
                half hl = saturate(dot(normalize(i.normalWS), l.direction) * 0.5h + 0.5h);
                c.rgb *= lerp(0.78h, 1.0h, hl) * _Brightness;
                return c;
            }
            ENDHLSL
        }
    }
}
