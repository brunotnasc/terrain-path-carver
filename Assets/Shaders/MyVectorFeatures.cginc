// *************************************** //
// Author: Bruno Torres do Nascimento
// Date: 18 Jan 19
// *************************************** //

#if !defined(MY_VECTOR_FEATURES_INCLUDED)
#define MY_VECTOR_FEATURES_INCLUDED

const float Tolerance = 1e-05;

StructuredBuffer<float2> _PointsList;
uint _PointsCount;

float DistancePointToLineSegment(float2 a, float2 b, float2 p, out float t)
{
	float2 pa = p - a;
    float2 ba = b - a;
	t = saturate( dot(pa, ba) / dot(ba, ba) );
	return length( pa - ba * t );
}

float GetDistanceToRoad(float2 worldXZPos, out float3 info)
{
    float dist = 99999;
    info = float3(-1, -1, dist);

    UNITY_BRANCH
    if(_PointsCount > 1)
    {
        for(uint i = 0; i < (_PointsCount - 1); i++)
        {
            float t;
            float d = DistancePointToLineSegment(_PointsList[i], _PointsList[i+1], worldXZPos, t);
            
            if(d < dist)
            {
                dist = d;
                info = float3(i, t, d);
            }
        }
    }

    return dist;
}

float GetRoadLeveling(Interpolators i)
{

}

#endif