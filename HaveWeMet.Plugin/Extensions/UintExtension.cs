using System.Numerics;

namespace HaveWeMet;

public static class UintExtensions
{
    #region Methods

    public static Vector4 ToVector4(this uint col)
    {
        const float inv255 = 1 / 255f;
        return new Vector4(
            (col >> 24 & 255) * inv255,
            (col >> 16 & 255) * inv255,
            (col >> 8 & 255) * inv255,
            (col & 255) * inv255);
    }

    #endregion
}
