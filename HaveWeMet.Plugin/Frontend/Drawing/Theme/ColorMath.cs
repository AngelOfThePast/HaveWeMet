using System;
using System.Numerics;

namespace HaveWeMet;

public static class ColorMath
{
    #region Answers

    public static bool AreSimilar(Vector4 first, Vector4 second, float tolerance = 0.05f)
    {
        return Math.Abs(first.X - second.X) < tolerance && Math.Abs(first.Y - second.Y) < tolerance && Math.Abs(first.Z - second.Z) < tolerance;
    }

    public static float Hue(Vector4 color)
    {
        var (red, green, blue) = (color.X, color.Y, color.Z);
        var brightest = Math.Max(red, Math.Max(green, blue));
        var spread = brightest - Math.Min(red, Math.Min(green, blue));
        var hue = 0f;
        if (spread > float.Epsilon && brightest == red)
        {
            hue = (green - blue) / spread;
        }
        else if (spread > float.Epsilon && brightest == green)
        {
            hue = 2 + ((blue - red) / spread);
        }
        else if (spread > float.Epsilon)
        {
            hue = 4 + ((red - green) / spread);
        }

        return ((hue * 60) + 360) % 360;
    }

    #endregion
}
