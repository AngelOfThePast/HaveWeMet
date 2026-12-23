using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;

namespace HaveWeMet;

public class PlayerSummaryComponent : ComponentBase
{
    #region Fields

    private const float LabelGap = 30f;
    private const float ColumnGap = 60f;

    #endregion

    #region Properties

    private static InfoLine EmptyLine { get; } = new(string.Empty, string.Empty);
    private IMainPresenter Presenter { get; }

    #endregion

    #region Constructors

    public PlayerSummaryComponent(IMainPresenter presenter)
    {
        this.Presenter = presenter;
    }

    #endregion

    #region Drawing

    public override void Draw()
    {
        var player = this.Presenter.SelectedPlayer;
        if (player == null)
        {
            return;
        }

        using var child = ImRaii.Child("###PlayerSummaryPlayer", new Vector2(-1, 0), false);
        if (!child.Success)
        {
            return;
        }

        if (player.IsYourCharacter)
        {
            List<InfoLine> info =
            [
                new(Language.Name, player.Name),
                new(Language.Homeworld, player.HomeWorld),
                new(Language.FreeCompany, player.FreeCompany),
            ];
            var columns = LayOut(info, []);
            PanelText.Heading(Language.PlayerInfo);
            foreach (var infoLine in info)
            {
                DrawLine(infoLine, null, columns);
            }
        }
        else
        {
            NotMetNotice.Draw(player.Id);

            List<InfoLine> info =
            [
                new(Language.Name, player.Name, PreviousText(Language.PreviouslyKnownAs, player.PreviousNames), player.Marks),
                new(Language.Homeworld, player.HomeWorld, PreviousText(Language.PreviouslyOn, player.PreviousWorlds)),
                new(Language.FreeCompany, player.FreeCompany),
                new(Language.Appearance, player.Appearance),
            ];
            List<InfoLine> stats =
            [
                new(Language.FirstSeen, player.FirstSeen),
                new(Language.LastSeen, player.LastSeen),
                new(Language.LastLocation, player.LastLocation, player.LastLocationNote),
                new(Language.SeenCount, player.SeenCount),
            ];
            if (player.OverworldSeenCount.Length > 0)
            {
                stats.Add(new InfoLine(Language.SeenInOverworld, player.OverworldSeenCount));
            }

            var columns = LayOut(info, stats);

            var left = ImGui.GetCursorPosX();
            PanelText.Heading(Language.PlayerInfo);
            ImGui.SameLine();
            ImGui.SetCursorPosX(left + columns.StatsLabelX);
            PanelText.Heading(Language.PlayerStats);

            for (var index = 0; index < Math.Max(info.Count, stats.Count); index++)
            {
                DrawLine(index < info.Count ? info[index] : EmptyLine, index < stats.Count ? stats[index] : null, columns);
            }

            this.DrawPinnedRun(player);
        }

        var countedEncounters = player.Encounters.Where(e => e.LocationType != LocationType.Overworld && !DutyCategories.IsFieldOpVisit(e.TerritoryTypeId))
                                                 .Concat(player.FieldOpRaids);
        ClassBreakdown.Draw(ClassBreakdown.JobsPerMeeting(countedEncounters)
                                          .Concat(player.FieldOpVisitJobs.SelectMany(j => j)));

        if (!player.IsYourCharacter)
        {
            RecentHistory.Draw(player, this.OpenMeeting);
        }
    }

    private static void DrawLine(InfoLine info, InfoLine? stats, Columns columns)
    {
        var left = ImGui.GetCursorPosX();
        var top = ImGui.GetCursorPosY();
        DrawCell(info, new Vector2(left, top), left + columns.InfoValueX);
        if (stats != null)
        {
            ImGui.SameLine();
            DrawCell(stats.Value, new Vector2(left + columns.StatsLabelX, top), left + columns.StatsValueX);
        }
    }

    private static void DrawCell(InfoLine info_line, Vector2 label_pos, float value_x)
    {
        var rowHeight = PanelText.LargeRowHeight();
        ImGui.SetCursorPos(label_pos with { Y = label_pos.Y + ((rowHeight - PanelText.HeadingHeight()) / 2f) });
        PanelText.Heading(info_line.Label);
        ImGui.SameLine();
        ImGui.SetCursorPos(new Vector2(value_x, label_pos.Y));
        if (info_line.Marks != null)
        {
            MarkedName.Draw(info_line.Value, info_line.Tooltip, info_line.Marks, rowHeight);
        }
        else
        {
            DefaultTagLabel.Text(info_line.Value, null, rowHeight);
            if (info_line.Tooltip != null)
            {
                Gw.Tooltip(info_line.Tooltip);
            }
        }
    }

    private void DrawPinnedRun(PlayerView player)
    {
        var pinnedId = PinnedRuns.Of(player.Id);
        var pinnedRun = pinnedId == null ? null : player.Encounters.FirstOrDefault(e => e.EncounterId == pinnedId);
        if (pinnedRun == null)
        {
            return;
        }

        var rowHeight = PanelText.LargeRowHeight();
        var top = ImGui.GetCursorPosY();
        ImGui.SetCursorPosY(top + ((rowHeight - PanelText.HeadingHeight()) / 2f));
        PanelText.Heading(Language.PinnedRun);
        ImGui.SameLine();
        ImGui.SetCursorPosY(top);
        using (ImRaii.Group())
        {
            RatingMark.DrawBefore(EncounterRatings.Of(pinnedRun.EncounterId));

            DefaultTagLabel.Duty(pinnedRun.TerritoryTypeId, $"{pinnedRun.LocationName}  ({pinnedRun.Time})");
            if (DefaultTagLabel.HasVisibleMarkers(pinnedRun.MarkerIds))
            {
                ImGui.SameLine();
                DefaultTagLabel.Markers(pinnedRun.MarkerIds, pinnedRun.AllJobIds);
            }
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }

        if (ImGui.IsItemClicked())
        {
            this.Presenter.OpenEncounterFromPlayer(pinnedRun.EncounterId);
        }
    }

    #endregion

    #region Layout

    private static Columns LayOut(List<InfoLine> info, List<InfoLine> stats)
    {
        var infoValueX = MaxWidth(info, i => PanelText.HeadingWidth(i.Label)) + (LabelGap * ImGuiHelpers.GlobalScale);
        var statsLabelX = infoValueX + MaxWidth(info, i => MarkedName.Width(i.Value, i.Marks ?? [])) + (ColumnGap * ImGuiHelpers.GlobalScale);
        var statsValueX = statsLabelX + MaxWidth(stats, i => PanelText.HeadingWidth(i.Label)) + (LabelGap * ImGuiHelpers.GlobalScale);
        return new Columns(infoValueX, statsLabelX, statsValueX);
    }

    private static float MaxWidth(List<InfoLine> info_lines, Func<InfoLine, float> width_of)
    {
        return info_lines.Count == 0 ? 0f : info_lines.Max(width_of);
    }

    #endregion

    #region Actions

    private void OpenMeeting(PlayerEncounterView meeting)
    {
        if (meeting.Raid != null)
        {
            this.Presenter.OpenEventFromPlayer(meeting.Raid);
        }
        else if (meeting.GroupedRuns != null)
        {
            this.Presenter.OpenRunGroupFromPlayer(meeting.GroupedRuns);
        }
        else
        {
            this.Presenter.OpenEncounterFromPlayer(meeting.EncounterId);
        }
    }

    #endregion

    #region Loading

    private static string? PreviousText(string format, string? previous) => string.IsNullOrEmpty(previous) ? null : string.Format(format, previous);

    #endregion

    #region Nested Classes

    private readonly record struct InfoLine(string Label, string Value, string? Tooltip = null, PlayerMark[]? Marks = null);

    private readonly record struct Columns(float InfoValueX, float StatsLabelX, float StatsValueX);

    #endregion
}
