// *************************************** //
// Author: Bruno Torres do Nascimento
// Last Modified: Jun 28 19
// *************************************** //

#include "TerrainInput.cginc"

#define _NodePosition unity_ObjectToWorld._14_24_34
#define _NodeScale unity_ObjectToWorld._11_22_33
#define _InverseNodeScale unity_WorldToObject._11_22_33

#if !defined(TERRAIN_INSTANCING_INCLUDED)
    #define TERRAIN_INSTANCING_INCLUDED

    void terrain_instancing_setup()
    {
        #if defined(UNITY_PROCEDURAL_INSTANCING_ENABLED)
            RenderDescriptor desc = _NodeBuffer[unity_InstanceID];
            float3 pos = desc.position;//_positionBuffer[unity_InstanceID];//desc.position;
            float3 scale = desc.scale;//float3(1024, 100, 1014);//desc.scale;

            unity_ObjectToWorld._11_21_31_41 = float4(scale.x, 0, 0, 0);
            unity_ObjectToWorld._12_22_32_42 = float4(0, scale.y, 0, 0);
            unity_ObjectToWorld._13_23_33_43 = float4(0, 0, scale.z, 0);
            unity_ObjectToWorld._14_24_34_44 = float4(pos.xyz, 1);// - float4(_OriginOffset, 0);
            
            unity_WorldToObject = unity_ObjectToWorld;
            unity_WorldToObject._11_22_33 = 1 / unity_WorldToObject._11_22_33;
            unity_WorldToObject._14_24_34 *= -1 * unity_WorldToObject._11_22_33;
        #endif
    }

#endif