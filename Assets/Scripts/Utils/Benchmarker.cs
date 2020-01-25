using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Utils;

public static class Benchmarker
{
    public struct Results
    {
        public readonly long totalMilliseconds;
        public readonly long averageMilliseconds;
        public readonly int iterations;

        public Results(Stopwatch sw, int iterations)
        {
            totalMilliseconds = sw.ElapsedMilliseconds;
            averageMilliseconds = sw.ElapsedMilliseconds / iterations;
            this.iterations = iterations;
        }
    }

    public static Results MeasureBaking(int iterations, PathBaker.BakeArgs args)
    {
        iterations = Mathf.Clamp(iterations, 1, 1000);
        Stopwatch sw = new Stopwatch();
        for (int i = 0; i <= iterations; i++)
        {
            if (i == 1) sw.Start();
            PathBaker.Bake(args, false);
        }
        sw.Stop();
        return new Results(sw, iterations);
    }
}
