using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility;
using HaveWeMet.Domain;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public static class PvpTeamStyle
{
    private const float NameGap = 6f;
    private const string FrontlineFlagsPath = "ui/uld/PvPFrontlineFlags_hr1.tex";
    private const int FrontlineFlagCount = 3;
    private const int FirstTeam = 1;
    private const string CrystallineConflictArtPath = "ui/uld/PvPMKSResult_hr1.tex";
    private static readonly Vector2 BannerPixels = new(530f, 148f);
    private static readonly Vector2[] BannerPixelOrigins = [new(2f, 160f), new(2f, 4f)];
    private static readonly Vector2 SpritePixels = new(60f, 66f);
    private static readonly Vector2[] SpritePixelOrigins = [new(976f, 69f), new(976f, 2f)];

    public static bool HasFlag(PvpMode mode) => mode == PvpMode.Frontline;

    public static void Crest(PvpMode mode, int team, float size, string? scoreText = null)
    {
        var min = ImGui.GetCursorScreenPos();
        if (PvpTeams.Icon(mode, team) is { } iconId)
            Helper.DrawGameIcon(iconId, min, size);
        else if (HasSprite(mode, team))
            DrawSprite(team, min, size);

        ImGui.Dummy(new Vector2(size, size));
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(HoverText(mode, team, scoreText));
    }

    public static float BannerWidth(float height) => height * BannerPixels.X / BannerPixels.Y;

    public static void Banner(int team, float width, string? scoreText = null)
    {
        var min = ImGui.GetCursorScreenPos();
        var size = new Vector2(width, width * BannerPixels.Y / BannerPixels.X);
        DrawBannerArt(team, min, size);
        ImGui.Dummy(size);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(HoverText(PvpMode.CrystallineConflict, team, scoreText));
    }

    public static float FlagWidth(float height) => height * FlagAspect();

    public static void Flag(int team, float height, float layoutHeight, string? scoreText = null)
    {
        var texture = Texture(FrontlineFlagsPath);
        var size = new Vector2(FlagWidth(height), height);
        var min = ImGui.GetCursorScreenPos();
        var share = 1f / FrontlineFlagCount;
        var left = (team - FirstTeam) * share;
        ImGui.GetWindowDrawList().AddImage(texture.Handle, min, min + size, new Vector2(left, 0f), new Vector2(left + share, 1f));
        ImGui.Dummy(new Vector2(size.X, layoutHeight));
        if (ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(min, min + size))
            ImGui.SetTooltip(HoverText(PvpMode.Frontline, team, scoreText));
    }

    public static void RowCrest(PvpMode mode, int team) => Crest(mode, team, DefaultTagLabel.RowHeight);

    public static void CrestAndName(PvpMode mode, int team)
    {
        var top = ImGui.GetCursorPosY();
        RowCrest(mode, team);
        ImGui.SameLine(0f, NameGap * ImGuiHelpers.GlobalScale);
        ImGui.SetCursorPosY(top);
        DefaultTagLabel.Text(PvpTeams.Name(mode, team));
    }

    private static bool HasSprite(PvpMode mode, int team) =>
        mode == PvpMode.CrystallineConflict && team >= FirstTeam && team - FirstTeam < SpritePixelOrigins.Length;

    private static void DrawSprite(int team, Vector2 min, float size)
    {
        var texture = Texture(CrystallineConflictArtPath);
        if (texture.Size.X <= 0f || texture.Size.Y <= 0f)
            return;

        var width = size * SpritePixels.X / SpritePixels.Y;
        var topLeft = min + new Vector2((size - width) / 2f, 0f);
        var origin = SpritePixelOrigins[team - FirstTeam];
        ImGui.GetWindowDrawList().AddImage(texture.Handle, topLeft, topLeft + new Vector2(width, size), origin / texture.Size, (origin + SpritePixels) / texture.Size);
    }

    private static void DrawBannerArt(int team, Vector2 min, Vector2 size)
    {
        var texture = Texture(CrystallineConflictArtPath);
        if (!HasSprite(PvpMode.CrystallineConflict, team) || texture.Size.X <= 0f || texture.Size.Y <= 0f)
            return;

        var origin = BannerPixelOrigins[team - FirstTeam];
        ImGui.GetWindowDrawList().AddImage(texture.Handle, min, min + size, origin / texture.Size, (origin + BannerPixels) / texture.Size);
    }

    private static IDalamudTextureWrap Texture(string path) => Plugin.TextureProvider.GetFromGame(path).GetWrapOrEmpty();

    private static float FlagAspect()
    {
        var size = Texture(FrontlineFlagsPath).Size;
        return size.Y <= 0 ? 1f : size.X / FrontlineFlagCount / size.Y;
    }

    private static string HoverText(PvpMode mode, int team, string? scoreText) =>
        scoreText is { } score ? $"{PvpTeams.Name(mode, team)}: {score}" : PvpTeams.Name(mode, team);
}
