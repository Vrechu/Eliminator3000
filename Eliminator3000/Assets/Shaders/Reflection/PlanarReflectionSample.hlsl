
#ifndef PLANAR_REFLECTION_SAMPLE_INCLUDED
#define PLANAR_REFLECTION_SAMPLE_INCLUDED

TEXTURE2D(_PlanarReflectionTexture);
SAMPLER(sampler_PlanarReflectionTexture);

void SamplePlanarReflection_float(
    float2 UV,
    out float3 Color
)
{
    float4 reflection = SAMPLE_TEXTURE2D(
        _PlanarReflectionTexture,
        sampler_PlanarReflectionTexture,
        saturate(UV)
    );

    Color = reflection.rgb;
}

#endif
