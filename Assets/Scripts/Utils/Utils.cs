using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Utils
{
    public static class Utils
    {
        public static float Smootherstep(float a, float b, float v)
        {
            float x = Mathf.Clamp01((v - a) / (b - a));
            return x * x * x * (x * (x * 6f - 15f) + 10f);
        }

        public static float Smoothstep(float a, float b, float v)
        {
            float x = Mathf.Clamp01((v - a) / (b - a));
            return x * x * (3f - 2f * x);
        }
    }
}