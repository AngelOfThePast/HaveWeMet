using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Utility;

namespace HaveWeMet;

public class PvpMatchResult
{
    #region Fields

    private const int DrawCutLetters = 2;
    private const int MaxPlaces = 2;
    private const float TwoFlagOverlap = 40f;
    private const float ThreeFlagOverlap = 140f;
    private const float SideFlagDrop = 90f;
    private const float ThreeWayLift = 50f;
    private const float ThreeWayBottomTrim = 40f;
    private const int AllTeamsTied = 3;
    private const float DrawLabelHeightShare = 0.4f;
    private const float ThreeWayDrawLabelShare = 0.47f;
    private const string BannerScoreSpacing = "   ";
    private const float PlaceLabelWidth = 40f;
    private const float WinnerBannerHeight = 240f;
    private const float StandingsCenterShare = 0.75f;
    private const float FlagPoleShare = 0.26f;
    private const float TeamBannerHeight = 210f;
    private const float PlaceRaise = 75f;
    private const float PlaceCrestSize = 48f;

    #endregion

    #region Properties

    private static float[] PlaceOffsets { get; } = [-80f, 80f];
    private static float[] SinglePlaceOffset { get; } = [0f];
    private static Vector4 WinnerColor { get; } = new(0.95f, 0.78f, 0.25f, 1f);
    private static Vector4 DrawLabelColor { get; } = new(1f, 1f, 1f, 1f);
    private static Vector4 BlueTeamColor { get; } = new(0.25f, 0.45f, 0.95f, 1f);
    private static Vector4 RedTeamColor { get; } = new(0.85f, 0.2f, 0.2f, 1f);
    private static Vector4 LeftBeforeResultsColor { get; } = new(0.9f, 0.15f, 0.15f, 1f);
    private static Vector4 YourTeamTint { get; } = new(0.6f, 0.75f, 1f, 1f);
    private static Vector4 EnemyTeamTint { get; } = new(1f, 0.6f, 0.6f, 1f);
    private static Vector4 PlaceColor { get; } = new(0.75f, 0.8f, 0.9f, 1f);

    private Encounter Match { get; }
    private int? WinningTeam { get; }
    private List<int> Winners { get; } = [];
    private bool IsDraw => this.Winners.Count > 1;

    public PvpMode? Mode { get; }
    public int? YourTeam { get; }
    public List<int> TeamOrder { get; } = [];

    #endregion

    #region Constructors

    public PvpMatchResult(Encounter match, IEnumerable<int?> player_teams)
    {
        this.Match = match;
        this.Mode = PvpModes.Of(match.TerritoryTypeId);
        this.YourTeam = PvpStats.YourTeam(match);
        this.WinningTeam = PvpStats.WinningTeam(match);
        if (this.WinningTeam != null)
        {
            var teams = player_teams.Append(this.YourTeam)
                                    .OfType<int>();
            this.TeamOrder = PvpStats.TeamOrder(match, teams);
            this.Winners = this.WinnersOf(this.WinningTeam.Value);
        }
    }

    #endregion

    #region Drawing

    private static void DrawLeftBeforeResults(float center)
    {
        var top = ImGui.GetCursorPosY();
        using (Plugin.Fonts.Banner.Push())
        {
            DrawCentered(Language.LeftBefore, LeftBeforeResultsColor, center, top);
            top += ImGui.GetTextLineHeight();
            DrawCentered(Language.ResultsScreen, LeftBeforeResultsColor, center, top);
            top += ImGui.GetTextLineHeight();
        }

        using (Plugin.Fonts.Heading.Push())
        {
            DrawCentered(Language.MissingMatchData, LeftBeforeResultsColor, center, top);
        }
    }

    private void DrawStandings(float center, PvpMode mode, WinnerArt art)
    {
        if (PvpTeamStyle.HasFlag(mode))
        {
            this.DrawWinnerFlags(center, art);
        }
        else if (this.IsDraw && mode == PvpMode.CrystallineConflict)
        {
            this.DrawStackedDraw(center, mode, art);
        }
        else if (this.IsDraw)
        {
            this.DrawDrawBanner(center, mode, art);
        }
        else
        {
            this.DrawWinnerBanner(center, mode, this.Winners[0], art);
        }

        var rowTop = ImGui.GetCursorPosY();
        var otherTeams = this.OtherTeams();
        var offsets = PlaceOffsetsFor(otherTeams.Count);
        for (var index = 0; index < otherTeams.Count; index++)
        {
            var placeCenter = center + (offsets[index] * ImGuiHelpers.GlobalScale);
            ImGui.SetCursorPos(new Vector2(placeCenter - (PlaceWidth() / 2f), rowTop));
            DrawPlace(this.PlaceLabel(otherTeams[index]), mode, otherTeams[index], this.ShownScore(mode, otherTeams[index]));
        }
    }

    private void DrawWinnerFlags(float center, WinnerArt art)
    {
        var title = this.WinnerTitle();
        ImGui.SetCursorPosX(center - (TextWidth(Plugin.Fonts.Heading, title) / 2f));
        using (Plugin.Fonts.Heading.Push())
        {
            PanelText.Colored(WinnerColor, title);
        }

        var top = ImGui.GetCursorPosY();
        var scale = ImGuiHelpers.GlobalScale;
        var step = PvpTeamStyle.FlagWidth(art.Height) - (FlagOverlap(this.Winners.Count) * scale);
        foreach (var index in Enumerable.Range(0, this.Winners.Count)
                                        .OrderBy(i => FlagDrop(i, this.Winners.Count))
                                        .ThenBy(i => i))
        {
            var drop = (FlagDrop(index, this.Winners.Count) * scale) - art.Lift;
            ImGui.SetCursorPos(new Vector2(center + art.Left + (index * step), top + drop));
            PvpTeamStyle.Flag(this.Winners[index], art.Height, art.LayoutHeight - drop, this.ShownScore(PvpMode.Frontline, this.Winners[index]));
        }

        if (this.IsDraw)
        {
            var middle = top + this.DrawLabelOffset(art);
            using (Plugin.Fonts.TieTitle.Push())
            {
                DrawCentered(Language.Draw, DrawLabelColor, center, middle - (ImGui.GetTextLineHeight() / 2f));
            }
        }

        ImGui.SetCursorPosY(top + art.LayoutHeight);
    }

    private void DrawStackedDraw(float center, PvpMode mode, WinnerArt art)
    {
        var top = ImGui.GetCursorPosY();
        for (var index = 0; index < this.Winners.Count; index++)
        {
            ImGui.SetCursorPos(new Vector2(center + art.Left, top + (index * art.Height)));
            PvpTeamStyle.Banner(mode, this.Winners[index], art.Width, this.ShownScore(mode, this.Winners[index]), art.Height, this.Winners[index] == this.YourTeam ? YourTeamTint : EnemyTeamTint);
        }

        var below = top + art.LayoutHeight;
        using (Plugin.Fonts.DrawBanner.Push())
        {
            DrawCentered(Language.Draw, DrawLabelColor, center, top + ((below - top - ImGui.GetTextLineHeight()) / 2f));
        }

        ImGui.SetCursorPosY(below);
    }

    private void DrawDrawBanner(float center, PvpMode mode, WinnerArt art)
    {
        var top = ImGui.GetCursorPosY();
        ImGui.SetCursorPosX(center + art.Left);
        var bannerLeft = ImGui.GetCursorScreenPos();
        var cut = bannerLeft.X - art.Left + DrawCutOffset();
        var min = new Vector2(cut - (art.Width / 2f), bannerLeft.Y);
        PvpTeamStyle.BannerSlice(mode, this.Winners[0], min, art.Width, min.X, cut);
        PvpTeamStyle.BannerSlice(mode, this.Winners[^1], min, art.Width, cut, min.X + art.Width);
        ImGui.Dummy(new Vector2(art.Width, art.Height));
        var below = ImGui.GetCursorPosY();
        using (Plugin.Fonts.DrawBanner.Push())
        {
            DrawCentered(Language.Draw, DrawLabelColor, center, top + ((art.Height - ImGui.GetTextLineHeight()) / 2f));
        }

        ImGui.SetCursorPosY(below);
    }

    private void DrawWinnerBanner(float center, PvpMode mode, int winner, WinnerArt art)
    {
        var top = ImGui.GetCursorPosY();
        ImGui.SetCursorPosX(center + art.Left);
        PvpTeamStyle.Banner(mode, winner, art.Width, this.ShownScore(mode, winner));
        var below = ImGui.GetCursorPosY();
        var titleHeight = TextHeight(Plugin.Fonts.BannerTitle);
        var rowTop = top + ((art.Height - titleHeight - TextHeight(Plugin.Fonts.Banner)) / 2f) + titleHeight;
        using (Plugin.Fonts.BannerTitle.Push())
        {
            DrawCentered(Language.Winner, WinnerColor, center, rowTop - titleHeight);
        }

        using (Plugin.Fonts.Banner.Push())
        {
            DrawCentered(this.BannerResultText(mode, winner), this.IsBlue(mode, winner) ? BlueTeamColor : RedTeamColor, center, rowTop);
        }

        ImGui.SetCursorPosY(below);
    }

    private static void DrawPlace(string label, PvpMode mode, int team, string? score_text)
    {
        var startX = ImGui.GetCursorPosX();
        var crestSize = PlaceCrestSize * ImGuiHelpers.GlobalScale;
        var top = ImGui.GetCursorPosY();
        ImGui.SetCursorPosY(top + ((crestSize - DefaultTagLabel.RowHeight) / 2f));
        DefaultTagLabel.Text(label, PlaceColor);
        ImGui.SameLine();
        ImGui.SetCursorPos(new Vector2(startX + (PlaceLabelWidth * ImGuiHelpers.GlobalScale), top));
        PvpTeamStyle.Crest(mode, team, crestSize, score_text);
    }

    private static void DrawCentered(string text, Vector4 color, float center, float top)
    {
        ImGui.SetCursorPos(new Vector2(center - (ImGui.CalcTextSize(text).X / 2f), top));
        OutlinedText.Draw(text, color);
    }

    #endregion

    #region Layout

    public RightPiece? Piece()
    {
        if (this.Mode == null || !PvpSettings.ForTerritory(this.Match.TerritoryTypeId).ShowMatchResult)
        {
            return null;
        }

        if (this.Match.Ended > 0 && this.WinningTeam == null)
        {
            var halfWidth = Math.Max(TextWidth(Plugin.Fonts.Banner, Language.LeftBefore), Math.Max(TextWidth(Plugin.Fonts.Banner, Language.ResultsScreen), TextWidth(Plugin.Fonts.Heading, Language.MissingMatchData))) / 2f;
            return new RightPiece(halfWidth, halfWidth, StandingsCenterShare, DrawLeftBeforeResults);
        }

        if (this.Winners.Count == 0)
        {
            return null;
        }

        var mode = this.Mode.Value;
        var art = ArtFor(mode, this.Winners.Count);
        var titleHalf = TextWidth(Plugin.Fonts.Heading, this.WinnerTitle()) / 2f;
        var placeReach = PlaceReach(this.OtherTeams().Count);
        var leftReach = Math.Max(titleHalf, Math.Max(-art.Left, placeReach.Left));
        var rightReach = Math.Max(titleHalf, Math.Max(art.Left + art.Width, placeReach.Right));
        return new RightPiece(leftReach, rightReach, StandingsCenterShare, center => this.DrawStandings(center, mode, art));
    }

    private static WinnerArt ArtFor(PvpMode mode, int winner_count)
    {
        var scale = ImGuiHelpers.GlobalScale;
        if (!PvpTeamStyle.HasFlag(mode))
        {
            var bannerHeight = TeamBannerHeight * scale;
            var bannerWidth = PvpTeamStyle.BannerWidth(bannerHeight);
            if (winner_count > 1 && mode == PvpMode.CrystallineConflict)
            {
                var stackHeight = bannerHeight + (PlaceCrestSize * scale);
                return new WinnerArt(-bannerWidth / 2f, bannerWidth, stackHeight / winner_count, stackHeight);
            }

            return new WinnerArt(-bannerWidth / 2f, bannerWidth, bannerHeight, bannerHeight);
        }

        var flagHeight = WinnerBannerHeight * scale;
        var flagWidth = PvpTeamStyle.FlagWidth(flagHeight);
        var flagsWidth = (flagWidth * winner_count) - (FlagOverlap(winner_count) * scale * (winner_count - 1));
        if (winner_count >= AllTeamsTied)
        {
            return new WinnerArt(-flagsWidth / 2f, flagsWidth, flagHeight, flagHeight + ((SideFlagDrop - ThreeWayLift - ThreeWayBottomTrim) * scale), ThreeWayLift * scale);
        }

        var left = winner_count > 1 ? -flagsWidth / 2f : -WinnerPoleOffset() - (flagWidth * FlagPoleShare);
        return new WinnerArt(left, flagsWidth, flagHeight, flagHeight - (PlaceRaise * scale));
    }

    private static (float Left, float Right) PlaceReach(int count)
    {
        if (count == 0)
        {
            return (0f, 0f);
        }

        var offsets = PlaceOffsetsFor(count);
        var placeHalf = PlaceWidth() / 2f;
        var scale = ImGuiHelpers.GlobalScale;
        return ((-offsets[0] * scale) + placeHalf, (offsets[^1] * scale) + placeHalf);
    }

    private static float[] PlaceOffsetsFor(int count)
    {
        return count == 1 ? SinglePlaceOffset : PlaceOffsets;
    }

    private static float PlaceWidth()
    {
        return (PlaceLabelWidth + PlaceCrestSize) * ImGuiHelpers.GlobalScale;
    }

    private float DrawLabelOffset(WinnerArt art)
    {
        return this.Winners.Count >= AllTeamsTied
            ? ((art.Height + (SideFlagDrop * ImGuiHelpers.GlobalScale)) * ThreeWayDrawLabelShare) - art.Lift
            : art.Height * DrawLabelHeightShare;
    }

    private static float DrawCutOffset()
    {
        using var font = Plugin.Fonts.DrawBanner.Push();
        return ImGui.CalcTextSize(Language.Draw[..DrawCutLetters]).X - (ImGui.CalcTextSize(Language.Draw).X / 2f);
    }

    private static float FlagOverlap(int count)
    {
        return count >= AllTeamsTied ? ThreeFlagOverlap : TwoFlagOverlap;
    }

    private static float FlagDrop(int index, int count)
    {
        return count >= AllTeamsTied && index != count / 2 ? SideFlagDrop : 0f;
    }

    private static float WinnerPoleOffset()
    {
        using var font = Plugin.Fonts.Heading.Push();
        return (ImGui.CalcTextSize(Language.Winner).X - ImGui.CalcTextSize(Language.Winner[..1]).X) / 2f;
    }

    private static float TextWidth(IFontHandle font, string text)
    {
        using (font.Push())
        {
            return ImGui.CalcTextSize(text).X;
        }
    }

    private static float TextHeight(IFontHandle font)
    {
        using (font.Push())
        {
            return ImGui.GetTextLineHeight();
        }
    }

    #endregion

    #region Loading

    private List<int> WinnersOf(int winner)
    {
        if (winner == PvpStats.NoWinner || PvpStats.Placing(this.Match, winner) == PvpPlacing.Draw)
        {
            return this.TeamOrder.Order()
                                 .ToList();
        }

        if (this.Mode == null || !PvpTeamStyle.HasFlag(this.Mode.Value))
        {
            return [winner];
        }

        var tiedTeams = this.TeamOrder.Where(t => PvpStats.Placing(this.Match, t) == PvpPlacing.First)
                                      .Order()
                                      .ToList();
        return tiedTeams.Count == 0 ? [winner] : tiedTeams;
    }

    private List<int> OtherTeams()
    {
        return this.TeamOrder.Where(t => !this.Winners.Contains(t))
                             .Take(MaxPlaces)
                             .ToList();
    }

    private string WinnerTitle() => this.IsDraw ? Language.Winners : Language.Winner;

    private string PlaceLabel(int team)
    {
        return PvpStats.Placing(this.Match, team) == PvpPlacing.Third ? Language.ThirdPlace : Language.SecondPlace;
    }

    private string? ShownScore(PvpMode mode, int team)
    {
        var score = PvpStats.TeamScore(this.Match, team);
        return score == null ? null : PvpTeams.ScoreText(mode, score.Value);
    }

    private string BannerResultText(PvpMode mode, int winner)
    {
        var score = this.ShownScore(mode, winner);
        return score == null ? PvpTeams.Name(mode, winner) : $"{PvpTeams.Name(mode, winner)}{BannerScoreSpacing}{score}";
    }

    private bool IsBlue(PvpMode mode, int team)
    {
        return mode == PvpMode.RivalWings ? team == PvpTeams.Falcons : team == this.YourTeam;
    }

    #endregion

    #region Nested Classes

    private readonly record struct WinnerArt(float Left, float Width, float Height, float LayoutHeight, float Lift = 0f);

    #endregion
}
