
#ifndef PLANAR_REFLECTION_SAMPLE_INCLUDED
#define PLANAR_REFLECTION_SAMPLE_INCLUDED

TEXTURE2D(_PlanarReflectionTexture);
SAMPLER(sampler_PlanarReflectionTexture);

void SamplePlanarReflection_float(
    float2 UV,
    float BlurRadius,
    out float3 Color
)
{
    float2 offset = float2(BlurRadius, BlurRadius);

    float3 center = SAMPLE_TEXTURE2D(
        _PlanarReflectionTexture,
        sampler_PlanarReflectionTexture,
        saturate(UV)
    ).rgb;

    float3 left = SAMPLE_TEXTURE2D(
        _PlanarReflectionTexture,
        sampler_PlanarReflectionTexture,
        saturate(UV - float2(offset.x, 0))
    ).rgb;

    float3 right = SAMPLE_TEXTURE2D(
        _PlanarReflectionTexture,
        sampler_PlanarReflectionTexture,
        saturate(UV + float2(offset.x, 0))
    ).rgb;

    float3 up = SAMPLE_TEXTURE2D(
        _PlanarReflectionTexture,
        sampler_PlanarReflectionTexture,
        saturate(UV + float2(0, offset.y))
    ).rgb;

    float3 down = SAMPLE_TEXTURE2D(
        _PlanarReflectionTexture,
        sampler_PlanarReflectionTexture,
        saturate(UV - float2(0, offset.y))
    ).rgb;

    Color = (
        center * 0.4 +
        left * 0.15 +
        right * 0.15 +
        up * 0.15 +
        down * 0.15
    );
}

#endif
