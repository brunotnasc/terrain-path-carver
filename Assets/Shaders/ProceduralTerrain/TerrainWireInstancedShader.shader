// *************************************** //
// Author: Bruno Torres do Nascimento
// Last Modified: Jun 28 19
// *************************************** //

Shader "My Custom/Terrain Wireframe Instanced"
{
	Properties
	{
		/// Maps
		_HeightMap ("Height Map", 2D) = "white" {}
		_NormalMap ("Normal Map", 2D) = "bump" {}
		_DisplacementMap ("Displacement Map", 2D) = "black" {}
		_HeightStrength ("Height Strength", Range(0, 1)) = 1
		_NormalStrength ("Normal Strength", Range(0, 2)) = 1
		_NormalSampleDistance ("Normal Sample Distance", Range(0, 10)) = 1
		_DisplacementStrength ("Displacement Strength", Range(0, 1)) = 1
		_TerrainSize ("Terrain Size", Vector) = (0, 0, 0, 0)

		/// Textures

		_Emission ("Emission", Color) = (0, 0, 0)

		/// Road
		_RoadAlbedo ("Road Albedo", 2D) = "white" {}
		_RoadNormals ("Road Normals", 2D) = "bump" {}
		_RoadSmoothness ("Road Smoothness", 2D) = "black" {}
		_RoadMetallic ("Road Metallic", 2D) = "black" {}
		_RoadOcclusion ("Road Occlusion", 2D) = "black" {}
		_RoadBumpScale("Road Bump Scale", Range(0, 2)) = 1
		_RoadSmoothStr("Road Smoothness Strength", Range(0, 2)) = 1
		_RoadMetalStr("Road Metallic Strength", Range(0, 2)) = 1
		_RoadOcclusStr("Road Occlusion Strength", Range(0, 2)) = 1
		_RoadTint ("Road Tint", Color) = (1, 1, 1, 1)
		_RoadTransition ("Road Transition", Vector) = (0, 0, 0, 0)

		/// Ground
		_GroundAlbedo ("Ground Albedo", 2D) = "white" {}
		_GroundNormals ("Ground Normals", 2D) = "bump" {}
		_GroundSmoothness ("Ground Smoothness", 2D) = "black" {}
		_GroundMetallic ("Ground Metallic", 2D) = "black" {}
		_GroundOcclusion ("Ground Occlusion", 2D) = "black" {}
		_GroundBumpScale("Ground Bump Scale", Range(0, 2)) = 1
		_GroundSmoothStr("Ground Smoothness Strength", Range(0, 2)) = 1
		_GroundMetalStr("Ground Metallic Strength", Range(0, 2)) = 1
		_GroundOcclusStr("Ground Occlusion Strength", Range(0, 2)) = 1
		_GroundTint ("Ground Tint", Color) = (1, 1, 1, 1)
		_GroundTransition ("Ground Transition", Vector) = (0, 0, 0, 0)

		/// Slope
		_SlopeAlbedo ("Slope Albedo", 2D) = "white" {}
		_SlopeNormals ("Slope Normals", 2D) = "bump" {}
		_SlopeSmoothness ("Slope Smoothness", 2D) = "black" {}
		_SlopeMetallic ("Slope Metallic", 2D) = "black" {}
		_SlopeOcclusion ("Slope Occlusion", 2D) = "black" {}
		_SlopeBumpScale("Slope Bump Scale", Range(0, 2)) = 1
		_SlopeSmoothStr("Slope Smoothness Strength", Range(0, 2)) = 1
		_SlopeMetalStr("Slope Metallic Strength", Range(0, 2)) = 1
		_SlopeOcclusStr("Slope Occlusion Strength", Range(0, 2)) = 1
		_SlopeTint ("Slope Tint", Color) = (1, 1, 1, 1)
		_SlopeTransition ("Slope Transition", Vector) = (0, 0, 0, 0)

		/// Highland
		_HighlandAlbedo ("Highland Albedo", 2D) = "white" {}
		_HighlandNormals ("Highland Normals", 2D) = "bump" {}
		_HighlandSmoothness ("Highland Smoothness", 2D) = "black" {}
		_HighlandMetallic ("Highland Metallic", 2D) = "black" {}
		_HighlandOcclusion ("Highland Occlusion", 2D) = "black" {}
		_HighlandBumpScale("Highland Bump Scale", Range(0, 2)) = 1
		_HighlandSmoothStr("Highland Smoothness Strength", Range(0, 2)) = 1
		_HighlandMetalStr("Highland Metallic Strength", Range(0, 2)) = 1
		_HighlandOcclusStr("Highland Occlusion Strength", Range(0, 2)) = 1
		_HighlandTint ("Highland Tint", Color) = (1, 1, 1, 1)
		_HighlandTransition ("Highland Transition", Vector) = (0, 0, 0, 0)

		/// Road Carving
		_CarvingTransition ("Carving Transition", Vector) = (0, 0, 0, 0)
		_Carving ("Carving", Range(0.1, 1)) = 0.5
		_LateralSmoothing ("Lateral Smoothing", Range(0.1, 1)) = 0.5
		_CarvingEnabled ("Carving Enabled", Range(0, 1)) = 0.5

		/// Wireframe
		_WireframeColor ("Wireframe Color", Color) = (0, 0, 0)
		_WireframeSmoothing ("Wireframe Smoothing", Range(0, 10)) = 1
		_WireframeThickness ("Wireframe Thickness", Range(0, 10)) = 1

		/// Contour Lines
		_ContourThickness ( "Thickness", Range(0, 20)) = 1
		_ContourFade ( "Fade", Range(0, 1)) = 1
		_ContourFadeDistance ( "Fade Distance", Float) = 1000
		_ContourColor1m    ("Color Line 1m",     Color) = (1, 1, 1, 1)
		_ContourColor10m   ("Color Line 10m",    Color) = (1, 1, 1, 1)
		_ContourColor100m  ("Color Line 100m",   Color) = (1, 1, 1, 1)
		_ContourColor1000m ("Color Line 1000m",  Color) = (1, 1, 1, 1)

		/// Triplanar Mapping
		// _BlendOffset ("Blend Offset", Range(0, 0.5)) = 0.25
		// _BlendExponent ("Blend Exponent", Range(1, 8)) = 2
		// _BlendHeightStrength ("Blend Height Strength", Range(0, 0.99)) = 0.5

		/// Debug
		_DebugSwitch ("Debug Switch", Float) = 0
		_DebugSlider1 ("Debug Slider 1", Range(0, 2)) = 0.5
		_DebugSlider2 ("Debug Slider 2", Range(0, 2)) = 0.5
		_DebugSlider3 ("Debug Slider 3", Range(0, 10)) = 0.5

		// _MainTex ("Albedo", 2D) = "white" {}

		// _SecondaryTex ("Secondary Texture", 2D) = "white" {}
		// [NoScaleOffset] _NormalMap2 ("Secondary Normals", 2D) = "bump" {}
		// _BumpScale2 ("Secondary Bump Scale", Float) = 1
		// _Transition2 ("Secondary Transition", Vector) = (0, 0, 0, 0)

		// _RoadTex ("Road", 2D) = "white" {}
		// [NoScaleOffset] _RoadNormal ("Road Normal", 2D) = "bump" {}
		// _BumpScaleRoad ("Road Bump Scale", Float) = 1
		// _RoadTransition ("Road Transition", Vector) = (0, 0, 0, 0)

		// [NoScaleOffset] _NormalMap ("Normals", 2D) = "bump" {}
		// _BumpScale ("Bump Scale", Float) = 1

		// _TerrainNormal ("Terrain Normal", Float) = 1

		// [NoScaleOffset] _MetallicMap ( "Metallic", 2D) = "white" {}
		// [Gamma] _Metallic ("Metallic", Range(0, 1)) = 0
		// _Smoothness ("Smoothness", Range(0, 1)) = 0.5

		// _DetailTex ("Detail Albedo", 2D) = "gray" {}
		// [NoScaleOffset] _DetailNormalMap ("Detail Normals", 2D) = "bump" {}
		// _DetailBumpScale ("Detail Bump Scale", Float) = 1

		// [NoScaleOffset] _EmissionMap ("Emission", 2D) = "black" {}
		// _Emission ("Emission", Color) = (0, 0, 0)

		// [NoScaleOffset] _ParallaxMap ("Parallax", 2D) = "black" {}
		// _ParallaxStrength ("Parallax Strength", Range(0, 1)) = 0

		// [NoScaleOffset] _OcclusionMap ("Occlusion", 2D) = "white" {}
		// _OcclusionStrength ("Occlusion Strength", Range(0, 1)) = 1

		// [NoScaleOffset] _DetailMask ("Detail Mask", 2D) = "white" {}

		// _Slider1 ("Slider 1", Range(0, 2)) = 0.5
		// _Slider2 ("Slider 2", Range(0, 2)) = 0.5
		// _Slider3 ("Slider 3", Range(0, 10)) = 0.5

		// _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5

		// _Carving ("Carving", Range(0.1, 1)) = 0.5
		// _LateralSmoothing ("Lateral Smoothing", Range(0.1, 1)) = 0.5

		// _WireframeColor ("Wireframe Color", Color) = (0, 0, 0)
		// _WireframeSmoothing ("Wireframe Smoothing", Range(0, 10)) = 1
		// _WireframeThickness ("Wireframe Thickness", Range(0, 10)) = 1

		// _TessellationUniform ("Tessellation Uniform", Range(1, 64)) = 1
		// _TessellationEdgeLength ("Tessellation Edge Length", Range(5, 100)) = 50

		// [HideInInspector] _SrcBlend ("_SrcBlend", Float) = 1
		// [HideInInspector] _DstBlend ("_DstBlend", Float) = 0
		// [HideInInspector] _ZWrite ("_ZWrite", Float) = 1
	}

	CustomEditor "ProceduralTerrainShaderGUI"
	
	CGINCLUDE

	#define BINORMAL_PER_FRAGMENT // calculates the binormal vector in the fragment program
	//#define FOG_DISTANCE // uses the distance from the camera to the fragmente, otherwise uses the fragment depth

	ENDCG

	SubShader
	{
		Pass
		{
			Tags {"LightMode"="Deferred"}

			CGPROGRAM

			#pragma target 4.6
			#pragma exclude_renderers nomrt

			// #pragma shader_feature _METALLIC_MAP
			// #pragma shader_feature _ _SMOOTHNESS_ALBEDO _SMOOTHNESS_METALLIC
			// #pragma shader_feature _NORMAL_MAP
			// #pragma shader_feature _PARALLAX_MAP
			// #pragma shader_feature _OCCLUSION_MAP
			// #pragma shader_feature _EMISSION_MAP
			// #pragma shader_feature _DETAIL_MASK
			// #pragma shader_feature _DETAIL_ALBEDO_MAP
			// #pragma shader_feature _DETAIL_NORMAL_MAP

			#pragma shader_feature _ _NORMAL_PER_FRAGMENT _FLAT_SHADING
			#pragma shader_feature _ _WIREFRAME_FLAT _WIREFRAME_SMOOTH
			#pragma shader_feature _ _CONTOUR_1 _CONTOUR_10 _CONTOUR_100 _CONTOUR_1000 _CONTOUR_1_10_100_1000

			#pragma multi_compile _ SHADOWS_SCREEN
			#pragma multi_compile_prepassfinal
			#pragma multi_compile_instancing
			#pragma instancing_options maxcount:200 force_same_maxcount_for_gl procedural:terrain_instancing_setup

			#pragma vertex terrainVert
			#pragma fragment terrainFrag
			#pragma geometry geom

			#define DEFERRED_PASS
			
			#include "Wireframe.cginc"

			ENDCG
		}

		Pass
		{
			Tags {"LightMode"="ShadowCaster"}

			CGPROGRAM

			#pragma target 4.6

			#pragma multi_compile_shadowcaster
			#pragma multi_compile_instancing
			#pragma instancing_options maxcount:200 force_same_maxcount_for_gl procedural:terrain_instancing_setup

			#pragma vertex shadowsVert
			#pragma fragment shadowsFrag

			#include "TerrainShadows.cginc"

			ENDCG
		}
	}
}
