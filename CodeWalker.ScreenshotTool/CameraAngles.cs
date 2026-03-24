using System;
using System.Collections.Generic;

namespace CodeWalker.ScreenshotTool
{
    public static class CameraAngles
    {
        public static readonly Dictionary<string, (float Azimuth, float Elevation)> Angles = new Dictionary<string, (float, float)>
        {
            { "front",   ((float)Math.PI,        0.2f) },
            { "side",    ((float)(Math.PI / 2.0), 0.2f) },
            { "rear",    (0f,                     0.2f) },
            { "top",     ((float)Math.PI,         1.5f) },
            { "quarter", ((float)(0.75 * Math.PI), 0.5f) },
        };

        public static readonly string[] AllNames = { "front", "side", "rear", "top", "quarter" };

        public static float ComputeDistance(float boundingSphereRadius)
        {
            return Math.Max(0.01f, boundingSphereRadius) * 1.6f;
        }

        public static string[] ParseAngles(string anglesArg)
        {
            if (string.IsNullOrEmpty(anglesArg) || anglesArg == "all")
                return AllNames;

            var parts = anglesArg.Split(',');
            var result = new List<string>();
            foreach (var part in parts)
            {
                var name = part.Trim().ToLowerInvariant();
                if (name == "all")
                    return AllNames;
                if (!Angles.ContainsKey(name))
                    throw new ArgumentException($"Unknown angle '{name}'. Valid: front, side, rear, top, quarter, all");
                result.Add(name);
            }
            return result.ToArray();
        }
    }
}
