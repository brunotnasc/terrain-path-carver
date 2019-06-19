// *************************************** //
// Author: Bruno Torres do Nascimento
// Date: 18 Jan 19
// *************************************** //

#if !defined(MY_LIGHTING_INCLUDED)
    #define MY_LIGHTING_INCLUDED

    #include "MyLightingInput.cginc"

    // *** INFO ***
    // You should defined those in the shader and not here.
    //
    // #define PARALLAX_BIAS 0 // bias is used to reduce artifacts at shallow view angles; 0.42 is the standard used when this macro is undefined
    // #define PARALLAX_OFFSET_LIMITING // good only at low strengths; slightly cheaper; effectively disables PARALLAX_BIAS
    // #define PARALLAX_RAYMARCHING_STEPS 10 // number of samples using Parallax Raymarching; 10 is the standard used when this macro is undefined
    // #define PARALLAX_RAYMARCHING_INTERPOLATE // linearly interpolates between step during Raymarching for smoother results
    // #define PARALLAX_RAYMARCHING_SEARCH_STEPS 3 // number of binary search steps between the last two Raymarching samples; for smoother results
    // #define PARALLAX_FUNCTION ParallaxRaymarching // ParallaxRaymarching and ParallaxOffset are the options; ParallaxOffset is the standard used when this macro is undefined
    // #define PARALLAX_SUPPORT_SCALED_DYNAMIC_BATCHING // normalizes the normal and tangent in the Vertex Program
    //
    // *** ***
    #if defined(VERTEX_DISPLACEMENT_INSTEAD_OF_PARALLAX)
        #undef PARALLAX_BIAS
        #undef PARALLAX_OFFSET_LIMITING
        #undef PARALLAX_RAYMARCHING_STEPS
        #undef PARALLAX_RAYMARCHING_INTERPOLATE
        #undef PARALLAX_RAYMARCHING_SEARCH_STEPS
        #undef PARALLAX_FUNCTION
        #undef PARALLAX_SUPPORT_SCALED_DYNAMIC_BATCHING
    #endif

    #if !defined(ALBEDO_FUNCTION)
        #define ALBEDO_FUNCTION GetAlbedo
    #endif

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

    float2 ParallaxOffset (float2 uv, float2 viewDir)
    {
        float height = GetParallaxHeight(uv);
        height -= 0.5;
        height *= _ParallaxStrength;
        return viewDir * height;

    }

    float2 ParallaxRaymarching (float2 uv, float2 viewDir)
    {
        #if !defined(PARALLAX_RAYMARCHING_STEPS)
            #define PARALLAX_RAYMARCHING_STEPS 10
        #endif
        float2 uvOffset = 0;
        float stepSize = 1.0 / PARALLAX_RAYMARCHING_STEPS;
        float2 uvDelta = viewDir * (stepSize * _ParallaxStrength);

        float stepHeight = 1;
        float surfaceHeight = GetParallaxHeight(uv);
        
        #if defined(PARALLAX_RAYMARCHING_INTERPOLATE)
            float2 prevUVOffset = uvOffset;
            float prevStepHeight = stepHeight;
            float prevSurfaceHeight = surfaceHeight;
        #endif


        for(int i = 1; i < PARALLAX_RAYMARCHING_STEPS && stepHeight > surfaceHeight; i++)
        {
            #if defined(PARALLAX_RAYMARCHING_INTERPOLATE)
                prevUVOffset = uvOffset;
                prevStepHeight = stepHeight;
                prevSurfaceHeight = surfaceHeight;
            #endif

            uvOffset -= uvDelta;
            stepHeight -= stepSize;
            surfaceHeight = GetParallaxHeight(uv + uvOffset);
        }

        #if !defined(PARALLAX_RAYMARCHING_SEARCH_STEPS)
            #define PARALLAX_RAYMARCHING_SEARCH_STEPS 0
        #endif

        #if PARALLAX_RAYMARCHING_SEARCH_STEPS > 0
            for(int j = 0; j < PARALLAX_RAYMARCHING_SEARCH_STEPS; j++)
            {
                uvDelta *= 0.5;
                stepSize *= 0.5;

                if(stepHeight < surfaceHeight)
                {
                    uvOffset += uvDelta;
                    stepHeight += stepSize;
                }
                else
                {
                    uvOffset -= uvDelta;
                    stepHeight -= stepSize;
                }
                surfaceHeight = GetParallaxHeight(uv + uvOffset);
            }
        #elif defined(PARALLAX_RAYMARCHING_INTERPOLATE)
            float prevDifference = prevStepHeight - prevSurfaceHeight;
            float difference = surfaceHeight - stepHeight;
            float t = prevDifference / (prevDifference + difference);
            uvOffset = prevUVOffset - uvDelta * t;
        #endif

        return uvOffset;
    }

    void ApplyParallax (inout Interpolators i)
    {
        #if defined(_PARALLAX_MAP)
            i.tangentViewDir = normalize(i.tangentViewDir);

            #if !defined(PARALLAX_OFFSET_LIMITING)
                #if !defined(PARALLAX_BIAS)
                    #define PARALLAX_BIAS 0.42
                #endif
                i.tangentViewDir.xy /= (i.tangentViewDir.z + PARALLAX_BIAS); // bias is to reduce artifacts at shallow view angles
            #endif

            #if !defined(PARALLAX_FUNCTION)
                #define PARALLAX_FUNCTION ParallaxOffset
            #endif
            float2 uvOffset = PARALLAX_FUNCTION(i.uv.xy, i.tangentViewDir.xy);
            i.uv.xy += uvOffset;
            i.uv.zw += uvOffset * (_DetailTex_ST.xy / _MainTex_ST.xy);
        #endif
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

    UnityIndirect CreateIndirectLight (Interpolators i, float3 viewDir)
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
            envData.roughness = 1 - GetSmoothness(i);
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
            float occlusion = lerp(GetOcclusion(i), 1, GetDetailMask(i));
            indirectLight.diffuse *= occlusion;
            indirectLight.specular *= occlusion;

            #if defined(DEFERRED_PASS) && UNITY_ENABLE_REFLECTION_BUFFERS
                indirectLight.specular = 0;
            #endif
        #endif
        return indirectLight;
    }

    void InitializeFragmentNormal (inout Interpolators i, float secText, float2 roadUV, float roadContribution)
    {
        // float3 dpdx = ddx(i.worldPos); // screen-space derivative X
        // float3 dpdy = ddy(i.worldPos); // screen-space derivative Y
        // i.normal = normalize(cross(dpdy, dpdx)); // flat shading

        ////////// SECONDARY TEXTURE NORMAL
        float3 normal2 = UnpackScaleNormal(UNITY_SAMPLE_TEX2D(_NormalMap2, i.uv.zw), _BumpScale2);
        normal2 = lerp(float3(0, 0, 1), normal2, secText);
        ////////// ROAD NORMAL
        float3 roadNormal = UnpackScaleNormal(UNITY_SAMPLE_TEX2D(_RoadNormal, roadUV), _BumpScaleRoad);
        roadNormal = lerp(float3(0, 0, 1), roadNormal, roadContribution);
        ////////// MAIN TEXTURE NORMAL
        float3 tangentSpaceNormal = GetTangentSpaceNormal(i);
        tangentSpaceNormal = lerp(float3(0, 0, 1), tangentSpaceNormal, saturate(1 - secText - roadContribution));

        tangentSpaceNormal = BlendNormals(tangentSpaceNormal, BlendNormals(normal2, roadNormal));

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

    /// Variation of the smoothstep function with order 5
    /// https://en.wikipedia.org/wiki/Smoothstep#5th-order_equation
    float Smootherstep(float a, float b, float x)
    {
        x = clamp((x - a) / (b - a), 0.0, 1.0);
        return x * x * x * (x * (x * 6 - 15) + 10);
    }

    float SmootherstepUnclamped(float a, float b, float x)
    {
        x = (x - a) / (b - a);
        return x * x * x * (x * (x * 6 - 15) + 10);
    }

    /// sampleDistance x: delta X | y: delta Y
    float3 CalculateNormal (float l, float r, float t, float b, float normalStrength, float2 sampleDistance)
    {
        /// Adapted from: https://stackoverflow.com/questions/5281261/generating-a-normal-map-from-a-height-map
        float3 dx = float3(sampleDistance.x, (r - l) * normalStrength, 0);
        float3 dy = float3(0,                (t - b) * normalStrength, sampleDistance.y);
        return normalize(cross(dy, dx)); // dy CROSS dx because Unity is left handed
    }

    void CreateNormalAndTanget(inout VertexData v)
    {
        #if VERTEX_DISPLACEMENT
            const float3 offset = float3(-1, 0, 1);

            float l = GetDisplacement(v, _DisplacementMap_TexelSize.xy * offset.xy);
            float r = GetDisplacement(v, _DisplacementMap_TexelSize.xy * offset.zy);
            float t = GetDisplacement(v, _DisplacementMap_TexelSize.xy * offset.yz);
            float b = GetDisplacement(v, _DisplacementMap_TexelSize.xy * offset.yx);

            v.normal.xyz = CalculateNormal(l, r, t, b, _TerrainNormal, _DisplacementMap_TexelSize.xy * float2(2, 2));
            v.tangent.xyz = normalize(cross(v.normal.xyz, float3(0, 0, 1))); // Recalculate the tangent
        #endif
    }

    /////////////////////////////////////////////////////////////
    // Vertex Program
    /////////////////////////////////////////////////////////////
    InterpolatorsVertex vert (VertexData v)
    {
        InterpolatorsVertex i;
        UNITY_INITIALIZE_OUTPUT(InterpolatorsVertex, i); // used to hide a possible bug in the UNITY_TRANSFER_SHADOW macro
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, i);

        i.uv.xy = v.uv.xy;

        #if VERTEX_DISPLACEMENT
            float displacement = GetDisplacement(v, float2(0, 0));
            v.normal = normalize(v.normal);
            v.vertex.xyz += v.normal * displacement;
            CreateNormalAndTanget(v);
        #endif

        i.uv.xy = TRANSFORM_TEX(v.uv, _MainTex);
        i.uv.zw = TRANSFORM_TEX(v.uv, _DetailTex);

        i.pos = UnityObjectToClipPos(v.vertex);
        i.worldPos.xyz = mul(unity_ObjectToWorld, v.vertex);

        #if FOG_DEPTH
            i.worldPos.w = i.pos.z;
        #endif

        i.normal = UnityObjectToWorldNormal(v.normal);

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
        ComputeVertexLightColor(i);

        #if defined(_PARALLAX_MAP)
            #if defined(PARALLAX_SUPPORT_SCALED_DYNAMIC_BATCHING)
                v.tangent.xyz = normalize(v.tangent.xyz);
                v.normal = normalize(v.normal);
            #endif

            float3x3 objectToTangent = float3x3(
            v.tangent.xyz,
            cross(v.normal, v.tangent.xyz) * v.tangent.w,
            v.normal);
            i.tangentViewDir = mul(objectToTangent, ObjSpaceViewDir(v.vertex)); // not normalized yet
        #endif
        return i;
    }

    /////////////////////////////////////////////////////////////
    // Fragment Program
    /////////////////////////////////////////////////////////////
    FragmentOutput frag (Interpolators i)
    {
        UNITY_SETUP_INSTANCE_ID(i);
        #if defined(LOD_FADE_CROSSFADE)
            UnityApplyDitherCrossFade(i.vpos);
        #endif

        ApplyParallax(i);

        float alpha = GetAlpha(i);
        #if defined(_RENDERING_CUTOUT)
            clip(alpha - _Cutoff);
        #endif

        /////////////// ROAD
        float3 roadInfo, curvePoint;
        float roadDistance = GetRoadDistance(i.uv.xy / _MainTex_ST.xy, roadInfo, curvePoint);
        float roadContribution = GetRoadTextureContribution(roadDistance);

        float2 roadUV = GetRoadUV(i, roadInfo);
        /////////////// Secondary Texture
        float y = smoothstep(_Transition2.x, _Transition2.y, normalize(i.normal).y);
        float secText = saturate((1 - y) * _Transition2.z);
        //////////////////////

        InitializeFragmentNormal(i, secText, roadUV, 0);// roadContribution);
        float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos.xyz);
        float3 specularTint;
        float oneMinusReflectivity;

        float3 albedo = ALBEDO_FUNCTION(i);

        //////////////// SECONDARY TEXTURE
        albedo = lerp(albedo, UNITY_SAMPLE_TEX2D(_SecondaryTex, i.uv.zw).rgb, secText);
        //////////////// ROAD ALBEDO
        //albedo = lerp(albedo, UNITY_SAMPLE_TEX2D(_RoadTex, roadUV).rgb, roadContribution);
        albedo = float3(roadContribution, roadContribution, roadContribution);//lerp(albedo, float3(1, 0, 0), roadContribution);

        //float3 curvePoint = EvalCubicBezier(roadInfo.x, roadInfo.y);
        //float bezDisplacement = ((curvePoint.y - _MinMax.x) / (_MinMax.y - _MinMax.x)) * roadContribution;
        //albedo = float3(bezDisplacement, bezDisplacement, bezDisplacement);

        ////////////////////////

        albedo = DiffuseAndSpecularFromMetallic(albedo, GetMetallic(i), specularTint, oneMinusReflectivity);

        #if defined(_RENDERING_TRANSPARENT)
            albedo *= alpha;
            alpha = 1 - oneMinusReflectivity + alpha * oneMinusReflectivity;
        #endif

        float4 color = UNITY_BRDF_PBS(albedo, specularTint, oneMinusReflectivity, GetSmoothness(i), i.normal, viewDir,
        CreateLight(i), CreateIndirectLight(i, viewDir));
        color.rgb += GetEmission(i);
        #if defined(_RENDERING_FADE) || defined(_RENDERING_TRANSPARENT)
            color.a = alpha;
        #endif

        FragmentOutput output;
        #if defined(DEFERRED_PASS)
            #if !defined(UNITY_HDR_ON)
                color.rgb = exp2(-color.rgb);
            #endif
            output.gBuffer0.rgb = albedo;
            output.gBuffer0.a = lerp(GetOcclusion(i), 1, GetDetailMask(i));
            output.gBuffer1.rgb = specularTint;
            output.gBuffer1.a = GetSmoothness(i);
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