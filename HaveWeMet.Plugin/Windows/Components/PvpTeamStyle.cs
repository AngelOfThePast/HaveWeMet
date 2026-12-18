using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility;

namespace HaveWeMet;

public static class PvpTeamStyle
{
    #region Fields

    private const float NameGap = 6f;
    private const string FrontlineFlagsPath = "ui/uld/PvPFrontlineFlags_hr1.tex";
    private const int FrontlineFlagCount = 3;
    private const int FirstTeam = 1;
    private static readonly Dictionary<PvpMode, TeamArt> Arts = new()
    {
        [PvpMode.CrystallineConflict] = new("ui/uld/PvPMKSResult_hr1.tex", [new(2f, 160f), new(2f, 4f)], [0f, 0f], new(60f, 66f), [new(976f, 69f), new(976f, 2f)]),
        [PvpMode.RivalWings] = new("ui/uld/PVPSimulationResult_hr1.tex", [new(2f, 4f), new(2f, 160f)], [40f, 0f], new(60f, 64f), [new(544f, 2f), new(544f, 70f)]),
    };
    private static readonly Vector2 BannerPixels = new(530f, 148f);

    #endregion

    #region Methods

    public static bool HasFlag(PvpMode mode)
    {
        return mode == PvpMode.Frontline;
    }

    public static void Crest(PvpMode mode, int team, float size, string? score_text = null)
    {
        var min = ImGui.GetCursorScreenPos();
        if (PvpTeams.Icon(mode, team) is { } iconId)
        {
            Helper.DrawGameIcon(iconId, min, size);
        }
        else if (ArtFor(mode, team) is { } art)
        {
            DrawSprite(art, team, min, size);
        }

        ImGui.Dummy(new Vector2(size, size));
        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip(HoverText(mode, team, score_text));
        }
    }

    public static float BannerWidth(float height)
    {
        return height * BannerPixels.X / BannerPixels.Y;
    }

    public static void Banner(PvpMode mode, int team, float width, string? score_text = null, float? height = null, Vector4? tint = null)
    {
        var min = ImGui.GetCursorScreenPos();
        var fullSize = BannerSize(width);
        var size = new Vector2(fullSize.X, height ?? fullSize.Y);
        if (ArtFor(mode, team) is { } art)
        {
            DrawBannerArt(art, team, min, size, size.Y / fullSize.Y, tint);
        }

        ImGui.Dummy(size);
        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip(HoverText(mode, team, score_text));
        }
    }

    public static void BannerSlice(PvpMode mode, int team, Vector2 min, float width, float left, float right)
    {
        if (ArtFor(mode, team) is not { } art)
        {
            return;
        }

        var size = BannerSize(width);
        var clipMin = new Vector2(left, min.Y);
        var clipMax = new Vector2(right, min.Y + size.Y);
        var drawList = ImGui.GetWindowDrawList();
        drawList.PushClipRect(clipMin, clipMax, true);
        DrawBannerArt(art, team, min, size);
        drawList.PopClipRect();
        if (ImGui.IsWindowHovered() &&
            ImGui.IsMouseHoveringRect(clipMin, clipMax))
        {
            ImGui.SetTooltip(PvpTeams.Name(mode, team));
        }
    }

    private static Vector2 BannerSize(float width)
    {
        return new(width, width * BannerPixels.Y / BannerPixels.X);
    }

    public static float FlagWidth(float height)
    {
        return height * FlagAspect();
    }

    public static void Flag(int team, float height, float layout_height, string? score_text = null)
    {
        var texture = Texture(FrontlineFlagsPath);
        var size = new Vector2(FlagWidth(height), height);
        var min = ImGui.GetCursorScreenPos();
        var share = 1f / FrontlineFlagCount;
        var left = (team - FirstTeam) * share;
        ImGui.GetWindowDrawList().AddImage(texture.Handle, min, min + size, new Vector2(left, 0f), new Vector2(left + share, 1f));
        ImGui.Dummy(new Vector2(size.X, layout_height));
        if (ImGui.IsWindowHovered() &&
            ImGui.IsMouseHoveringRect(min, min + size))
        {
            ImGui.SetTooltip(HoverText(PvpMode.Frontline, team, score_text));
        }
    }

    public static void RowCrest(PvpMode mode, int team)
    {
        Crest(mode, team, DefaultTagLabel.RowHeight);
    }

    public static void CrestAndName(PvpMode mode, int team)
    {
        var top = ImGui.GetCursorPosY();
        RowCrest(mode, team);
        ImGui.SameLine(0f, NameGap * ImGuiHelpers.GlobalScale);
        ImGui.SetCursorPosY(top);
        DefaultTagLabel.Text(PvpTeams.Name(mode, team));
    }

    private static TeamArt? ArtFor(PvpMode mode, int team)
    {
        return Arts.TryGetValue(mode, out var art) &&
               team >= FirstTeam &&
               team - FirstTeam < art.SpriteOrigins.Length ? art : null;
    }

    private static void DrawSprite(TeamArt art, int team, Vector2 min, float size)
    {
        var texture = Texture(art.Path);
        if (texture.Size.X <= 0f ||
            texture.Size.Y <= 0f)
        {
            return;
        }

        var width = size * art.SpritePixels.X / art.SpritePixels.Y;
        var topLeft = min + new Vector2((size - width) / 2f, 0f);
        var origin = art.SpriteOrigins[team - FirstTeam];
        ImGui.GetWindowDrawList().AddImage(texture.Handle, topLeft, topLeft + new Vector2(width, size), origin / texture.Size, (origin + art.SpritePixels) / texture.Size);
    }

    private static void DrawBannerArt(TeamArt art, int team, Vector2 min, Vector2 size, float shown_share = 1f, Vector4? tint = null)
    {
        var texture = Texture(art.Path);
        if (texture.Size.X <= 0f ||
            texture.Size.Y <= 0f)
        {
            return;
        }

        var shownPixels = new Vector2(BannerPixels.X, BannerPixels.Y * shown_share);
        var origin = art.BannerOrigins[team - FirstTeam] + new Vector2(0f, (BannerPixels.Y - shownPixels.Y) / 2f);
        var shifted = min + new Vector2(art.BannerShifts[team - FirstTeam] * ImGuiHelpers.GlobalScale, 0f);
        ImGui.GetWindowDrawList().AddImage(texture.Handle, shifted, shifted + size, origin / texture.Size, (origin + shownPixels) / texture.Size, ImGui.GetColorU32(tint ?? Vector4.One));
    }

    private static IDalamudTextureWrap Texture(string path)
    {
        return Plugin.TextureProvider.GetFromGame(path).GetWrapOrEmpty();
    }

    private static float FlagAspect()
    {
        var size = Texture(FrontlineFlagsPath).Size;
        return size.Y <= 0 ? 1f : size.X / FrontlineFlagCount / size.Y;
    }

    private static string HoverText(PvpMode mode, int team, string? score_text)
    {
        return score_text is { } score ? $"{PvpTeams.Name(mode, team)}: {score}" : PvpTeams.Name(mode, team);
    }

    #endregion

    #region Nested Classes

    private sealed record TeamArt(string Path, Vector2[] BannerOrigins, float[] BannerShifts, Vector2 SpritePixels, Vector2[] SpriteOrigins);

    #endregion
}
