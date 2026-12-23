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

    #endregion

    #region Properties

    private static Dictionary<PvpMode, TeamArt> Arts { get; } = new()
    {
        [PvpMode.CrystallineConflict] = new("ui/uld/PvPMKSResult_hr1.tex", [new(2f, 160f), new(2f, 4f)], [0f, 0f], new(60f, 66f), [new(976f, 69f), new(976f, 2f)]),
        [PvpMode.RivalWings] = new("ui/uld/PVPSimulationResult_hr1.tex", [new(2f, 4f), new(2f, 160f)], [40f, 0f], new(60f, 64f), [new(544f, 2f), new(544f, 70f)]),
    };

    private static Vector2 BannerPixels { get; } = new(530f, 148f);

    #endregion

    #region Drawing

    public static void CrestAndName(PvpMode mode, int team)
    {
        var top = ImGui.GetCursorPosY();
        RowCrest(mode, team);
        ImGui.SameLine(0f, NameGap * ImGuiHelpers.GlobalScale);
        ImGui.SetCursorPosY(top);
        DefaultTagLabel.Text(PvpTeams.Name(mode, team));
    }

    public static void RowCrest(PvpMode mode, int team) => Crest(mode, team, DefaultTagLabel.RowHeight);

    public static void Crest(PvpMode mode, int team, float crest_height, string? score_text = null)
    {
        var min = ImGui.GetCursorScreenPos();
        var iconId = PvpTeams.Icon(mode, team);
        var art = ArtFor(mode, team);
        if (iconId != null)
        {
            GameIcon.Draw(iconId.Value, min, crest_height);
        }
        else if (art != null)
        {
            var texture = Texture(art.Path);
            if (texture.Size.X > 0f && texture.Size.Y > 0f)
            {
                var crestWidth = crest_height * art.SpritePixels.X / art.SpritePixels.Y;
                var topLeft = min + new Vector2((crest_height - crestWidth) / 2f, 0f);
                var origin = art.SpriteOrigins[team - FirstTeam];
                ImGui.GetWindowDrawList().AddImage(texture.Handle, topLeft, topLeft + new Vector2(crestWidth, crest_height), origin / texture.Size, (origin + art.SpritePixels) / texture.Size);
            }
        }

        ImGui.Dummy(new Vector2(crest_height, crest_height));
        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip(HoverText(mode, team, score_text));
        }
    }

    public static void Banner(PvpMode mode, int team, float banner_width, string? score_text = null, float? height = null, Vector4? tint = null)
    {
        var min = ImGui.GetCursorScreenPos();
        var fullSize = BannerSize(banner_width);
        var bannerSize = new Vector2(fullSize.X, height ?? fullSize.Y);
        var art = ArtFor(mode, team);
        if (art != null)
        {
            DrawBannerArt(art, team, min, bannerSize, bannerSize.Y / fullSize.Y, tint);
        }

        ImGui.Dummy(bannerSize);
        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip(HoverText(mode, team, score_text));
        }
    }

    public static void BannerSlice(PvpMode mode, int team, Vector2 min, float banner_width, float left, float right)
    {
        var art = ArtFor(mode, team);
        if (art == null)
        {
            return;
        }

        var bannerSize = BannerSize(banner_width);
        var clipMin = new Vector2(left, min.Y);
        var clipMax = new Vector2(right, min.Y + bannerSize.Y);
        var drawList = ImGui.GetWindowDrawList();
        drawList.PushClipRect(clipMin, clipMax, true);
        DrawBannerArt(art, team, min, bannerSize);
        drawList.PopClipRect();
        if (ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(clipMin, clipMax))
        {
            ImGui.SetTooltip(PvpTeams.Name(mode, team));
        }
    }

    private static void DrawBannerArt(TeamArt art, int team, Vector2 min, Vector2 banner_size, float shown_share = 1f, Vector4? tint = null)
    {
        var texture = Texture(art.Path);
        if (texture.Size.X <= 0f || texture.Size.Y <= 0f)
        {
            return;
        }

        var shownPixels = new Vector2(BannerPixels.X, BannerPixels.Y * shown_share);
        var origin = art.BannerOrigins[team - FirstTeam] + new Vector2(0f, (BannerPixels.Y - shownPixels.Y) / 2f);
        var shifted = min + new Vector2(art.BannerShifts[team - FirstTeam] * ImGuiHelpers.GlobalScale, 0f);
        ImGui.GetWindowDrawList().AddImage(texture.Handle, shifted, shifted + banner_size, origin / texture.Size, (origin + shownPixels) / texture.Size, ImGui.GetColorU32(tint ?? Vector4.One));
    }

    public static void Flag(int team, float height, float layout_height, string? score_text = null)
    {
        var texture = Texture(FrontlineFlagsPath);
        var flagSize = new Vector2(FlagWidth(height), height);
        var min = ImGui.GetCursorScreenPos();
        var share = 1f / FrontlineFlagCount;
        var left = (team - FirstTeam) * share;
        ImGui.GetWindowDrawList().AddImage(texture.Handle, min, min + flagSize, new Vector2(left, 0f), new Vector2(left + share, 1f));
        ImGui.Dummy(new Vector2(flagSize.X, layout_height));
        if (ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(min, min + flagSize))
        {
            ImGui.SetTooltip(HoverText(PvpMode.Frontline, team, score_text));
        }
    }

    #endregion

    #region Layout

    public static float BannerWidth(float height)
    {
        return height * BannerPixels.X / BannerPixels.Y;
    }

    private static Vector2 BannerSize(float banner_width)
    {
        return new(banner_width, banner_width * BannerPixels.Y / BannerPixels.X);
    }

    public static float FlagWidth(float height)
    {
        var textureSize = Texture(FrontlineFlagsPath).Size;
        return height * (textureSize.Y <= 0 ? 1f : textureSize.X / FrontlineFlagCount / textureSize.Y);
    }

    #endregion

    #region Loading

    public static bool HasFlag(PvpMode mode) => mode == PvpMode.Frontline;

    private static TeamArt? ArtFor(PvpMode mode, int team)
    {
        var art = Arts.GetValueOrDefault(mode);
        return art != null && team >= FirstTeam && team - FirstTeam < art.SpriteOrigins.Length ? art : null;
    }

    private static IDalamudTextureWrap Texture(string path) => Plugin.TextureProvider.GetFromGame(path).GetWrapOrEmpty();

    private static string HoverText(PvpMode mode, int team, string? score_text)
    {
        return score_text == null ? PvpTeams.Name(mode, team) : $"{PvpTeams.Name(mode, team)}: {score_text}";
    }

    #endregion

    #region Nested Classes

    private sealed record TeamArt(string Path, Vector2[] BannerOrigins, float[] BannerShifts, Vector2 SpritePixels, Vector2[] SpriteOrigins);

    #endregion
}
