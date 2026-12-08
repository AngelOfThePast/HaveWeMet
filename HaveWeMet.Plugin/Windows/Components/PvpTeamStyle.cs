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

    public static void Crest(PvpMode mode, int team, float size, int? score = null)
    {
        if (PvpTeams.Icon(mode, team) is { } iconId)
            Helper.DrawGameIcon(iconId, ImGui.GetCursorScreenPos(), size);

        ImGui.Dummy(new Vector2(size, size));
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(HoverText(mode, team, score));
    }

    public static float BannerWidth(PvpMode mode, float height) =>
        mode == PvpMode.Frontline ? height * FlagAspect() : height;

    public static void Banner(PvpMode mode, int team, float height, float layoutHeight, int? score = null)
    {
        if (mode != PvpMode.Frontline || team is < FirstTeam or > FrontlineFlagCount)
        {
            Crest(mode, team, layoutHeight, score);
            return;
        }

        var texture = FlagsTexture();
        var size = new Vector2(height * FlagAspect(), height);
        var min = ImGui.GetCursorScreenPos();
        var share = 1f / FrontlineFlagCount;
        var left = (team - FirstTeam) * share;
        ImGui.GetWindowDrawList().AddImage(texture.Handle, min, min + size, new Vector2(left, 0f), new Vector2(left + share, 1f));
        ImGui.Dummy(new Vector2(size.X, layoutHeight));
        if (ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(min, min + size))
            ImGui.SetTooltip(HoverText(mode, team, score));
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

    private static IDalamudTextureWrap FlagsTexture() =>
        Plugin.TextureProvider.GetFromGame(FrontlineFlagsPath).GetWrapOrEmpty();

    private static float FlagAspect()
    {
        var size = FlagsTexture().Size;
        return size.Y <= 0 ? 1f : size.X / FrontlineFlagCount / size.Y;
    }

    private static string HoverText(PvpMode mode, int team, int? score) =>
        score is { } points ? $"{PvpTeams.Name(mode, team)}: {points}" : PvpTeams.Name(mode, team);
}
