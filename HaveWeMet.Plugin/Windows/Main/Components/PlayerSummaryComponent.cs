using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;
using HaveWeMet.Data;
using HaveWeMet.Domain;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Main.Presenters;
using HaveWeMet.Windows.ViewModels;

namespace HaveWeMet.Windows.Main.Components;

public class PlayerSummaryComponent : ViewComponent
{
    #region Fields

    private const float LabelGap = 30f;
    private const float ColumnGap = 60f;
    private const string OverworldSeenLabel = "Seen in the overworld";
    private static readonly InfoRow EmptyRow = new(string.Empty, string.Empty);
    private readonly IMainPresenter Presenter;
    private const string PinnedRunLabel = "Pinned Run";

    #endregion

    #region Constructors

    public PlayerSummaryComponent(IMainPresenter presenter)
    {
        Presenter = presenter;
    }

    #endregion

    #region Methods

    public override void Draw()
    {
        var player = Presenter.GetSelectedPlayer();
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
            DrawCharacterSummary(player);
        }
        else
        {
            NotMetNotice.Draw(player.Id);
            DrawPlayerSummary(player);
            DrawPinnedRun(player);
        }

        DrawClassBreakdown(player);
        if (!player.IsYourCharacter)
        {
            RecentHistory.Draw(player, OpenMeeting);
        }
    }

    private void OpenMeeting(PlayerEncounterView meeting)
    {
        if (meeting.Raid is { } raid)
        {
            Presenter.OpenEventFromPlayer(raid);
        }
        else if (meeting.Farm is { } farm)
        {
            Presenter.OpenFarmFromPlayer(farm);
        }
        else
        {
            Presenter.OpenEncounterFromPlayer(meeting.EncounterId);
        }
    }

    private static void DrawCharacterSummary(PlayerView player)
    {
        List<InfoRow> info =
        [
            new(Language.Name, player.Name),
            new(Language.Homeworld, player.HomeWorld),
            new(Language.FreeCompany, player.FreeCompany),
        ];
        var columns = LayOut(info, []);
        PanelText.Heading(Language.PlayerInfo);
        foreach (var row in info)
        {
            DrawLine(row, null, columns);
        }
    }

    private static void DrawPlayerSummary(PlayerView player)
    {
        List<InfoRow> info =
        [
            new(Language.Name, player.Name, PreviousText(Language.PreviouslyKnownAs, player.PreviousNames)),
            new(Language.Homeworld, player.HomeWorld, PreviousText(Language.PreviouslyOn, player.PreviousWorlds)),
            new(Language.FreeCompany, player.FreeCompany),
            new(Language.Appearance, player.Appearance),
        ];
        List<InfoRow> stats =
        [
            new(Language.FirstSeen, player.FirstSeen),
            new(Language.LastSeen, player.LastSeen),
            new(Language.LastLocation, player.LastLocation, player.LastLocationNote),
            new(Language.SeenCount, player.SeenCount),
        ];
        if (player.OverworldSeenCount.Length > 0)
        {
            stats.Add(new InfoRow(OverworldSeenLabel, player.OverworldSeenCount));
        }

        var columns = LayOut(info, stats);
        DrawHeadings(columns);
        for (var index = 0; index < Math.Max(info.Count, stats.Count); index++)
        {
            DrawLine(index < info.Count ? info[index] : EmptyRow, index < stats.Count ? stats[index] : null, columns);
        }
    }

    private static string? PreviousText(string format, string? previous) =>
        string.IsNullOrEmpty(previous) ? null : string.Format(format, previous);

    private static Columns LayOut(List<InfoRow> info, List<InfoRow> stats)
    {
        var infoValueX = MaxWidth(info, row => PanelText.HeadingWidth(row.Label)) + (LabelGap * ImGuiHelpers.GlobalScale);
        var statsLabelX = infoValueX + MaxWidth(info, row => DefaultTagLabel.TextWidth(row.Value)) + (ColumnGap * ImGuiHelpers.GlobalScale);
        var statsValueX = statsLabelX + MaxWidth(stats, row => PanelText.HeadingWidth(row.Label)) + (LabelGap * ImGuiHelpers.GlobalScale);
        return new Columns(infoValueX, statsLabelX, statsValueX);
    }

    private static float MaxWidth(List<InfoRow> rows, Func<InfoRow, float> width) => rows.Count == 0 ? 0f : rows.Max(width);

    private static void DrawHeadings(Columns columns)
    {
        var left = ImGui.GetCursorPosX();
        PanelText.Heading(Language.PlayerInfo);
        ImGui.SameLine();
        ImGui.SetCursorPosX(left + columns.StatsLabelX);
        PanelText.Heading(Language.PlayerStats);
    }

    private static void DrawLine(InfoRow info, InfoRow? stats, Columns columns)
    {
        var left = ImGui.GetCursorPosX();
        var top = ImGui.GetCursorPosY();
        DrawCell(info, new Vector2(left, top), left + columns.InfoValueX);
        if (stats is not { } statsRow)
        {
            return;
        }

        ImGui.SameLine();
        DrawCell(statsRow, new Vector2(left + columns.StatsLabelX, top), left + columns.StatsValueX);
    }

    private static void DrawCell(InfoRow row, Vector2 labelPos, float valueX)
    {
        var rowHeight = PanelText.LargeRowHeight();
        ImGui.SetCursorPos(labelPos with { Y = labelPos.Y + ((rowHeight - PanelText.HeadingHeight()) / 2f) });
        PanelText.Heading(row.Label);
        ImGui.SameLine();
        ImGui.SetCursorPos(new Vector2(valueX, labelPos.Y));
        DefaultTagLabel.Text(row.Value, null, rowHeight);
        if (row.Tooltip is { } tooltip)
        {
            Gw.Tooltip(tooltip);
        }
    }

    private void DrawPinnedRun(PlayerView player)
    {
        var pinnedId = PinnedRuns.Of(player.Id);
        if (pinnedId == null || player.Encounters.FirstOrDefault(encounter => encounter.EncounterId == pinnedId) is not { } run)
        {
            return;
        }

        var rowHeight = PanelText.LargeRowHeight();
        var top = ImGui.GetCursorPosY();
        ImGui.SetCursorPosY(top + ((rowHeight - PanelText.HeadingHeight()) / 2f));
        PanelText.Heading(PinnedRunLabel);
        ImGui.SameLine();
        ImGui.SetCursorPosY(top);
        using (ImRaii.Group())
        {
            RatingMark.DrawBefore(EncounterRatings.Of(run.EncounterId));

            DefaultTagLabel.Duty(run.TerritoryTypeId, $"{run.LocationName}  ({run.Time})");
            if (DefaultTagLabel.HasVisibleMarkers(run.MarkerIds))
            {
                ImGui.SameLine();
                DefaultTagLabel.Markers(run.MarkerIds, run.AllJobIds);
            }
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }

        if (ImGui.IsItemClicked())
        {
            Presenter.OpenEncounterFromPlayer(run.EncounterId);
        }
    }

    private static void DrawClassBreakdown(PlayerView player)
    {
        var counted = player.Encounters
            .Where(encounter => encounter.LocationType != LocationType.Overworld && !DutyCategories.IsFieldOpVisit(encounter.TerritoryTypeId))
            .Concat(player.FieldOpRaids);
        ClassBreakdown.Draw(ClassBreakdown.JobsPerMeeting(counted).Concat(player.FieldOpVisitJobs.SelectMany(jobIds => jobIds)));
    }

    #endregion

    #region Nested Classes

    private readonly record struct InfoRow(string Label, string Value, string? Tooltip = null);

    private readonly record struct Columns(float InfoValueX, float StatsLabelX, float StatsValueX);

    #endregion
}
