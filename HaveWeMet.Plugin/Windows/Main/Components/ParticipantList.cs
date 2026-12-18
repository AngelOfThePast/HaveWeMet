using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace HaveWeMet;

public readonly record struct Participant(int PlayerId, Player? Player, string Name, IReadOnlyList<uint> JobIds, IReadOnlyList<JobPair> JobPairs, int? Deaths, IReadOnlyList<uint> MarkerIds, int? Team = null, PvpScore? Score = null, PvpStatistics? Statistics = null, PvpTier? Tier = null, bool InParty = false, int? BrawlerScore = null)
{
    #region Properties

    public float RowHeight => DefaultTagLabel.RowsHeight(DefaultTagLabel.ClassRowCount(this.JobIds, this.JobPairs));

    public float CenterShift => (this.RowHeight - DefaultTagLabel.RowHeight) / 2f;

    public int RoleOrder =>
        JobRoleData.RoleOf(this.JobIds[0]) is { } role ? Array.IndexOf(JobRoleData.DisplayOrder, role) : int.MaxValue;

    #endregion

    #region Methods

    public static Participant Create(int player_id, IReadOnlyList<uint> job_ids, IReadOnlyList<JobPair> job_pairs, int? deaths, IReadOnlyList<uint> marker_ids)
    {
        var player = ServiceContext.PlayerCacheService.GetPlayer(player_id);
        return new Participant(player_id, player, player?.Name ?? $"Player {player_id}", job_ids, job_pairs, deaths, marker_ids);
    }

    #endregion
}

public readonly record struct StatColumn(string Heading, Func<Participant, string> Text);

public static class ParticipantList
{
    #region Fields

    private const float MinNameColumnWidth = 220f;
    private const float NameColumnGap = 12f;
    private const float DeathsColumnWidth = 80f;
    private const float ScoreColumnWidth = 120f;
    private const uint PartyMemberIconId = 61522;
    private const string InPartyText = "This player was a part of your party.";
    private const string PartyFinderLeaderText = "This player put up the Party Finder listing.";
    private const float InsetIconShare = 0.8f;
    private const string ScoreHeading = "K / D / A";
    private const string TeamHeading = "Team";
    private const float TeamColumnWidth = 50f;
    private const float StatColumnWidth = 130f;
    private const float MarkerIndent = 24f;
    private const float MarkerLabelGap = 24f;
    private const float NameOffset = 2f;
    private const string MarkersHeading = "Markers";
    private const string MedalsHeading = "Medals";
    private const string MetOnceText = "You've met this player once";
    private const string MetTimesFormat = "You've met this player {0} times";

    #endregion

    #region Methods

    public static List<Participant> Sort(IEnumerable<Participant> participants)
    {
        return participants
            .OrderBy(p => p.RoleOrder)
            .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static void Draw(string id_prefix, IReadOnlyList<Participant> participants, bool allow_deaths, Action<int> open_player, Action<int> open_menu, Action<Participant>? draw_team = null, IReadOnlyList<StatColumn>? stat_columns = null, bool marks_party = false, string? heading = null)
    {
        var layout = ColumnLayout.For(participants, allow_deaths, draw_team != null, stat_columns ?? [], marks_party);
        DrawHeadings(layout, heading ?? PanelLabels.Players(participants.Count));
        DrawRows(id_prefix, participants, layout, open_player, open_menu, draw_team);
    }

    private static void DrawHeadings(ColumnLayout layout, string players_heading)
    {
        if (layout.HasTeam)
        {
            PanelText.Heading(TeamHeading);
            LineLayout.SameLineAt(layout.Lead);
        }

        PanelText.Heading(players_heading);
        if (layout.ShowsStat)
        {
            LineLayout.SameLineAt(layout.StatOffset);
            PanelText.Heading(layout.ShowsScores ? ScoreHeading : PanelLabels.Deaths);
        }

        for (var column = 0; column < layout.Columns.Count; column++)
        {
            LineLayout.SameLineAt(layout.ColumnOffset(column));
            PanelText.Heading(layout.Columns[column].Heading);
        }

        LineLayout.SameLineAt(layout.ClassOffset);
        PanelText.Heading(PanelLabels.Class);
        ScrollCanvas.RequireLastItem();
    }

    private static void DrawRows(string id_prefix, IReadOnlyList<Participant> participants, ColumnLayout layout, Action<int> open_player, Action<int> open_menu, Action<Participant>? draw_team)
    {
        for (var index = 0; index < participants.Count; index++)
        {
            var participant = participants[index];
            var rowStart = ImGui.GetCursorPos();
            var hasMarkers = DefaultTagLabel.HasVisibleMarkers(participant.MarkerIds);
            if (ImGui.Selectable($"###{id_prefix}_{index}", false, ImGuiSelectableFlags.None, new Vector2(0, participant.RowHeight + (hasMarkers ? MarkerLineHeight() : 0f))))
            {
                open_player(participant.PlayerId);
            }

            if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
            {
                open_menu(participant.PlayerId);
            }

            if (draw_team != null)
            {
                DrawTeam(participant, draw_team);
            }

            DrawName(participant, layout.Lead);
            DrawIconsAfterName(participant, layout.MarksParty);

            if (layout.ShowsStat)
            {
                MoveToCell(layout.StatOffset, participant);
                DefaultTagLabel.Text(StatText(participant, layout.ShowsScores));
            }

            for (var column = 0; column < layout.Columns.Count; column++)
            {
                MoveToCell(layout.ColumnOffset(column), participant);
                DefaultTagLabel.Text(layout.Columns[column].Text(participant));
            }

            LineLayout.SameLineAt(layout.ClassOffset);
            DefaultTagLabel.Classes(participant.JobIds, participant.JobPairs);
            ScrollCanvas.RequireLastItem();
            if (hasMarkers)
            {
                DrawMarkerLine(participant, rowStart, layout.Lead);
            }
        }
    }

    private static float NameColumnWidth(IReadOnlyList<Participant> participants, bool marks_party)
    {
        var widestName = participants.Select(p => NameWidth(p, marks_party))
                                     .DefaultIfEmpty()
                                     .Max();
        return Math.Max(MinNameColumnWidth, ((NameOffset + widestName) / ImGuiHelpers.GlobalScale) + NameColumnGap);
    }

    private static float NameWidth(Participant participant, bool marks_party)
    {
        var nameWidth = participant.Player is { } player ? PlayerNameText.WidthInPillRow(player) : DefaultTagLabel.TextWidth(participant.Name);
        return nameWidth + (IconsAfterName(participant, marks_party) * DefaultTagLabel.RowHeight);
    }

    private static float MarkerLineHeight()
    {
        return DefaultTagLabel.RowHeight + ImGui.GetStyle().ItemSpacing.Y;
    }

    private static void DrawMarkerLine(Participant participant, Vector2 row_start, float lead)
    {
        var top = row_start.Y + participant.RowHeight + ImGui.GetStyle().ItemSpacing.Y;
        var labelTop = top + ((DefaultTagLabel.RowHeight - PanelText.HeadingHeight()) / 2f);
        ImGui.SetCursorPos(new Vector2(row_start.X + ((lead + MarkerIndent) * ImGuiHelpers.GlobalScale), labelTop));
        PanelText.Heading(participant.Team.HasValue ? MedalsHeading : MarkersHeading);
        ImGui.SameLine(0f, MarkerLabelGap * ImGuiHelpers.GlobalScale);
        ImGui.SetCursorPosY(top);
        DefaultTagLabel.Markers(participant.MarkerIds, participant.JobIds);
        ScrollCanvas.RequireLastItem();
    }

    private static string StatText(Participant participant, bool shows_scores)
    {
        return (shows_scores ? participant.Score?.ToString() : participant.Deaths?.ToString()) ?? string.Empty;
    }

    private static void DrawTeam(Participant participant, Action<Participant> draw_team)
    {
        MoveToCell(0f, participant);
        draw_team(participant);
    }

    private static void MoveToCell(float offset, Participant participant)
    {
        LineLayout.SameLineAt(offset);
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + participant.CenterShift);
    }

    private static void DrawName(Participant participant, float lead)
    {
        var offset = NameOffset + (lead * ImGuiHelpers.GlobalScale);
        if (participant.Player == null)
        {
            PlayerNameText.DrawUnknownInPillRow(participant.Name, offset, participant.CenterShift);
        }
        else
        {
            PlayerNameText.DrawInPillRow(participant.Player, offset, participant.CenterShift);
        }

        if (participant.Player is { SeenCount: > 0 } player &&
            ServiceContext.ConfigService.GetConfig().ShowTimesMetOnHover &&
            ImGui.IsItemHovered())
        {
            ImGui.SetTooltip(MetText(TimesSeen.Meetings(player)));
        }
    }

    private static bool IsPartyFinderLeader(Participant participant)
    {
        return participant.MarkerIds.Contains((uint)EncounterMarker.PartyFinderLeader);
    }

    private static bool QueuedTogether(Participant participant)
    {
        return participant.MarkerIds.Contains((uint)EncounterMarker.QueuedTogether);
    }

    private static int IconsAfterName(Participant participant, bool marks_party)
    {
        return (marks_party &&
                participant.InParty ? 1 : 0) + (IsPartyFinderLeader(participant) ? 1 : 0) + (QueuedTogether(participant) ? 1 : 0);
    }

    private static void DrawIconsAfterName(Participant participant, bool marks_party)
    {
        var iconSize = DefaultTagLabel.RowHeight;
        var iconMin = new Vector2(ImGui.GetItemRectMax().X, ImGui.GetItemRectMin().Y);
        if (marks_party &&
            participant.InParty)
        {
            Helper.DrawGameIcon(PartyMemberIconId, iconMin, iconSize);
            ShowOnHover(iconMin, iconSize, InPartyText);
            iconMin.X += iconSize;
        }

        if (QueuedTogether(participant))
        {
            DrawInsetIcon(RouletteLabel.IconId, iconMin, iconSize, RouletteLabel.QueuedTogetherText);
            iconMin.X += iconSize;
        }

        if (IsPartyFinderLeader(participant))
        {
            DrawInsetIcon(PartyFinderListingView.RecruitingIconId, iconMin, iconSize, PartyFinderLeaderText);
        }
    }

    private static void DrawInsetIcon(uint icon_id, Vector2 icon_min, float icon_size, string hover_text)
    {
        var inset = icon_size * (1f - InsetIconShare) / 2f;
        Helper.DrawGameIcon(icon_id, icon_min + new Vector2(inset, inset), icon_size * InsetIconShare);
        ShowOnHover(icon_min, icon_size, hover_text);
    }

    private static void ShowOnHover(Vector2 icon_min, float icon_size, string text)
    {
        if (ImGui.IsWindowHovered() &&
            ImGui.IsMouseHoveringRect(icon_min, icon_min + new Vector2(icon_size, icon_size)))
        {
            ImGui.SetTooltip(text);
        }
    }

    private static string MetText(int times_met)
    {
        return times_met == 1 ? MetOnceText : string.Format(MetTimesFormat, times_met);
    }

    #endregion

    #region Nested Classes

    private readonly record struct ColumnLayout(bool HasTeam, bool ShowsScores, bool ShowsStat, IReadOnlyList<StatColumn> Columns, float Lead, float StatOffset, float ColumnsOffset, bool MarksParty)
    {
        #region Properties

        public float ClassOffset => this.ColumnsOffset + (this.Columns.Count * StatColumnWidth);

        #endregion

        #region Methods

        public float ColumnOffset(int column)
        {
            return this.ColumnsOffset + (column * StatColumnWidth);
        }

        public static ColumnLayout For(IReadOnlyList<Participant> participants, bool allow_deaths, bool has_team, IReadOnlyList<StatColumn> columns, bool marks_party)
        {
            var showsScores = allow_deaths &&
                              participants.Any(p => p.Score != null);
            var showsDeaths = allow_deaths &&
                              !showsScores &&
                              participants.Any(p => p.Deaths != null);
            var lead = has_team ? TeamColumnWidth : 0f;
            var statOffset = lead + NameColumnWidth(participants, marks_party);
            var columnsOffset = statOffset + (showsScores ? ScoreColumnWidth : showsDeaths ? DeathsColumnWidth : 0f);
            return new ColumnLayout(has_team, showsScores, showsScores ||
                                                           showsDeaths, columns, lead, statOffset, columnsOffset, marks_party);
        }

        #endregion
    }

    #endregion
}
