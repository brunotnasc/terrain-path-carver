using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Utils;

public static class Benchmarker
{
    public struct Results
    {
        public readonly string label;
        public readonly double totalMilliseconds;
        public readonly double averageMilliseconds;
        public readonly int iterations;

        public Results(int iterations, string label, long elapsedNanoseconds)
        {
            totalMilliseconds = elapsedNanoseconds / 1000.0;
            averageMilliseconds = totalMilliseconds / iterations;
            this.iterations = iterations;
            this.label = label;
        }
    }

    public static Results Bake(int iterations, int kernel, int x, int y)
    {
        iterations = Mathf.Clamp(iterations, 1, 1000);

        const string SampleLabel = "Bake_Dispatch";
        UnityEngine.Profiling.Profiler.SetAreaEnabled(UnityEngine.Profiling.ProfilerArea.GPU, true);
        //UnityEngine.Profiling.Recorder recorder = UnityEngine.Profiling.Recorder.Get(SampleLabel);
        //recorder.enabled = true;

        //PathBaker.PrepareForDispatch(args, out int kernel, out int x, out int y);
        for (int i = 0; i <= iterations; i++)
        {
            if (i == 1) /// Skips the first execution so JIT can kick in.
            {
                UnityEngine.Profiling.Profiler.BeginSample(SampleLabel);
            }
            PathBaker.Dispatch(kernel, x, y);
        }
        UnityEngine.Profiling.Profiler.EndSample();

        return new Results(iterations, SampleLabel, 0);
    }
}
