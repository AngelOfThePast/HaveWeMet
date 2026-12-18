using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using HaveWeMet.Domain;

namespace HaveWeMet.Windows.Components;

public static class UldIcon
{
    #region Fields

    public const uint Footsteps = 1;
    public const uint Travel = 2;
    private const float HighResolutionScale = 2f;
    private const string TeleportTexture = "ui/uld/Teleport_hr1.tex";
    private const string MainCommandTexture = "ui/uld/MainCommand_Icon_hr1.tex";
    private static readonly Dictionary<uint, Part> Parts = new()
    {
        [Footsteps] = new Part(TeleportTexture, 205, 41, 32),
        [Travel] = new Part(MainCommandTexture, 128, 0, 32),
    };

    #endregion

    #region Methods

    public static void Draw(uint iconId, Vector2 min, float size)
    {
        if (Parts.TryGetValue(iconId, out var part))
        {
            DrawPart(part.TexturePath, part.U, part.V, part.Size, min, size);
        }
    }

    public static void DrawRegion(uint regionId, Vector2 min, float size)
    {
        if (RegionEmblems.Of(regionId) is { } emblem)
        {
            DrawPart(RegionEmblems.TexturePath, emblem.U, emblem.V, emblem.Size, min, size);
        }
    }

    public static void DrawArea(uint territoryId, Vector2 min, float size)
    {
        if (RegionEmblems.OfArea(territoryId) is { } emblem)
        {
            DrawPart(RegionEmblems.TexturePath, emblem.U, emblem.V, emblem.Size, min, size);
        }
    }

    private static void DrawPart(string texturePath, ushort u, ushort v, ushort partSize, Vector2 min, float size)
    {
        var texture = Plugin.TextureProvider.GetFromGame(texturePath).GetWrapOrEmpty();
        if (texture.Size.X <= 0 || texture.Size.Y <= 0)
        {
            return;
        }

        var corner = new Vector2(u, v) * HighResolutionScale;
        var extent = new Vector2(partSize, partSize) * HighResolutionScale;
        ImGui.GetWindowDrawList().AddImage(texture.Handle, min, min + new Vector2(size, size), corner / texture.Size, (corner + extent) / texture.Size);
    }

    #endregion

    #region Nested Classes

    private readonly record struct Part(string TexturePath, ushort U, ushort V, ushort Size);

    #endregion
}
