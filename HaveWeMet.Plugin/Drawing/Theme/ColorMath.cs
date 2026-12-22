using System;
using System.Numerics;

namespace HaveWeMet;

public static class ColorMath
{
    #region Methods

    public static bool AreColorsSimilar(Vector4 a, Vector4 b, float tolerance = 0.05f)
    {
        return Math.Abs(a.X - b.X) < tolerance &&
               Math.Abs(a.Y - b.Y) < tolerance &&
               Math.Abs(a.Z - b.Z) < tolerance;
    }

    public static float ColorToHue(Vector4 color)
    {
        var r = color.X;
        var g = color.Y;
        var b = color.Z;

        var min = Math.Min(r, Math.Min(g, b));
        var max = Math.Max(r, Math.Max(g, b));

        var delta = max - min;
        var hue = 0f;

        if (!(Math.Abs(delta) > float.Epsilon))
        {
            return hue;
        }

        if (Math.Abs(max - r) < float.Epsilon)
        {
            hue = (g - b) / delta;
        }
        else if (Math.Abs(max - g) < float.Epsilon)
        {
            hue = 2 + ((b - r) / delta);
        }
        else if (Math.Abs(max - b) < float.Epsilon)
        {
            hue = 4 + ((r - g) / delta);
        }

        return ((hue * 60) + 360) % 360;
    }

    #endregion
}
