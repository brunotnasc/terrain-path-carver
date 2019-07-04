using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// ************************************************** ///
/// Autor: Bruno Torres do Nascimento
/// bruno.t.nasc@gmail.com | brunotn@inf.ufsm.br
/// 
/// Last update: Jul 01 2019
/// ************************************************** ///

public class ProceduralTerrainShaderGUI : ShaderGUI
{
    enum ContourLines
    {
        Disabled, Contour_1m, Contour_10m, Contour_100m, Contour_1000m, Contour_1_10_100_1000m
    }

    enum DebugOptions
    {
        Disabled, Normals, Heightmap, Splatmap, DistanceField, VFContribution, VFRaw
    }

    enum NormalMode
    {
        PerVertex, PerFragment, Flat
    }

    enum WireframeMode
    {
        Disabled, Flat, Smooth
    }

    Material target;
    MaterialEditor editor;
    MaterialProperty[] properties;

    public override void OnGUI(MaterialEditor editor, MaterialProperty[] properties)
    {
        this.target = editor.target as Material;
        this.editor = editor;
        this.properties = properties;

        if (target.HasProperty("_WireframeColor"))
        {
            DoWireframe();
        }
        DoMaps();
        DoTerrainNormalsMode();
        DoCarving();
        DoTextureGroups();
        DoContourLines();
        DoDebug();
    }

    void DoWireframe()
    {
        GUILayout.Label("Wireframe", EditorStyles.boldLabel);
        EditorGUI.indentLevel += 2;
        WireframeMode mode = WireframeMode.Disabled;
        if (IsKeywordEnabled("_WIREFRAME_FLAT"))
        {
            mode = WireframeMode.Flat;
        }
        else if (IsKeywordEnabled("_WIREFRAME_SMOOTH"))
        {
            mode = WireframeMode.Smooth;
        }
        EditorGUI.BeginChangeCheck();
        mode = (WireframeMode)EditorGUILayout.EnumPopup(MakeLabel("Mode"), mode);
        if (EditorGUI.EndChangeCheck())
        {
            RecordAction("Wireframe Mode");
            SetKeyword("_WIREFRAME_FLAT", mode == WireframeMode.Flat);
            SetKeyword("_WIREFRAME_SMOOTH", mode == WireframeMode.Smooth);
        }

        if (mode != WireframeMode.Disabled)
        {
            editor.ShaderProperty(FindProperty("_WireframeColor"), MakeLabel("Color"));
            editor.ShaderProperty(FindProperty("_WireframeSmoothing"), MakeLabel("Smoothing", "In screen space."));
            editor.ShaderProperty(FindProperty("_WireframeThickness"), MakeLabel("Thickness", "In screen space."));
        }
        EditorGUI.indentLevel -= 2;
    }

    void DoMaps()
    {
        GUILayout.Label("Terrain Maps", EditorStyles.boldLabel);

        MaterialProperty heightTex = FindProperty("_HeightMap");
        MaterialProperty normalTex = FindProperty("_NormalMap");
        MaterialProperty displacementTex = FindProperty("_DisplacementMap");

        MaterialProperty heightStr = FindProperty("_HeightStrength");
        MaterialProperty normalStr = FindProperty("_NormalStrength");
        MaterialProperty displacementStr = FindProperty("_DisplacementStrength");
        MaterialProperty terrainSize = FindProperty("_TerrainSize");

        editor.ShaderProperty(terrainSize, MakeLabel(terrainSize));
        editor.TexturePropertySingleLine(MakeLabel(heightTex), heightTex, heightStr);
        //editor.TextureScaleOffsetProperty(heightTex);
        editor.TexturePropertySingleLine(MakeLabel(normalTex), normalTex, normalStr);
        //editor.TextureScaleOffsetProperty(normalTex);
        editor.TexturePropertySingleLine(MakeLabel(displacementTex), displacementTex, displacementStr);
        //editor.TextureScaleOffsetProperty(displacementTex);
    }

    void DoTerrainNormalsMode()
    {
        GUILayout.Label("Terrain Normals", EditorStyles.boldLabel);
        NormalMode mode = NormalMode.PerVertex;
        if (IsKeywordEnabled("_NORMAL_PER_FRAGMENT"))
        {
            mode = NormalMode.PerFragment;
        }
        else if (IsKeywordEnabled("_FLAT_SHADING"))
        {
            mode = NormalMode.Flat;
        }
        MaterialProperty sampleDistance = FindProperty("_NormalSampleDistance");
        EditorGUI.BeginChangeCheck();
        mode = (NormalMode)EditorGUILayout.EnumPopup(MakeLabel("Mode"), mode);
        editor.ShaderProperty(sampleDistance, MakeLabel(sampleDistance));
        if (EditorGUI.EndChangeCheck())
        {
            RecordAction("Terrain Normal Mode");
            SetKeyword("_NORMAL_PER_FRAGMENT", mode == NormalMode.PerFragment);
            SetKeyword("_FLAT_SHADING", mode == NormalMode.Flat);
        }
    }

    bool unfoldRoad = true;
    bool unfoldGround = true;
    bool unfoldSlope = true;
    bool unfoldHighland = true;

    void DoCarving()
    {
        GUILayout.Label("Carving Configuration", EditorStyles.boldLabel);
        MaterialProperty transition = FindProperty("_CarvingTransition");
        MaterialProperty carving = FindProperty("_Carving");
        MaterialProperty smoothing = FindProperty("_LateralSmoothing");
        MaterialProperty enabled = FindProperty("_CarvingEnabled");

        enabled.floatValue = GUILayout.Toggle(enabled.floatValue > 0 ? true : false, MakeLabel(enabled)) ? 1 : 0;
        editor.ShaderProperty(transition, MakeLabel(transition));
        editor.ShaderProperty(carving, MakeLabel(carving));
        editor.ShaderProperty(smoothing, MakeLabel(smoothing));
    }

    void DoTextureGroups()
    {
        GUILayout.Label("Terrain Textures", EditorStyles.boldLabel);

        DoGroupVariables("Road", ref unfoldRoad);
        DoGroupVariables("Ground", ref unfoldGround);
        DoGroupVariables("Slope", ref unfoldSlope);
        DoGroupVariables("Highland", ref unfoldHighland);
    }

    void DoGroupVariables(string groupName, ref bool unfold)
    {
        unfold = EditorGUILayout.Foldout(unfold, groupName, true);

        if (!unfold) return;

        GUILayout.Label(groupName + " Attributes", EditorStyles.boldLabel);
        MaterialProperty albedo = FindProperty("_" + groupName + "Albedo");
        MaterialProperty normals = FindProperty("_" + groupName + "Normals");
        MaterialProperty smoothness = FindProperty("_" + groupName + "Smoothness");
        MaterialProperty metallic = FindProperty("_" + groupName + "Metallic");
        MaterialProperty occlusion = FindProperty("_" + groupName + "Occlusion");
        MaterialProperty bumpScale = FindProperty("_" + groupName + "BumpScale");
        MaterialProperty smoothStr = FindProperty("_" + groupName + "SmoothStr");
        MaterialProperty metalStr = FindProperty("_" + groupName + "MetalStr");
        MaterialProperty occlusStr = FindProperty("_" + groupName + "OcclusStr");
        MaterialProperty tint = FindProperty("_" + groupName + "Tint");
        MaterialProperty transition = FindProperty("_" + groupName + "Transition");

        editor.TexturePropertySingleLine(MakeLabel(albedo), albedo, tint);
        editor.TexturePropertySingleLine(MakeLabel(normals), normals, bumpScale);
        editor.TexturePropertySingleLine(MakeLabel(smoothness), smoothness, smoothStr);
        editor.TexturePropertySingleLine(MakeLabel(metallic), metallic, metalStr);
        editor.TexturePropertySingleLine(MakeLabel(occlusion), occlusion, occlusStr);
        editor.TextureScaleOffsetProperty(albedo);
        editor.ShaderProperty(transition, MakeLabel(transition));
    }

    void DoContourLines()
    {
        GUILayout.Label("Contour Lines Options", EditorStyles.boldLabel);

        ContourLines mode = ContourLines.Disabled;
        if (IsKeywordEnabled("_CONTOUR_1"))
        {
            mode = ContourLines.Contour_1m;
        }
        else if (IsKeywordEnabled("_CONTOUR_10"))
        {
            mode = ContourLines.Contour_10m;
        }
        else if (IsKeywordEnabled("_CONTOUR_100"))
        {
            mode = ContourLines.Contour_100m;
        }
        else if (IsKeywordEnabled("_CONTOUR_1000"))
        {
            mode = ContourLines.Contour_1000m;
        }
        else if (IsKeywordEnabled("_CONTOUR_1_10_100_1000"))
        {
            mode = ContourLines.Contour_1_10_100_1000m;
        }
        MaterialProperty contourFade = FindProperty("_ContourFade");
        MaterialProperty contourFadeDistance = FindProperty("_ContourFadeDistance");
        MaterialProperty contourThickness = FindProperty("_ContourThickness");
        EditorGUI.BeginChangeCheck();
        mode = (ContourLines)EditorGUILayout.EnumPopup(MakeLabel("Contour Line Mode"), mode);
        if (EditorGUI.EndChangeCheck())
        {
            RecordAction("Contour Line Mode");
            SetKeyword("_CONTOUR_1", mode == ContourLines.Contour_1m);
            SetKeyword("_CONTOUR_10", mode == ContourLines.Contour_10m);
            SetKeyword("_CONTOUR_100", mode == ContourLines.Contour_100m);
            SetKeyword("_CONTOUR_1000", mode == ContourLines.Contour_1000m);
            SetKeyword("_CONTOUR_1_10_100_1000", mode == ContourLines.Contour_1_10_100_1000m);
        }

        if (mode != ContourLines.Disabled)
        {
            editor.ShaderProperty(contourThickness, MakeLabel(contourThickness));
            contourFade.floatValue = EditorGUILayout.Toggle(MakeLabel(contourFade), contourFade.floatValue > 0.5f ? true : false) ? 1f : 0f;
            if (contourFade.floatValue > 0f)
            {
                editor.ShaderProperty(contourFadeDistance, MakeLabel(contourFadeDistance));
            }

            /// Colors
            {
                EditorGUILayout.Space();
                if (mode == ContourLines.Contour_1_10_100_1000m || mode == ContourLines.Contour_1m)
                    ColorProperty("_ContourColor1m");
                if (mode == ContourLines.Contour_1_10_100_1000m || mode == ContourLines.Contour_10m)
                    ColorProperty("_ContourColor10m");
                if (mode == ContourLines.Contour_1_10_100_1000m || mode == ContourLines.Contour_100m)
                    ColorProperty("_ContourColor100m");
                if (mode == ContourLines.Contour_1_10_100_1000m || mode == ContourLines.Contour_1000m)
                    ColorProperty("_ContourColor1000m");
            }
        }
    }

    void DoDebug()
    {
        GUILayout.Label("Debug Options", EditorStyles.boldLabel);
        MaterialProperty debugSwitch = FindProperty("_DebugSwitch");
        MaterialProperty slider1 = FindProperty("_DebugSlider1");
        MaterialProperty slider2 = FindProperty("_DebugSlider2");
        MaterialProperty slider3 = FindProperty("_DebugSlider3");
        //MaterialProperty carving = FindProperty("_Carving");
        //MaterialProperty lateralSmoothing = FindProperty("_LateralSmoothing");

        bool toggleValue = debugSwitch.floatValue > 0 ? true : false;
        toggleValue = GUILayout.Toggle(toggleValue, MakeLabel(debugSwitch));
        debugSwitch.floatValue = toggleValue ? 1 : 0;

        editor.ShaderProperty(slider1, MakeLabel(slider1));
        editor.ShaderProperty(slider2, MakeLabel(slider2));
        editor.ShaderProperty(slider3, MakeLabel(slider3));
        //editor.ShaderProperty(carving, MakeLabel(carving));
        //editor.ShaderProperty(lateralSmoothing, MakeLabel(lateralSmoothing));
    }

    void ColorProperty(string propertyName)
    {
        MaterialProperty property = FindProperty(propertyName);
        editor.ShaderProperty(property, MakeLabel(property));
    }

    MaterialProperty FindProperty(string name)
    {
        return FindProperty(name, properties);
    }

    void SetKeyword(string keyword, bool state)
    {
        if (state)
        {
            foreach (Material m in editor.targets)
            {
                m.EnableKeyword(keyword);
            }
        }
        else
        {
            foreach (Material m in editor.targets)
            {
                m.DisableKeyword(keyword);
            }
        }
    }

    bool IsKeywordEnabled(string keyword)
    {
        return target.IsKeywordEnabled(keyword);
    }

    void RecordAction(string label)
    {
        editor.RegisterPropertyChangeUndo(label);
    }

    static GUIContent staticLabel = new GUIContent();

    static GUIContent MakeLabel(string label, string tooltip = null)
    {
        staticLabel.text = label;
        staticLabel.tooltip = tooltip;
        return staticLabel;
    }

    static GUIContent MakeLabel(MaterialProperty property, string tooltip = null)
    {
        staticLabel.text = property.displayName;
        staticLabel.tooltip = tooltip;
        return staticLabel;
    }
}
