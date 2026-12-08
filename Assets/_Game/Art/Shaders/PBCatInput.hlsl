#ifndef PB_CAT_INPUT_INCLUDED
#define PB_CAT_INPUT_INCLUDED

// One CBUFFER shared by every pass => SRP Batcher compatible.
CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
    half4 _SecondColor;
    half4 _AccentColor;
    half4 _SSSColor;
    half4 _RimColor;
    float4 _JiggleVec;     // xyz = object-space offset at jiggle weight 1 (spring driven on CPU)
    half _MaskScale;
    half _Wrap;
    half _AOStrength;
    half _SSSPower;
    half _SSSStrength;
    half _RimPower;
    half _RimStrength;
    half _SpecPower;
    half _SpecStrength;
    half _Tint;            // 0..1 white flash/tint amount used for feedback
CBUFFER_END

TEXTURE2D(_MaskTex);
SAMPLER(sampler_MaskTex);

#endif
