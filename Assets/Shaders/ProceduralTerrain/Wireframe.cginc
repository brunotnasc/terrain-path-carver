// *************************************** //
// Author: Bruno Torres do Nascimento
// Last Modified: Jun 28 19
// *************************************** //

#if !defined(WIREFRAME_INCLUDED)
    #define WIREFRAME_INCLUDED

    #if !defined(_WIREFRAME_FLAT) && !defined(_WIREFRAME_SMOOTH)

        #include "TerrainLighting.cginc"

        /// Pass through
        [maxvertexcount(3)] // outputs a triangle per invocation
        void geom (triangle InterpolatorsVertex i[3], inout TriangleStream<InterpolatorsVertex> stream)
        {
            stream.Append(i[0]);
            stream.Append(i[1]);
            stream.Append(i[2]);
        }

    #else

        #define WIREFRAME_ON

        #if defined(_WIREFRAME_FLAT) && !defined(_FLAT_SHADING)
            #if defined(_NORMAL_PER_FRAGMENT)
                #undef _NORMAL_PER_FRAGMENT
            #endif
            #define _FLAT_SHADING
        #endif

        #define CUSTOM_GEOMETRY_INTERPOLATORS \
        float2 barycentricCoordinates : TEXCOORD9;

        #include "TerrainLightingInput.cginc"

        ///////////////////////// VARIABLES //////////

        float4 _WireframeColor;
        float _WireframeSmoothing;
        float _WireframeThickness;

        ///////////////////////// FUNCTIONS //////////

        void ApplyWireframe(Interpolators i, inout float4 albedo)
        {
            float3 barys;
            barys.xy = i.barycentricCoordinates;
            barys.z = 1 - barys.x - barys.y;
            float3 deltas = fwidth(barys);
            float3 smoothing = deltas * _WireframeSmoothing;
            float3 thickness = deltas * _WireframeThickness;
            barys = smoothstep(thickness, thickness + smoothing, barys);
            float minBary = min(barys.x, min(barys.y, barys.z));
            albedo = lerp(_WireframeColor.rgba, albedo, minBary);
        }

        void ApplyWireframe(Interpolators i, inout float3 albedo)
        {
            float4 albedo4 = float4(albedo.rgb, 1);
            ApplyWireframe(i, albedo4);
            albedo.rgb = albedo4.rgb;
        }

        #include "TerrainLighting.cginc"

        ///////////////////////// STRUCTS //////////

        struct InterpolatorsGeometry
        {
            InterpolatorsVertex data;
            CUSTOM_GEOMETRY_INTERPOLATORS
        };

        ///////////////////////// FUNCTIONS //////////

        [maxvertexcount(3)] // outputs a triangle per invocation
        void geom (triangle InterpolatorsVertex i[3], inout TriangleStream<InterpolatorsGeometry> stream)
        {
            InterpolatorsGeometry g0, g1, g2;
            g0.data = i[0];
            g1.data = i[1];
            g2.data = i[2];

            g0.barycentricCoordinates = float2(1, 0);
            g1.barycentricCoordinates = float2(0, 1);
            g2.barycentricCoordinates = float2(0, 0);

            stream.Append(g0);
            stream.Append(g1);
            stream.Append(g2);
        }

    #endif

#endif