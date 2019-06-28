// *************************************** //
// Author: Bruno Torres do Nascimento
// Last Modified: Jun 28 19
// *************************************** //

Shader "My Custom/Terrain Wireframe Instanced"
{
	Properties
	{
		_Color ("Tint", Color) = (1, 1, 1, 1)
		_MainTex ("Albedo", 2D) = "white" {}

		_SecondaryTex ("Secondary Texture", 2D) = "white" {}
		[NoScaleOffset] _NormalMap2 ("Secondary Normals", 2D) = "bump" {}
		_BumpScale2 ("Secondary Bump Scale", Float) = 1
		_Transition2 ("Secondary Transition", Vector) = (0, 0, 0, 0)

		_RoadTex ("Road", 2D) = "white" {}
		[NoScaleOffset] _RoadNormal ("Road Normal", 2D) = "bump" {}
		_BumpScaleRoad ("Road Bump Scale", Float) = 1
		_RoadTransition ("Road Transition", Vector) = (0, 0, 0, 0)

		[NoScaleOffset] _NormalMap ("Normals", 2D) = "bump" {}
		_BumpScale ("Bump Scale", Float) = 1

		_TerrainNormal ("Terrain Normal", Float) = 1

		[NoScaleOffset] _MetallicMap ( "Metallic", 2D) = "white" {}
		[Gamma] _Metallic ("Metallic", Range(0, 1)) = 0
		_Smoothness ("Smoothness", Range(0, 1)) = 0.5

		_DetailTex ("Detail Albedo", 2D) = "gray" {}
		[NoScaleOffset] _DetailNormalMap ("Detail Normals", 2D) = "bump" {}
		_DetailBumpScale ("Detail Bump Scale", Float) = 1

		[NoScaleOffset] _EmissionMap ("Emission", 2D) = "black" {}
		_Emission ("Emission", Color) = (0, 0, 0)

		[NoScaleOffset] _ParallaxMap ("Parallax", 2D) = "black" {}
		_ParallaxStrength ("Parallax Strength", Range(0, 1)) = 0

		[NoScaleOffset] _OcclusionMap ("Occlusion", 2D) = "white" {}
		_OcclusionStrength ("Occlusion Strength", Range(0, 1)) = 1

		[NoScaleOffset] _DetailMask ("Detail Mask", 2D) = "white" {}

		_Slider1 ("Slider 1", Range(0, 2)) = 0.5
		_Slider2 ("Slider 2", Range(0, 2)) = 0.5
		_Slider3 ("Slider 3", Range(0, 10)) = 0.5

		_Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5

		_Carving ("Carving", Range(0.1, 1)) = 0.5
		_LateralSmoothing ("Lateral Smoothing", Range(0.1, 1)) = 0.5

		_WireframeColor ("Wireframe Color", Color) = (0, 0, 0)
		_WireframeSmoothing ("Wireframe Smoothing", Range(0, 10)) = 1
		_WireframeThickness ("Wireframe Thickness", Range(0, 10)) = 1

		_TessellationUniform ("Tessellation Uniform", Range(1, 64)) = 1
		_TessellationEdgeLength ("Tessellation Edge Length", Range(5, 100)) = 50

		[HideInInspector] _SrcBlend ("_SrcBlend", Float) = 1
		[HideInInspector] _DstBlend ("_DstBlend", Float) = 0
		[HideInInspector] _ZWrite ("_ZWrite", Float) = 1
	}

	//CustomEditor "MyLightingShaderGUI"
	
	CGINCLUDE

	#define BINORMAL_PER_FRAGMENT // calculates the binormal vector in the fragment program
	//#define FOG_DISTANCE // uses the distance from the camera to the fragmente, otherwise uses the fragment depth

	//#define VERTEX_DISPLACEMENT
	//#define _WIREFRAME_SMOOTH
	//#define _NORMAL_PER_FRAGMENT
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
			#pragma shader_feature _ _NORMAL_PER_FRAGMENT _FLAT_SHADING // defaults to _NORMAL_PER_VERTEX
			#pragma shader_feature _ _WIREFRAME_FLAT _WIREFRAME_SMOOTH

			#pragma multi_compile _ SHADOWS_SCREEN
			#pragma multi_compile_prepassfinal
			#pragma multi_compile_instancing
			#pragma instancing_options maxcount:100 force_same_maxcount_for_gl procedural:terrain_instancing_setup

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
			#pragma instancing_options maxcount:100 force_same_maxcount_for_gl procedural:terrain_instancing_setup

			#pragma vertex shadowsVert
			#pragma fragment shadowsFrag

			#include "TerrainShadows.cginc"

			ENDCG
		}
	}
}
