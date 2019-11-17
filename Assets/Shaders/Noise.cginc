// *************************************** //
// Author: Bruno Torres do Nascimento
// Last Modified: 13 Jun 19
// *************************************** //

#if !defined(NOISE_INCLUDED)
#define NOISE_INCLUDED

int _Seed;
float2 _Offset;

int _Octaves;
float _Lacunarity;
float _Gain;
float _Scale;

float2 Smootherstep01(float2 value)
{
    return value * value * value * (value * (value * 6.0 - 15.0) + 10.0);
}

float random (float2 st)
{
    return frac(sin(dot(st.xy, float2(12.9898, 78.233))) * 43758.5453123);
}

float noise (float2 st)
{
    st += _Offset;
    st *= _Scale;

    float2 i = floor(st);
    float2 f = frac(st);

    // Four corners in 2D of a tile
    float a = random(i);
    float b = random(i + float2(1.0, 0.0));
    float c = random(i + float2(0.0, 1.0));
    float d = random(i + float2(1.0, 1.0));

	float2 u = Smootherstep01(f);// f* f* (3.0 - 2.0 * f);

    return lerp(a, b, u.x) +
            (c - a) * u.y * (1.0 - u.x) +
            (d - b) * u.x * u.y;
}

float fbm (float2 st)
{   
    float value = 0.0;
    float amplitude = 1;
    float frequency = 1;
    
    float maxValue = 0;

    for (int i = 0; i < _Octaves; i++) {        
        maxValue += amplitude;
        value += amplitude * noise(cross(float3(st.xy, 0), float3(12.9898, 78.233, 1)).xy);
        st *= _Lacunarity;
        amplitude *= _Gain;
    }
    return value / maxValue;
}

#endif