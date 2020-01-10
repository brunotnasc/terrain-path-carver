// *************************************** //
// Author: Bruno Torres do Nascimento
// Last Modified: Jun 28 19
// *************************************** //

#if !defined(TERRAIN_INSTANCING_INCLUDED)
    #define TERRAIN_INSTANCING_INCLUDED

    #include "TerrainInput.cginc"

    #define _NodePosition unity_ObjectToWorld._14_24_34
    #define _NodeScale unity_ObjectToWorld._11_22_33
    #define _InverseNodeScale unity_WorldToObject._11_22_33

    void UpdateVertex(inout VertexData v)
    {
        float3 worldPos = mul(unity_ObjectToWorld, v.vertex);
        float2 tex = _HeightMap_TexelSize.xy;
        float2 heightmapUV = (worldPos.xz / _TerrainSize.xz);
        v.vertex.y += GetDisplacedHeight(worldPos, float2(0, 0), heightmapUV, float2(0, 0)) * 0.5;        
    }
    
    void terrain_instancing_setup()
    {
        #if defined(UNITY_PROCEDURAL_INSTANCING_ENABLED)
            RenderDescriptor desc = _NodeBuffer[unity_InstanceID];
            float3 pos = desc.position;
            float3 scale = desc.scale;

            unity_ObjectToWorld._11_21_31_41 = float4(scale.x, 0, 0, 0);
            unity_ObjectToWorld._12_22_32_42 = float4(0, scale.y, 0, 0);
            unity_ObjectToWorld._13_23_33_43 = float4(0, 0, scale.z, 0);
            unity_ObjectToWorld._14_24_34_44 = float4(pos.xyz, 1);
            
            unity_WorldToObject = unity_ObjectToWorld;
            unity_WorldToObject._11_22_33 = 1 / unity_WorldToObject._11_22_33;
            unity_WorldToObject._14_24_34 *= -1 * unity_WorldToObject._11_22_33;
        #endif
    }

#endif