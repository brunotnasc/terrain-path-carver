// *************************************** //
// Author: Bruno Torres do Nascimento
// Last Modified: Jun 28 19
// *************************************** //

#if !defined(TERRAIN_LIGHTING_INCLUDED)
    #define TERRAIN_LIGHTING_INCLUDED

    #if defined(UNITY_INSTANCING_ENABLED) || defined(UNITY_PROCEDURAL_INSTANCING_ENABLED)
        #define SETUP_INSTANCE_ID_NO_FUNC_CALL(input) { UnitySetupInstanceID(UNITY_GET_INSTANCE_ID(input)); }
    #else
        #define SETUP_INSTANCE_ID_NO_FUNC_CALL(input) { }
    #endif

    #include "TerrainLightingInput.cginc"
    #include "TerrainInstancing.cginc"

    ///////////////////////// FUNCTIONS //////////

    void ComputeVertexLightColor (inout InterpolatorsVertex i)
    {
        #if defined(VERTEXLIGHT_ON)
            i.vertexLightColor = Shade4PointLights(
            unity_4LightPosX0, unity_4LightPosY0, unity_4LightPosZ0,
            unity_LightColor[0].rgb, unity_LightColor[1].rgb, unity_LightColor[2].rgb, unity_LightColor[3].rgb,
            unity_4LightAtten0, i.worldPos.xyz, i.normal);
        #endif
    }

    float3 CreateBinormal(float3 normal, float3 tangent, float binormalSign)
    {
        return cross(normal, tangent) * (binormalSign * unity_WorldTransformParams.w);
    }

    float FadeShadows (Interpolators i, float attenuation)
    {
        #if HANDLE_SHADOWS_BLENDING_IN_GI || ADDITIONAL_MASKED_DIRECTIONAL_SHADOWS
            // UNITY_LIGHT_ATTENUATION doesn't fade shadows for us
            #if ADDITIONAL_MASKED_DIRECTIONAL_SHADOWS
                attenuation = SHADOW_ATTENUATION(i);
            #endif
            float viewZ = dot(_WorldSpaceCameraPos - i.worldPos, UNITY_MATRIX_V[2].xyz);
            float shadowFadeDistance = UnityComputeShadowFadeDistance(i.worldPos, viewZ);
            float shadowFade = UnityComputeShadowFade(shadowFadeDistance);
            float bakedAttenuation = UnitySampleBakedOcclusion(i.lightmapUV, i.worldPos);
            attenuation = UnityMixRealtimeAndBakedShadows(attenuation, bakedAttenuation, shadowFade);
        #endif
        return attenuation;
    }

    void ApplySubtractiveLighting(Interpolators i, inout UnityIndirect indirectLight)
    {
        #if SUBTRACTIVE_LIGHTING
            UNITY_LIGHT_ATTENUATION(attenuation, i, i.worldPos.xyz);
            attenuation = FadeShadows(i, attenuation);

            float ndotl = saturate(dot(i.normal, _WorldSpaceLightPos0.xyz));
            float3 shadowedLightEstimate = ndotl * (1 - attenuation) * _LightColor0.rgb;
            float3 subtractedLight = indirectLight.diffuse - shadowedLightEstimate;
            subtractedLight = max(subtractedLight, unity_ShadowColor.rgb);
            subtractedLight = lerp(subtractedLight, indirectLight.diffuse, _LightShadowData.x);
            indirectLight.diffuse = min(subtractedLight, indirectLight.diffuse);
        #endif
    }

    UnityLight CreateLight (Interpolators i)
    {
        UnityLight light;
        #if defined(DEFERRED_PASS) || SUBTRACTIVE_LIGHTING
            light.dir = float3(0, 1, 0);
            light.color = 0;
        #else
            #if defined(POINT) || defined(POINT_COOKIE) || defined(SPOT)
                light.dir = normalize(_WorldSpaceLightPos0.xyz - i.worldPos.xyz);
            #else
                light.dir = _WorldSpaceLightPos0.xyz;
            #endif      
            UNITY_LIGHT_ATTENUATION(attenuation, i, i.worldPos.xyz);
            attenuation = FadeShadows(i, attenuation);
            light.color = _LightColor0.rgb * attenuation;
        #endif
        
        return light;
    }

    float3 BoxProjection(float3 direction, float3 position, float4 cubemapPosition, float3 boxMin, float3 boxMax)
    {
        #if UNITY_SPECCUBE_BOX_PROJECTION
            // Alternatively, we could use BoxProjectedCubemapDirection from UnityStandardUtils. It also normalizes the reflection direction parameter, which isn't necessary. Otherwise, is all the same.
            UNITY_BRANCH // This forces a conditional branch in the compiled code. It is useful in this case because the condition is uniform, meaning all fragments of the object will end up taking the same branch.
            if(cubemapPosition.w > 0)
            {
                float3 factors = ((direction > 0 ? boxMax : boxMin) - position) / direction;
                float scalar = min(min(factors.x, factors.y), factors.z);
                direction = direction * scalar + (position - cubemapPosition);
            }
        #endif
        return direction;
    }

    UnityIndirect CreateIndirectLight (Interpolators i, float3 viewDir, FragmentData frag)
    {
        UnityIndirect indirectLight;
        indirectLight.diffuse = 0;
        indirectLight.specular = 0;
        #if defined(VERTEXLIGHT_ON)
            indirectLight.diffuse = i.vertexLightColor;
        #endif
        #if defined(FORWARD_BASE_PASS) || defined(DEFERRED_PASS)
            #if defined(LIGHTMAP_ON)
                indirectLight.diffuse = DecodeLightmap(UNITY_SAMPLE_TEX2D(unity_Lightmap, i.lightmapUV));

                #if defined(DIRLIGHTMAP_COMBINED)
                    float4 lightmapDirection = UNITY_SAMPLE_TEX2D_SAMPLER(unity_LightmapInd, unity_Lightmap, i.lightmapUV);
                    indirectLight.diffuse = DecodeDirectionalLightmap(indirectLight.diffuse, lightmapDirection, i.normal);
                #endif

                ApplySubtractiveLighting(i, indirectLight);
                // #else
                //     indirectLight.diffuse += max(0, ShadeSH9(float4(i.normal, 1))); // the lighting must be baked so that the skybox light is picked up
            #endif

            #if defined(DYNAMICLIGHTMAP_ON)
                float3 dynamicLightDiffuse = DecodeRealtimeLightmap(UNITY_SAMPLE_TEX2D(unity_DynamicLightmap, i.dynamicLightmapUV));

                #if defined(DIRLIGHTMAP_COMBINED)
                    float4 dynamicLightmapDirection = UNITY_SAMPLE_TEX2D_SAMPLER(unity_DynamicDirectionality, unity_DynamicLightmap, i.dynamicLightmapUV);
                    indirectLight.diffuse += DecodeDirectionalLightmap(dynamicLightDiffuse, dynamicLightmapDirection, i.normal);
                #else
                    indirectLight.diffuse += dynamicLightDiffuse;
                #endif
            #endif

            #if !defined(LIGHTMAP_ON) && !defined(DYNAMICLIGHTMAP_ON)
                #if UNITY_LIGHT_PROBE_PROXY_VOLUME
                    if(unity_ProbeVolumeParams.x == 1)
                    {
                        indirectLight.diffuse = SHEvalLinearL0L1_SampleProbeVolume(float4(i.normal, 1), i.worldPos);
                        indirectLight.diffuse = max(0, indirectLight.diffuse);
                        #if defined(UNITY_COLORSPACE_GAMMA)
                            indirectLight.diffuse = LinearToGammaSpace(indirectLight.diffuse);
                        #endif
                    }
                    else
                    {
                        indirectLight.diffuse += max(0, ShadeSH9(float4(i.normal, 1)));
                    }
                #else
                    indirectLight.diffuse += max(0, ShadeSH9(float4(i.normal, 1))); // the lighting must be baked so that the skybox light is picked up
                #endif
            #endif

            float3 reflectionDir = reflect(-viewDir, i.normal);
            Unity_GlossyEnvironmentData envData;
            envData.roughness = 1 - frag.smoothness;
            envData.reflUVW = BoxProjection(reflectionDir, i.worldPos.xyz, 
            unity_SpecCube0_ProbePosition, unity_SpecCube0_BoxMin, unity_SpecCube0_BoxMax);        
            float3 probe0 = Unity_GlossyEnvironment(UNITY_PASS_TEXCUBE(unity_SpecCube0), unity_SpecCube0_HDR, envData);

            #if UNITY_SPECCUBE_BLENDING
                float interpolator = unity_SpecCube0_BoxMin.w;
                UNITY_BRANCH // This forces a conditional branch in the compiled code. It is useful in this case because the condition is uniform, meaning all fragments of the object will end up taking the same branch.
                if(interpolator < 0.99999) // there's another probe to blend
                {
                    envData.reflUVW = BoxProjection(reflectionDir, i.worldPos.xyz, 
                    unity_SpecCube1_ProbePosition, unity_SpecCube1_BoxMin, unity_SpecCube1_BoxMax);
                    float3 probe1 = Unity_GlossyEnvironment(UNITY_PASS_TEXCUBE_SAMPLER(unity_SpecCube1, unity_SpecCube0), unity_SpecCube0_HDR, envData);
                    indirectLight.specular = lerp(probe1, probe0, unity_SpecCube0_BoxMin.w);
                }
                else
                {
                    indirectLight.specular = probe0;
                }
            #else
                indirectLight.specular = probe0;
            #endif
            float occlusion = frag.occlusion;
            indirectLight.diffuse *= occlusion;
            indirectLight.specular *= occlusion;

            #if defined(DEFERRED_PASS) && UNITY_ENABLE_REFLECTION_BUFFERS
                indirectLight.specular = 0;
            #endif
        #endif
        return indirectLight;
    }

    float4 ApplyFog(float4 color, Interpolators i)
    {
        #if FOG_ON
            float viewDistance = length(_WorldSpaceCameraPos - i.worldPos.xyz);
            #if FOG_DEPTH
                viewDistance = UNITY_Z_0_FAR_FROM_CLIPSPACE(i.worldPos.w);
            #endif
            UNITY_CALC_FOG_FACTOR_RAW(viewDistance);
            float fogColor = 0;
            #if defined(FORWARD_BASE_PASS)
                fogColor = unity_FogColor.rgb;
            #endif
            color.rgb = lerp(fogColor, color.rgb, saturate(unityFogFactor));
        #endif
        return color;
    }

    /// sampleDistance x: delta X | y: delta Y
    float3 CalculateNormal (float l, float r, float t, float b, float normalStrength, float2 sampleDistance)
    {
        /// Adapted from: https://stackoverflow.com/questions/5281261/generating-a-normal-map-from-a-height-map
        float3 dx = float3(sampleDistance.x, (r - l) * normalStrength, 0);
        float3 dy = float3(0,                (t - b) * normalStrength, sampleDistance.y);
        return normalize(cross(dy, dx)); // dy CROSS dx because Unity is left handed
    }

    void UpdateVertexNormal(inout VertexData v, float3 worldPos, float2 heightmapUV)
    {
        float3 offset = float3(-1, 0, 1) * _NormalSampleDistance;

        float l = GetDisplacedHeight(worldPos, offset.xy, heightmapUV, offset.xy / _TerrainSize.xz);
        float r = GetDisplacedHeight(worldPos, offset.zy, heightmapUV, offset.zy / _TerrainSize.xz);
        float t = GetDisplacedHeight(worldPos, offset.yz, heightmapUV, offset.yz / _TerrainSize.xz);
        float b = GetDisplacedHeight(worldPos, offset.yx, heightmapUV, offset.yx / _TerrainSize.xz);

        v.normal.xyz = CalculateNormal(l, r, t, b, _NormalStrength * _TerrainSize.y * 0.5, 2 * offset.zz);
        v.tangent.xyz = normalize(cross(v.normal.xyz, float3(0, 0, 1))); // Recalculate the tangent
    }

    void UpdateFragmentNormal(inout Interpolators i)
    {
        float3 offset = float3(-1, 0, 1)  * _NormalSampleDistance;

        float l = GetDisplacedHeight(i.worldPos, offset.xy, i.uv.xy, offset.xy * _HeightMap_TexelSize.xy);
        float r = GetDisplacedHeight(i.worldPos, offset.zy, i.uv.xy, offset.zy * _HeightMap_TexelSize.xy);
        float t = GetDisplacedHeight(i.worldPos, offset.yz, i.uv.xy, offset.yz * _HeightMap_TexelSize.xy);
        float b = GetDisplacedHeight(i.worldPos, offset.yx, i.uv.xy, offset.yx * _HeightMap_TexelSize.xy);

        i.normal.xyz = CalculateNormal(l, r, t, b, _NormalStrength * _TerrainSize.y * 0.5, 2 * offset.zz * _HeightMap_TexelSize.xy * _TerrainSize.xz);
        i.tangent.xyz = normalize(cross(i.normal.xyz, float3(0, 0, 1))); // Recalculate the tangent
    }

    void InitializeFragmentNormal (inout Interpolators i, float3 tangentSpaceNormal)
    {
        #if defined(_NORMAL_PER_FRAGMENT)
            UpdateFragmentNormal(i);
        #elif defined(_FLAT_SHADING)
            float3 dpdx = ddx(i.normal); // screen-space derivative X
            float3 dpdy = ddy(i.normal); // screen-space derivative Y
            i.normal = cross(dpdy, dpdx); // flat shading
            i.normal.y /= _NormalStrength;
            i.normal = normalize(i.normal);
            i.tangent.xyz = normalize(cross(i.normal.xyz, float3(0, 0, 1)));
        #endif
        
        #if defined(BINORMAL_PER_FRAGMENT)
            float3 binormal = CreateBinormal(i.normal, i.tangent.xyz, i.tangent.w);
        #else
            float3 binormal = i.binormal;
        #endif

        i.normal = normalize(
        tangentSpaceNormal.x * i.tangent +
        tangentSpaceNormal.y * binormal + 
        tangentSpaceNormal.z * i.normal
        );
    }

    void UpdateVertex(inout VertexData v)
    {
        float3 worldPos = mul(unity_ObjectToWorld, v.vertex);
        float2 tex = _HeightMap_TexelSize.xy;
        float2 heightmapUV = (worldPos.xz / _TerrainSize.xz);// * (1 - tex) + (_DebugSlider3 * 10 * tex);
        v.vertex.y += GetDisplacedHeight(worldPos, float2(0, 0), heightmapUV, float2(0, 0)) * 0.5;
        UpdateVertexNormal(v, worldPos, heightmapUV);
    }

    /////////////////////////////////////////////////////////////
    // Vertex Program
    /////////////////////////////////////////////////////////////
    InterpolatorsVertex terrainVert (VertexData v)
    {
        InterpolatorsVertex i;
        UNITY_INITIALIZE_OUTPUT(InterpolatorsVertex, i);
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, i);

        UpdateVertex(v);

        i.pos = UnityObjectToClipPos(v.vertex);
        i.worldPos.xyz = mul(unity_ObjectToWorld, v.vertex);
        i.normal = v.normal;//UnityObjectToWorldNormal(v.normal);

        FIX_UV(v.uv);
        i.uv.xyz = (i.worldPos / _TerrainSize).xzy; /// Y and Z switched
        
        #if defined(BINORMAL_PER_FRAGMENT)
            i.tangent = float4(UnityObjectToWorldDir(v.tangent.xyz), v.tangent.w);
        #else
            i.tangent = UnityObjectToWorldDir(v.tangent.xyz);
            i.binormal = CreateBinormal(i.normal, i.tangent, v.tangent.w);
        #endif

        #if defined(LIGHTMAP_ON) || ADDITIONAL_MASKED_DIRECTIONAL_SHADOWS
            i.lightmapUV = v.uv1 * unity_LightmapST.xy + unity_LightmapST.zw;
        #endif

        #if defined(DYNAMICLIGHTMAP_ON)
            i.dynamicLightmapUV = v.uv2 * unity_DynamicLightmapST.xy + unity_DynamicLightmapST.zw;
        #endif

        UNITY_TRANSFER_SHADOW(i, v.uv1);
        return i;
    }
    /////////////////////////////////////////////////////////////
    /////////////////////////////////////////////////////////////
    /////////////////////////////////////////////////////////////

    TexContrib GetTextureContribution(Interpolators i)
    {
        TexContrib contrib;
        UNITY_INITIALIZE_OUTPUT(TexContrib, contrib);

        float acc = 0;

        /// Road
        UNITY_BRANCH
        if(_DebugSwitch)
        {
            float precomputedDistance = GetDistanceValue(i.uv.xy);
            //float4 roadInfo = GetInfo(i.worldPos.xz).x;
            contrib.road = 
            Smootherstep(
            _RoadTransition.x + _RoadTransition.y,// * _RoadTransition.z, 
            _RoadTransition.x, 
            pow(abs(precomputedDistance), _RoadTransition.w)
            );
            //contrib.roadUV = GetRoadUV(roadInfo, contrib.road, i.worldPos);
            acc += contrib.road;
        }
        // else
        // {
            //     float4 roadInfo = GetInfo(i.worldPos.xz).x;
            //     contrib.road = 
            //         Smootherstep(
            //                 _RoadTransition.x + _RoadTransition.y,// * _RoadTransition.z, 
            //                 _RoadTransition.x, 
            //                 pow(roadInfo.x, _RoadTransition.w)
            //     );
            //     //contrib.roadUV = GetRoadUV(roadInfo, contrib.road, i.worldPos);
            //     acc += contrib.road;
        // }

        /// Slope
        contrib.slope = min(1 - acc, 
        Smootherstep(_SlopeTransition.x, _SlopeTransition.x + _SlopeTransition.y, /* * _SlopeTransition.z,*/ 1 - pow(i.normal.y, _SlopeTransition.w)));
        acc += contrib.slope;

        /// Highland
        float value = saturate((i.worldPos.y / _TerrainSize.y - 0.5) * 2);
        contrib.highland = min(1 - acc, 
        Smootherstep(_HighlandTransition.x,  _HighlandTransition.x + _HighlandTransition.y, /* * _HighlandTransition.z,*/ pow(value, _HighlandTransition.w)));
        acc += contrib.highland;

        /// Ground
        contrib.ground = 1 - saturate(contrib.road + contrib.slope + contrib.highland);

        return contrib;
    }

    FragmentData GetFragmentData(Interpolators i)
    {
        FragmentData frag;
        UNITY_INITIALIZE_OUTPUT(FragmentData, frag);

        TexContrib contrib = GetTextureContribution(i);

        #if defined(TRIPLANAR_MAPPING)
            float3 blendAxes = abs(i.normal);
            blendAxes /= blendAxes.x + blendAxes.y + blendAxes.z;

            frag.albedo = GetAlbedo(i.uv.xzy, blendAxes, contrib);
            frag.tangentSpaceNormal = GetTangentSpaceNormal(i.uv.xy, contrib);
            frag.occlusion  = GetOcclusion(i.uv.xzy, blendAxes, contrib);
            frag.smoothness = GetSmoothness(i.uv.xzy, blendAxes, contrib);
            frag.specular = GetMetallic(i.uv.xzy, blendAxes, contrib);
        #else
            frag.albedo = GetAlbedo(i.uv, contrib);
            frag.tangentSpaceNormal = GetTangentSpaceNormal(i.uv, contrib);
            frag.occlusion  = GetOcclusion(i.uv, contrib);
            frag.smoothness = GetSmoothness(i.uv, contrib);
            frag.specular = GetMetallic(i.uv, contrib);        
        #endif

        #if defined(WIREFRAME_ON)
            ApplyWireframe(i, frag.albedo);
        #endif

        return frag;
    }

    /////////////////////////////////////////////////////////////
    // Fragment Program
    /////////////////////////////////////////////////////////////
    FragmentOutput terrainFrag (Interpolators i)
    {
        SETUP_INSTANCE_ID_NO_FUNC_CALL(i);

        //////////////// Fragment Data ============================================ ////////////////
        FragmentData frag = GetFragmentData(i);
        float3 tangentSpaceNormal = frag.tangentSpaceNormal;
        InitializeFragmentNormal(i, tangentSpaceNormal);
        //////////////// ========================================================== ////////////////

        //////////////// Lighting Calculations ==================================== ////////////////
        float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos.xyz);
        float3 specularTint;
        float oneMinusReflectivity;
        float3 albedo = DiffuseAndSpecularFromMetallic(frag.albedo, frag.specular, specularTint, oneMinusReflectivity);
        float4 color = UNITY_BRDF_PBS(albedo, specularTint, oneMinusReflectivity, frag.smoothness, i.normal, viewDir,
        CreateLight(i), CreateIndirectLight(i, viewDir, frag));
        color.rgb += GetEmission();
        //////////////// ========================================================== ////////////////

        //////////////// Contour Lines ============================================ ////////////////
        #if defined(CONTOUR_LINE_ON)
            // #if defined(DEBUG_ON)
            //     ApplyCountourLines(i, debugColor.xyz);
            // #else
            ApplyCountourLines(i.worldPos.xyz, albedo);
            ApplyCountourLines(i.worldPos.xyz, color.rgb);
            //#endif
        #endif
        /// ============ ========================================================== ////////////////

        FragmentOutput output;
        #if defined(DEFERRED_PASS)
            #if !defined(UNITY_HDR_ON)
                color.rgb = exp2(-color.rgb);
            #endif
            output.gBuffer0.rgb = albedo;
            output.gBuffer0.a = frag.occlusion;
            output.gBuffer1.rgb = specularTint;
            output.gBuffer1.a = frag.smoothness;
            output.gBuffer2 = float4(i.normal * 0.5 + 0.5, 1);
            output.gBuffer3 = color;

            #if defined(SHADOWS_SHADOWMASK) && (UNITY_ALLOWED_MRT_COUNT > 4)
                float2 shadowUV = 0;
                #if defined(LIGHTMAP_ON)
                    shadowUV = i.lightmapUV;
                #endif
                output.gBuffer4 = UnityGetRawBakedOcclusions(shadowUV, i.worldPos.xyz);
            #endif
        #else
            output.color = ApplyFog(color, i);
        #endif

        return output;
    }

#endif