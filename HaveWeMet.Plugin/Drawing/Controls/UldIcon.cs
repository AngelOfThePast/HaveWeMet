using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public static class UldIcon
{
    #region Fields

    public const uint Footsteps = 1;
    public const uint Travel = 2;
    private const float HighResolutionScale = 2f;
    private const string TeleportTexture = "ui/uld/Teleport_hr1.tex";
    private const string MainCommandTexture = "ui/uld/MainCommand_Icon_hr1.tex";

    #endregion

    #region Properties

    private static Dictionary<uint, Part> Parts { get; } = new()
    {
        [Footsteps] = new Part(TeleportTexture, 205, 41, 32),
        [Travel] = new Part(MainCommandTexture, 128, 0, 32),
    };

    #endregion

    #region Drawing

    public static void Draw(uint icon_id, Vector2 min, float icon_size)
    {
        if (Parts.TryGetValue(icon_id, out var part))
        {
            DrawPart(part.TexturePath, part.U, part.V, part.Size, min, icon_size);
        }
    }

    public static void DrawRegion(uint region_id, Vector2 min, float icon_size) => DrawEmblem(RegionEmblems.Of(region_id), min, icon_size);

    public static void DrawArea(uint territory_id, Vector2 min, float icon_size) => DrawEmblem(RegionEmblems.OfArea(territory_id), min, icon_size);

    private static void DrawEmblem(RegionEmblem? emblem, Vector2 min, float icon_size)
    {
        if (emblem != null)
        {
            DrawPart(RegionEmblems.TexturePath, emblem.Value.U, emblem.Value.V, emblem.Value.Size, min, icon_size);
        }
    }

    private static void DrawPart(string texture_path, ushort u, ushort v, ushort part_size, Vector2 min, float icon_size)
    {
        var texture = Plugin.TextureProvider.GetFromGame(texture_path).GetWrapOrEmpty();
        if (texture.Size.X <= 0 || texture.Size.Y <= 0)
        {
            return;
        }

        var corner = new Vector2(u, v) * HighResolutionScale;
        var extent = new Vector2(part_size, part_size) * HighResolutionScale;
        ImGui.GetWindowDrawList().AddImage(texture.Handle, min, min + new Vector2(icon_size, icon_size), corner / texture.Size, (corner + extent) / texture.Size);
    }

    #endregion

    #region Nested Classes

    private readonly record struct Part(string TexturePath, ushort U, ushort V, ushort Size);

    #endregion
}
