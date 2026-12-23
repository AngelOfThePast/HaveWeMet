using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace HaveWeMet;

public static class ParticipantList
{
    #region Fields

    private const float MinNameColumnWidth = 220f;
    private const float NameColumnGap = 12f;
    private const float DeathsColumnWidth = 80f;
    private const float ScoreColumnWidth = 120f;
    private const uint PartyMemberIconId = 61522;
    private const float InsetIconShare = 0.8f;
    private const float TeamColumnWidth = 50f;
    private const float StatColumnWidth = 130f;
    private const float MarkerIndent = 24f;
    private const float MarkerHeadingGap = 24f;
    private const float NameOffset = 2f;

    #endregion

    #region Drawing

    public static void Draw(string id_prefix, IReadOnlyList<Participant> participants, bool allow_deaths, Action<int> open_player, Action<int> open_menu, Action<Participant>? draw_team = null, IReadOnlyList<StatColumn>? stat_columns = null, bool marks_party = false, string? heading = null)
    {
        var layout = LayoutFor(participants, allow_deaths, draw_team != null, stat_columns ?? [], marks_party);
        if (layout.HasTeam)
        {
            PanelText.Heading(Language.Team);
            LineLayout.SameLineAt(layout.Lead);
        }

        PanelText.Heading(heading ?? PanelLabels.Players(participants.Count));
        if (layout.ShowsStat)
        {
            LineLayout.SameLineAt(layout.StatOffset);
            PanelText.Heading(layout.ShowsScores ? Language.KillsDeathsAssists : Language.Deaths);
        }

        for (var column = 0; column < layout.Columns.Count; column++)
        {
            LineLayout.SameLineAt(ColumnOffset(layout, column));
            PanelText.Heading(layout.Columns[column].Heading);
        }

        LineLayout.SameLineAt(layout.ClassOffset);
        PanelText.Heading(Language.Class);
        ScrollCanvas.RequireLastItem();

        DrawRows(id_prefix, participants, layout, open_player, open_menu, draw_team);
    }

    private static void DrawRows(string id_prefix, IReadOnlyList<Participant> participants, ColumnLayout layout, Action<int> open_player, Action<int> open_menu, Action<Participant>? draw_team)
    {
        for (var index = 0; index < participants.Count; index++)
        {
            var participant = participants[index];
            var rowStart = ImGui.GetCursorPos();
            var hasMarkers = DefaultTagLabel.HasVisibleMarkers(participant.MarkerIds);
            var rowSize = new Vector2(0, participant.RowHeight + (hasMarkers ? DefaultTagLabel.RowHeight + ImGui.GetStyle().ItemSpacing.Y : 0f));
            if (ImGui.Selectable($"###{id_prefix}_{index}", false, ImGuiSelectableFlags.None, rowSize))
            {
                open_player(participant.PlayerId);
            }

            if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
            {
                open_menu(participant.PlayerId);
            }

            if (draw_team != null)
            {
                MoveToCell(0f, participant);
                draw_team(participant);
            }

            DrawName(participant, layout);
            DrawIconsAfterName(participant, layout);
            DrawStats(participant, layout);
            LineLayout.SameLineAt(layout.ClassOffset);
            DefaultTagLabel.Classes(participant.JobIds, participant.JobPairs);
            ScrollCanvas.RequireLastItem();
            if (hasMarkers)
            {
                DrawMarkers(participant, layout, rowStart);
            }
        }
    }

    private static void DrawName(Participant participant, ColumnLayout layout)
    {
        var offset = NameOffset + (layout.Lead * ImGuiHelpers.GlobalScale);
        if (participant.Player == null)
        {
            PlayerNameText.DrawUnknownInPillRow(participant.Name, offset, participant.CenterShift);
            return;
        }

        PlayerNameText.DrawInPillRow(participant.Player, offset, participant.CenterShift);
        if (participant.Player.SeenCount > 0 && ServiceContext.ConfigService.GetConfig().ShowTimesMetOnHover && ImGui.IsItemHovered())
        {
            ImGui.SetTooltip(MetText(TimesSeen.Meetings(participant.Player)));
        }
    }

    private static string MetText(int times_met)
    {
        return times_met == 1 ? Language.MetOnce : string.Format(Language.MetTimes, times_met);
    }

    private static void DrawIconsAfterName(Participant participant, ColumnLayout layout)
    {
        var iconSize = DefaultTagLabel.RowHeight;
        var iconMin = new Vector2(ImGui.GetItemRectMax().X, ImGui.GetItemRectMin().Y);
        if (layout.MarksParty && participant.InParty)
        {
            GameIcon.Draw(PartyMemberIconId, iconMin, iconSize);
            ShowOnHover(iconMin, iconSize, Language.InYourPartyTooltip);
            iconMin.X += iconSize;
        }

        if (QueuedTogether(participant))
        {
            DrawInsetIcon(RouletteLabel.IconId, iconMin, iconSize, Language.QueuedTogether);
            iconMin.X += iconSize;
        }

        if (IsPartyFinderLeader(participant))
        {
            DrawInsetIcon(PartyFinderListingView.RecruitingIconId, iconMin, iconSize, Language.PartyFinderLeaderTooltip);
        }
    }

    private static void DrawInsetIcon(uint icon_id, Vector2 icon_min, float icon_size, string hover_text)
    {
        var inset = icon_size * (1f - InsetIconShare) / 2f;
        GameIcon.Draw(icon_id, icon_min + new Vector2(inset, inset), icon_size * InsetIconShare);
        ShowOnHover(icon_min, icon_size, hover_text);
    }

    private static void ShowOnHover(Vector2 icon_min, float icon_size, string tooltip)
    {
        if (ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(icon_min, icon_min + new Vector2(icon_size, icon_size)))
        {
            ImGui.SetTooltip(tooltip);
        }
    }

    private static void DrawStats(Participant participant, ColumnLayout layout)
    {
        if (layout.ShowsStat)
        {
            var statText = layout.ShowsScores ? participant.Score?.ToString() : participant.Deaths?.ToString();
            MoveToCell(layout.StatOffset, participant);
            DefaultTagLabel.Text(statText ?? string.Empty);
        }

        for (var column = 0; column < layout.Columns.Count; column++)
        {
            MoveToCell(ColumnOffset(layout, column), participant);
            DefaultTagLabel.Text(layout.Columns[column].Text(participant));
        }
    }

    private static void DrawMarkers(Participant participant, ColumnLayout layout, Vector2 row_start)
    {
        var top = row_start.Y + participant.RowHeight + ImGui.GetStyle().ItemSpacing.Y;
        var headingTop = top + ((DefaultTagLabel.RowHeight - PanelText.HeadingHeight()) / 2f);
        ImGui.SetCursorPos(new Vector2(row_start.X + ((layout.Lead + MarkerIndent) * ImGuiHelpers.GlobalScale), headingTop));
        PanelText.Heading(participant.Team == null ? Language.Markers : Language.Medals);
        ImGui.SameLine(0f, MarkerHeadingGap * ImGuiHelpers.GlobalScale);
        ImGui.SetCursorPosY(top);
        DefaultTagLabel.Markers(participant.MarkerIds, participant.JobIds);
        ScrollCanvas.RequireLastItem();
    }

    #endregion

    #region Layout

    private static ColumnLayout LayoutFor(IReadOnlyList<Participant> participants, bool allow_deaths, bool has_team, IReadOnlyList<StatColumn> columns, bool marks_party)
    {
        var showsScores = allow_deaths && participants.Any(p => p.Score != null);
        var showsDeaths = allow_deaths && !showsScores && participants.Any(p => p.Deaths != null);
        var deathsWidth = showsDeaths ? DeathsColumnWidth : 0f;
        var lead = has_team ? TeamColumnWidth : 0f;
        var statOffset = lead + NameColumnWidth(participants, marks_party);
        var columnsOffset = statOffset + (showsScores ? ScoreColumnWidth : deathsWidth);
        return new ColumnLayout(has_team, showsScores, showsScores || showsDeaths, columns, lead, statOffset, columnsOffset, marks_party);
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
        var nameWidth = participant.Player == null ? DefaultTagLabel.TextWidth(participant.Name) : PlayerNameText.WidthInPillRow(participant.Player);
        return nameWidth + (IconsAfterName(participant, marks_party) * DefaultTagLabel.RowHeight);
    }

    private static int IconsAfterName(Participant participant, bool marks_party)
    {
        bool[] shownIcons = [marks_party && participant.InParty, QueuedTogether(participant), IsPartyFinderLeader(participant)];
        return shownIcons.Count(i => i);
    }

    private static float ColumnOffset(ColumnLayout layout, int column)
    {
        return layout.ColumnsOffset + (column * StatColumnWidth);
    }

    private static void MoveToCell(float offset, Participant participant)
    {
        LineLayout.SameLineAt(offset);
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + participant.CenterShift);
    }

    #endregion

    #region Answers

    public static List<Participant> Sort(IEnumerable<Participant> participants)
    {
        return participants.OrderBy(p => p.RoleOrder)
                           .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
                           .ToList();
    }

    #endregion

    #region Helpers

    private static bool QueuedTogether(Participant participant) => participant.MarkerIds.Contains((uint)EncounterMarker.QueuedTogether);

    private static bool IsPartyFinderLeader(Participant participant) => participant.MarkerIds.Contains((uint)EncounterMarker.PartyFinderLeader);

    #endregion

    #region Nested Classes

    private readonly record struct ColumnLayout(bool HasTeam, bool ShowsScores, bool ShowsStat, IReadOnlyList<StatColumn> Columns, float Lead, float StatOffset, float ColumnsOffset, bool MarksParty)
    {
        #region Properties

        public float ClassOffset => this.ColumnsOffset + (this.Columns.Count * StatColumnWidth);

        #endregion
    }

    #endregion
}

public readonly record struct Participant(int PlayerId, Player? Player, string Name, IReadOnlyList<uint> JobIds, IReadOnlyList<JobPair> JobPairs, int? Deaths, IReadOnlyList<uint> MarkerIds, int? Team = null, PvpScore? Score = null, PvpStatistics? Statistics = null, PvpTier? Tier = null, bool InParty = false, int? BrawlerScore = null)
{
    #region Properties

    public float RowHeight => DefaultTagLabel.RowsHeight(DefaultTagLabel.ClassRowCount(this.JobIds, this.JobPairs));

    public float CenterShift => (this.RowHeight - DefaultTagLabel.RowHeight) / 2f;

    public JobRole? Role => JobRoleLookup.RoleOf(this.JobIds[0]);

    public int RoleOrder => this.Role == null ? int.MaxValue : Array.IndexOf(JobRoleLookup.DisplayOrder, this.Role.Value);

    #endregion

    #region Get

    public static Participant Create(int player_id, IReadOnlyList<uint> job_ids, IReadOnlyList<JobPair> job_pairs, int? deaths, IReadOnlyList<uint> marker_ids)
    {
        var knownPlayer = ServiceContext.PlayerCacheService.GetPlayer(player_id);
        return new Participant(player_id, knownPlayer, knownPlayer?.Name ?? string.Format(Language.UnknownPlayer, player_id), job_ids, job_pairs, deaths, marker_ids);
    }

    #endregion
}

public readonly record struct StatColumn(string Heading, Func<Participant, string> Text);
