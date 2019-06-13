// *************************************** //
// Author: Bruno Torres do Nascimento
// Date: 18 Jan 19
// *************************************** //

#if !defined(MY_VECTOR_FEATURES_INCLUDED)
#define MY_VECTOR_FEATURES_INCLUDED

const float Tolerance = 1e-05;

StructuredBuffer<float2> _PointsList;
uint _PointsCount;

float DistancePointToLineSegment(float2 a, float2 b, float2 p)
{
	float2 pa = p - a;
    float2 ba = b - a;
	float h = saturate( dot(pa, ba) / dot(ba, ba) );
	return length( pa - ba * h );
}

float GetDistanceToRoad(float2 worldXZPos)
{
    float dist = 99999;

    UNITY_BRANCH
    if(_PointsCount > 1)
    {
        for(uint i = 0; i < (_PointsCount - 1); i++)
        {
            //float d = length(_PointsList[i] - worldXZPos);
            float d = DistancePointToLineSegment(_PointsList[i], _PointsList[i+1], worldXZPos);
            dist = min(dist, d);
        }
    }
    

    return dist;
}

#endif