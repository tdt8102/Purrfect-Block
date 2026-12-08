Shader "PB/CatLit"
{
    Properties
    {
        _BaseColor("Base colour", Color) = (0.95, 0.72, 0.63, 1)
        _SecondColor("Secondary colour (stripes/patches)", Color) = (0.85, 0.52, 0.38, 1)
        _AccentColor("Accent colour", Color) = (1.0, 0.93, 0.84, 1)
        [NoScaleOffset] _MaskTex("Pattern mask (R base, G secondary, B accent)", 2D) = "white" {}
        _MaskScale("Mask tiles per cell", Float) = 1.0
        _Wrap("Wrap lighting", Range(0, 1)) = 0.55
        _AOStrength("Baked AO strength", Range(0, 1)) = 0.9
        _SSSColor("Soft scatter colour", Color) = (1.0, 0.55, 0.35, 1)
        _SSSPower("Soft scatter power", Range(0.5, 6)) = 2.0
        _SSSStrength("Soft scatter strength (0 = off)", Range(0, 1)) = 0.35
        _RimColor("Rim colour", Color) = (1.0, 0.95, 0.88, 1)
        _RimPower("Rim power", Range(0.5, 8)) = 3.0
        _RimStrength("Rim strength (0 = off)", Range(0, 1)) = 0.28
        _SpecPower("Specular power", Range(1, 64)) = 12
        _SpecStrength("Specular strength", Range(0, 0.5)) = 0.06
        _JiggleVec("Jiggle offset (xyz)", Vector) = (0, 0, 0, 0)
        _Tint("Flash tint", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "PBCatInput.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;     // R jiggle weight, G baked AO, B thickness
                float2 uv1        : TEXCOORD1; // continuous cell-space pattern coordinates
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3  normalWS   : TEXCOORD1;
                half4  vcol       : TEXCOORD2;
                float2 uv         : TEXCOORD3;
            };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                float3 posOS = i.positionOS.xyz + _JiggleVec.xyz * i.color.r;
                o.positionWS = TransformObjectToWorld(posOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.vcol = i.color;
                o.uv = i.uv1 * _MaskScale;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 N = normalize(i.normalWS);
                half3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);

                half3 mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, i.uv).rgb;
                half3 albedo = lerp(_BaseColor.rgb, _SecondColor.rgb, mask.g);
                albedo = lerp(albedo, _AccentColor.rgb, saturate(mask.b + i.vcol.a));
                albedo = lerp(albedo, half3(1, 1, 1), _Tint);

                half ao = lerp(1.0h, i.vcol.g, _AOStrength);

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light l = GetMainLight(shadowCoord);

                // Wrapped half-lambert: soft terminator, never harsh black.
                half ndl = dot(N, l.direction);
                half wrap = saturate((ndl + _Wrap) / (1.0h + _Wrap));
                half shade = wrap * wrap * (3.0h - 2.0h * wrap);
                half shadow = lerp(1.0h, l.shadowAttenuation, 0.7h);
                half3 diffuse = albedo * l.color * shade * shadow;

                half3 ambient = SampleSH(N) * albedo * ao;

                // Soft scatter approximation: warm glow where light passes through thin parts.
                half back = saturate(dot(N, -l.direction) * 0.5h + 0.5h);
                half3 sss = _SSSColor.rgb * l.color * pow(back, _SSSPower) * i.vcol.b * _SSSStrength * ao;

                // Broad, weak highlight (matte plush, no plastic gloss).
                half3 H = normalize(l.direction + V);
                half3 spec = l.color * pow(saturate(dot(N, H)), _SpecPower) * _SpecStrength * shadow;

                // Rim separates the cat from the board (contrast) without an outline pass.
                half rim = pow(1.0h - saturate(dot(N, V)), _RimPower) * _RimStrength;
                half3 rimCol = _RimColor.rgb * rim * lerp(0.5h, 1.0h, ao);

                return half4(diffuse + ambient + sss + spec + rimCol, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
    }
}
