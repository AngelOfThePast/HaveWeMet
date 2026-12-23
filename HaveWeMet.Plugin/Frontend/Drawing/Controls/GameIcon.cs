using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;

namespace HaveWeMet;

public static class GameIcon
{
    #region Drawing

    public static void Draw(uint icon_id, Vector2 min, float icon_size, float crop_share = 0f, bool is_mirrored = false)
    {
        var texture = Plugin.TextureProvider.GetFromGameIcon(new GameIconLookup(icon_id)).GetWrapOrEmpty();
        var square = new Vector2(icon_size, icon_size);
        var fittedSize = FittedSize(texture.Size, icon_size);
        var fittedMin = min + ((square - fittedSize) / 2f);
        var (left, right) = is_mirrored ? (1f - crop_share, crop_share) : (crop_share, 1f - crop_share);
        ImGui.GetWindowDrawList().AddImage(texture.Handle, fittedMin, fittedMin + fittedSize, new Vector2(left, crop_share), new Vector2(right, 1f - crop_share));
    }

    #endregion

    #region Layout

    private static Vector2 FittedSize(Vector2 texture_size, float side_length)
    {
        var hasSize = texture_size.X > 0 && texture_size.Y > 0;
        return hasSize ? texture_size * (side_length / Math.Max(texture_size.X, texture_size.Y)) : new Vector2(side_length, side_length);
    }

    #endregion
}
