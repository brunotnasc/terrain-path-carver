using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

public static class Benchmarker
{
    private static bool foldout = true;
    private static int iterations = 1;

    public struct Task
    {
        public readonly GUIContent content;
        public readonly System.Action action;

        public Task(GUIContent content, System.Action action)
        {
            this.content = content;
            this.action = action;
        }
    }

    public struct Results
    {
        public readonly long totalMilliseconds;
        public readonly long averageMilliseconds;
        public readonly int iterations;
        public readonly Task task;

        public Results(Stopwatch sw, int iterations, Task task)
        {
            totalMilliseconds = sw.ElapsedMilliseconds;
            averageMilliseconds = sw.ElapsedMilliseconds / iterations;
            this.iterations = iterations;
            this.task = task;
        }
    }


    private static Results Run(int iterations, Task task)
    {
        iterations = Mathf.Clamp(iterations, 1, 1000);

        //UnityEngine.Debug.Log("Running " + iterations + "iterations...");

        Stopwatch sw = new Stopwatch();
        for (int i = 0; i <= iterations; i++)
        {
            if (i == 1) sw.Start();
            task.action();
        }

        sw.Stop();

        //UnityEngine.Debug.Log("Benchmark finished.");

        return new Results(sw, iterations, task);
    }

    public static void DrawGUI(Task[] tasks)
    {
        foldout = GUIUtils.DoSectionTitle(foldout, "Benchmark");
        if (foldout)
        {

            GUIUtils.DoIntField(
                new GUIContent("Iterations:", "Number of times the measured task is executed."),
                ref iterations, GUIUtils.Slider(1, 100, 5));

            GUILayout.Space(5);
            foreach (Task t in tasks)
            {
                GUIUtils.DoButton(t.content, null, () => Run(iterations, t));
            }

            //{
            //    bool guiEnabled = GUI.enabled; /// Save
            //    GUI.enabled = pathEditor.currentPath == null;
            //    GUIUtils.DoButton(createPathKey.ToString() + ": Create New Path", null, CreatePath);
            //    GUI.enabled = guiEnabled; /// Restore
            //}

            //GUIUtils.DoButton(
            //    new GUIContent(bakePathsKey.ToString() + ": Bake All Active Paths", "Converts all Bézier curves to quadratic and fills the Displacement Map."),
            //    null, BakeAll);
            //GUIUtils.DoButton(
            //    new GUIContent(resetDisplacementKey.ToString() + ": Reset Displacement Map", "Clears the Displacement Map."),
            //    null, ResetDisplacement);

            //{
            //    GUILayout.BeginHorizontal();
            //    GUILayout.Label("Directory:");
            //    pathsExportPath = GUILayout.TextField(pathsExportPath);

            //    GUIUtils.DoButton(
            //        new GUIContent("Export Paths", "Save all paths to a JSON file (ignores the path being created, if there is one)."),
            //        null, () => ExportPaths(pathsExportPath));

            //    GUIUtils.DoButton(
            //        new GUIContent("Load Paths", "Load paths from JSON file (deletes existing paths before loading)."),
            //        null, () => LoadPaths(pathsExportPath));

            //    GUILayout.EndHorizontal();
            //}

            //DoPaths();
        }
    }
}
