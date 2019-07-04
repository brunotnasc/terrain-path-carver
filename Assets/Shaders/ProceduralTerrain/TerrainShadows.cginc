// *************************************** //
// Author: Bruno Torres do Nascimento
// Last Modified: Jun 28 19
// *************************************** //

#if !defined(TERRAIN_SHADOWS_INCLUDED)
    #define TERRAIN_SHADOWS_INCLUDED

    #include "UnityCG.cginc"

    #if defined(_RENDERING_FADE) || defined(_RENDERING_TRANSPARENT)
        #if defined(_SEMITRANSPARENT_SHADOWS)
            #define SHADOWS_SEMITRANSPARENT 1
        #else
            #define _RENDERING_CUTOUT
        #endif
    #endif

    #if SHADOWS_SEMITRANSPARENT || defined(_RENDERING_CUTOUT)
        #if !defined(_SMOOTHNESS_ALBEDO)
            #define SHADOWS_NEED_UV 1
        #endif
    #endif

    // #if defined(_PARALLAX_MAP) && defined(VERTEX_DISPLACEMENT_INSTEAD_OF_PARALLAX)
    //     #undef _PARALLAX_MAP
    //     #define VERTEX_DISPLACEMENT 1
    //     #define _DisplacementMap _ParallaxMap
    //     #define _DisplacementStrength _ParallaxStrength
    //     #if !defined(SHADOWS_NEED_UV)
    //         #define SHADOWS_NEED_UV 1
    //     #endif
    // #endif

    ///////////////////////// STRUCTS //////////

    struct VertexData
    {
        UNITY_VERTEX_INPUT_INSTANCE_ID
        float4 vertex : POSITION;
        float3 normal : NORMAL;
        float2 uv : TEXCOORD0;
        float2 uv1 : TEXCOORD0;
    };

    struct InterpolatorsVertex
    {
        UNITY_VERTEX_INPUT_INSTANCE_ID
        float4 position : SV_POSITION;
        #if SHADOWS_NEED_UV
            float2 uv : TEXCOORD0;
        #endif
        #if defined(SHADOWS_CUBE)
            float3 lightVec : TEXCOORD1;
        #endif
    };

    struct Interpolators
    {
        UNITY_VERTEX_INPUT_INSTANCE_ID
        #if SHADOWS_SEMITRANSPARENT || defined(LOD_FADE_CROSSFADE)
            UNITY_VPOS_TYPE vpos : VPOS;
        #else
            float4 position : SV_POSITION;
        #endif

        #if SHADOWS_NEED_UV
            float2 uv : TEXCOORD0;
        #endif
        #if defined(SHADOWS_CUBE)
            float3 lightVec : TEXCOORD1;
        #endif
    };

    ///////////////////////// VARIABLES //////////

    #define SAMPLE_TEX2D_LOD(tex,coord) tex.SampleLevel (sampler##tex, (coord).xyz, (coord).w)

    UNITY_DECLARE_TEX3D(_DitherMaskLOD);
    UNITY_DECLARE_TEX2D(_MainTex);
    float4 _MainTex_ST;

    #include "TerrainInstancing.cginc"

    ///////////////////////// FUNCTIONS //////////

    void UpdateShadowVertex(inout VertexData v)
    {
        float3 worldPos = mul(unity_ObjectToWorld, v.vertex);
        float2 tex = _HeightMap_TexelSize.xy;
        float2 heightmapUV = (worldPos.xz / _TerrainSize.xz) * (1 - tex) + (0.5 * tex);
        v.vertex.y += GetDisplacedHeight(worldPos, float3(0, 0, 0), heightmapUV, float2(0, 0)) * 0.5;
    }

    /////////////////////////////////////////////////////////////
    // Vertex Program
    /////////////////////////////////////////////////////////////
    InterpolatorsVertex shadowsVert (VertexData v)
    {
        InterpolatorsVertex i;
        UNITY_INITIALIZE_OUTPUT(InterpolatorsVertex, i);
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, i);

        UpdateShadowVertex(v);

        #if SHADOWS_NEED_UV
            i.uv = TRANSFORM_TEX(v.uv, _MainTex);
        #endif

        #if defined(SHADOWS_CUBE)
            i.position = UnityObjectToClipPos(v.vertex);
            i.lightVec = mul(unity_ObjectToWorld, v.vertex).xyz - _LightPositionRange.xyz;        
        #else
            i.position = UnityClipSpaceShadowCasterPos(v.vertex.xyz, v.normal);
            i.position = UnityApplyLinearShadowBias(i.position);
        #endif
        return i;
    }

    // float GetAlpha (Interpolators i)
    // {
        //     float alpha = UNITY_ACCESS_INSTANCED_PROP(InstanceProperties, _Color.a);
        //     #if SHADOWS_NEED_UV
        //         alpha *= UNITY_SAMPLE_TEX2D(_MainTex, i.uv.xy).a;
        //     #endif
        //     return alpha;
    // }

    /////////////////////////////////////////////////////////////
    // Fragment Program
    /////////////////////////////////////////////////////////////
    half4 shadowsFrag (Interpolators i) : SV_Target
    {
        // UNITY_SETUP_INSTANCE_ID(i);
        // #if defined(LOD_FADE_CROSSFADE)
        //     UnityApplyDitherCrossFade(i.vpos);
        // #endif

        // float alpha = GetAlpha(i);
        // #if defined(_RENDERING_CUTOUT)
        //     clip(alpha - _Cutoff);
        // #endif

        // #if SHADOWS_SEMITRANSPARENT
        //     float dither = UNITY_SAMPLE_TEX3D(_DitherMaskLOD, float3(i.vpos.xy * 0.25, alpha * 0.9375)).a; // 0.9375 = full dither
        //     clip(dither - 0.01);
        // #endif

        #if defined(SHADOWS_CUBE)
            float depth = length(i.lightVec) + unity_LightShadowBias.x;
            depth *= _LightPositionRange.w;
            return UnityEncodeCubeShadowDepth(depth);
        #else
            return 0;
        #endif
    }

#endif