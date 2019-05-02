// *************************************** //
// Author: Bruno Torres do Nascimento
// Date: 18 Jan 19
// *************************************** //

#if !defined(TESSELLATION_INCLUDED)
#define TESSELLATION_INCLUDED

#if defined(UNITY_INSTANCING_ENABLED) || defined(UNITY_PROCEDURAL_INSTANCING_ENABLED)
    #define SETUP_INSTANCE_ID_NO_FUNC_CALL(input) { UnitySetupInstanceID(UNITY_GET_INSTANCE_ID(input)); }
#else
    #define SETUP_INSTANCE_ID_NO_FUNC_CALL(input) { }
#endif

///////////////////////// STRUCTS //////////

struct TessellationFactors
{
    float edge[3] : SV_TessFactor;
    float inside : SV_InsideTessFactor;
};

struct TessellationControlPoint
{
    UNITY_VERTEX_INPUT_INSTANCE_ID
    float4 vertex : INTERNALTESSPOS;
    float3 normal : NORMAL;
    #if TESSELLATION_TANGENT
        float4 tangent : TANGENT;
    #endif
    float2 uv : TEXCOORD0;
    #if TESSELLATION_UV1
        float2 uv1 : TEXCOORD1;
    #endif
    #if TESSELLATION_UV2
        float2 uv2 : TEXCOORD2;
    #endif
};

///////////////////////// VARIABLES //////////

float _TessellationUniform;
float _TessellationEdgeLength;

///////////////////////// FUNCTIONS //////////

float TessellationEdgeFactor (float3 p0, float3 p1)
{
    #if defined(_TESSELLATION_EDGE)
        // ****** Screen space edge length
        // float4 p0 = UnityObjectToClipPos(cp0.vertex);
        // float4 p1 = UnityObjectToClipPos(cp1.vertex);
        // float edgeLength = distance(p0.xy / p0.w, p1.xy / p1.w);
        // return edgeLength * _ScreenParams.y / _TessellationEdgeLength;

        // ****** View distance
        // float3 p0 = mul(unity_ObjectToWorld, float4(cp0.vertex.xyz, 1)).xyz; // moved outside for optimization
        // float3 p1 = mul(unity_ObjectToWorld, float4(cp1.vertex.xyz, 1)).xyz; // moved outside for optimization
        float edgeLength = distance(p0, p1);
        float3 edgeCenter = (p0 + p1) * 0.5;
        float viewDistance = distance(edgeCenter, _WorldSpaceCameraPos);
        return edgeLength * _ScreenParams.y / (_TessellationEdgeLength * viewDistance);
    #elif defined(_TESSELLATION_UNIFORM)
        return _TessellationUniform;
    #else
        return 1;
    #endif
}

bool TriangleIsBelowClipPlane (float3 p0, float3 p1, float3 p2, int planeIndex, float bias)
{
    float4 plane = unity_CameraWorldClipPlanes[planeIndex];
    return 
        dot(float4(p0, 1), plane) < bias &&
        dot(float4(p1, 1), plane) < bias &&
        dot(float4(p2, 1), plane) < bias;
}

bool TriangleIsCulled (float3 p0, float3 p1, float3 p2, float bias)
{
    return 
        TriangleIsBelowClipPlane(p0, p1, p2, 0, bias) ||
        TriangleIsBelowClipPlane(p0, p1, p2, 1, bias) ||
        TriangleIsBelowClipPlane(p0, p1, p2, 2, bias) ||
        TriangleIsBelowClipPlane(p0, p1, p2, 3, bias);
}

TessellationFactors MyPatchConstantFunction (InputPatch<TessellationControlPoint, 3> patch)
{
    TessellationFactors f;
    #if !defined(_TESSELLATION_UNIFORM) && !defined(_TESSELLATION_EDGE)
        f.edge[0] = f.edge[1] = f.edge[2] = f.inside = 1; // no tessellation
    #else

        SETUP_INSTANCE_ID_NO_FUNC_CALL(patch[0])
        //UNITY_SETUP_INSTANCE_ID(patch[0])
        float3 p0 = mul(unity_ObjectToWorld, patch[0].vertex).xyz;
        //UNITY_SETUP_INSTANCE_ID(patch[1])
        float3 p1 = mul(unity_ObjectToWorld, patch[1].vertex).xyz;
        //UNITY_SETUP_INSTANCE_ID(patch[2])
        float3 p2 = mul(unity_ObjectToWorld, patch[2].vertex).xyz;

        float bias = 0;
        #if VERTEX_DISPLACEMENT
            bias = -0.5 * _DisplacementStrength;
        #endif
        if(TriangleIsCulled(p0, p1, p2, bias))
        {
            f.edge[0] = f.edge[1] = f.edge[2] = f.inside = 0;
        }
        else
        {
            f.edge[0] = TessellationEdgeFactor(p1, p2);
            f.edge[1] = TessellationEdgeFactor(p2, p0);
            f.edge[2] = TessellationEdgeFactor(p0, p1);
            f.inside = (
                TessellationEdgeFactor(p1, p2) + 
                TessellationEdgeFactor(p2, p0) + 
                TessellationEdgeFactor(p0, p1)) * (1 / 3.0);
        }
    #endif
    return f;
}

/////////////////////////////////////////////////////////////
// Hull Program
/////////////////////////////////////////////////////////////
[UNITY_domain("tri")]
[UNITY_outputcontrolpoints(3)]
[UNITY_outputtopology("triangle_cw")]
[UNITY_partitioning("fractional_odd")]
[UNITY_patchconstantfunc("MyPatchConstantFunction")]
TessellationControlPoint hull (InputPatch<TessellationControlPoint, 3> patch, uint id : SV_OutputControlPointID)
{    
    return patch[id];
}

/////////////////////////////////////////////////////////////
// Domain Program
/////////////////////////////////////////////////////////////
[UNITY_domain("tri")]
InterpolatorsVertex domain (TessellationFactors factors, OutputPatch<TessellationControlPoint, 3> patch, float3 barycentricCoordinates : SV_DomainLocation)
{
    VertexData data;
    UNITY_TRANSFER_INSTANCE_ID(patch[0], data);

    #define MY_DOMAIN_PROGRAM_INTERPOLATE(fieldName) data.fieldName = \
        patch[0].fieldName * barycentricCoordinates.x + \
        patch[1].fieldName * barycentricCoordinates.y + \
        patch[2].fieldName * barycentricCoordinates.z;

    MY_DOMAIN_PROGRAM_INTERPOLATE(vertex)
    MY_DOMAIN_PROGRAM_INTERPOLATE(normal)
    #if TESSELLATION_TANGENT
        MY_DOMAIN_PROGRAM_INTERPOLATE(tangent)
    #endif
    MY_DOMAIN_PROGRAM_INTERPOLATE(uv)
    #if TESSELLATION_UV1
        MY_DOMAIN_PROGRAM_INTERPOLATE(uv1)
    #endif
    #if TESSELLATION_UV2
        MY_DOMAIN_PROGRAM_INTERPOLATE(uv2)
    #endif    

    return vert(data); // invokes the original Vertex Program
}

/////////////////////////////////////////////////////////////
// Tessellation Vertex Program
/////////////////////////////////////////////////////////////
TessellationControlPoint tessVert (VertexData v)
{
    TessellationControlPoint p;
    UNITY_TRANSFER_INSTANCE_ID(v, p);
    p.vertex = v.vertex;
    p.normal = v.normal;
    #if TESSELLATION_TANGENT
        p.tangent = v.tangent;
    #endif
    p.uv = v.uv;
    #if TESSELLATION_UV1
        p.uv1 = v.uv1;
    #endif
    #if TESSELLATION_UV2
        p.uv2 = v.uv2;
    #endif
    return p;
}

#endif