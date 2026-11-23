using UnityEngine;

namespace ClutterHunt
{
    public static class SettingsRailEasing
    {
        // CSS cubic-bezier(.2, 1.5, .4, 1): solve x before evaluating its overshooting y.
        public static float Evaluate(float time)
        {
            if (time <= 0) return 0;
            if (time >= 1) return 1;
            var u = time;
            for (var i = 0; i < 6; i++)
            {
                var error = Cubic(u, .2f, .4f) - time;
                if (Mathf.Abs(error) < .00001f) break;
                var m = 1 - u;
                var derivative = 3 * m * m * .2f + 6 * m * u * .2f + 3 * u * u * .6f;
                u = Mathf.Clamp01(u - error / derivative);
            }
            return Cubic(u, 1.5f, 1);
        }
        private static float Cubic(float u, float a, float b)
        {
            var m = 1 - u;
            return 3 * m * m * u * a + 3 * m * u * u * b + u * u * u;
        }
    }
}
