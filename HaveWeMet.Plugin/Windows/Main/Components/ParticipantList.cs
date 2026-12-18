using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows.Main.Components;

public readonly record struct Participant(int PlayerId, Player? Player, string Name, IReadOnlyList<uint> JobIds, IReadOnlyList<JobPair> JobPairs, int? Deaths, IReadOnlyList<uint> MarkerIds, int? Team = null, PvpScore? Score = null, PvpStatistics? Statistics = null, PvpTier? Tier = null, bool InParty = false, int? BrawlerScore = null)
{
    #region Properties

    public float RowHeight => DefaultTagLabel.RowsHeight(DefaultTagLabel.ClassRowCount(JobIds, JobPairs));

    public float CenterShift => (RowHeight - DefaultTagLabel.RowHeight) / 2f;

    public int RoleOrder =>
        JobRoleData.RoleOf(JobIds[0]) is { } role ? Array.IndexOf(JobRoleData.DisplayOrder, role) : int.MaxValue;

    #endregion

    #region Methods

    public static Participant Create(int playerId, IReadOnlyList<uint> jobIds, IReadOnlyList<JobPair> jobPairs, int? deaths, IReadOnlyList<uint> markerIds)
    {
        var player = ServiceContext.PlayerCacheService.GetPlayer(playerId);
        return new Participant(playerId, player, player?.Name ?? $"Player {playerId}", jobIds, jobPairs, deaths, markerIds);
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

    public static List<Participant> Sort(IEnumerable<Participant> participants) =>
        participants
            .OrderBy(participant => participant.RoleOrder)
            .ThenBy(participant => participant.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public static void Draw(string idPrefix, IReadOnlyList<Participant> participants, bool allowDeaths, Action<int> openPlayer, Action<int> openMenu, Action<Participant>? drawTeam = null, IReadOnlyList<StatColumn>? statColumns = null, bool marksParty = false, string? heading = null)
    {
        var layout = ColumnLayout.For(participants, allowDeaths, drawTeam != null, statColumns ?? [], marksParty);
        DrawHeadings(layout, heading ?? PanelLabels.Players(participants.Count));
        DrawRows(idPrefix, participants, layout, openPlayer, openMenu, drawTeam);
    }

    private static void DrawHeadings(ColumnLayout layout, string playersHeading)
    {
        if (layout.HasTeam)
        {
            PanelText.Heading(TeamHeading);
            LineLayout.SameLineAt(layout.Lead);
        }

        PanelText.Heading(playersHeading);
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

    private static void DrawRows(string idPrefix, IReadOnlyList<Participant> participants, ColumnLayout layout, Action<int> openPlayer, Action<int> openMenu, Action<Participant>? drawTeam)
    {
        for (var index = 0; index < participants.Count; index++)
        {
            var participant = participants[index];
            var rowStart = ImGui.GetCursorPos();
            var hasMarkers = DefaultTagLabel.HasVisibleMarkers(participant.MarkerIds);
            if (ImGui.Selectable($"###{idPrefix}_{index}", false, ImGuiSelectableFlags.None, new Vector2(0, participant.RowHeight + (hasMarkers ? MarkerLineHeight() : 0f))))
            {
                openPlayer(participant.PlayerId);
            }

            if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
            {
                openMenu(participant.PlayerId);
            }

            if (drawTeam != null)
            {
                DrawTeam(participant, drawTeam);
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

    private static float NameColumnWidth(IReadOnlyList<Participant> participants, bool marksParty)
    {
        var widestName = participants.Select(participant => NameWidth(participant, marksParty)).DefaultIfEmpty().Max();
        return Math.Max(MinNameColumnWidth, ((NameOffset + widestName) / ImGuiHelpers.GlobalScale) + NameColumnGap);
    }

    private static float NameWidth(Participant participant, bool marksParty)
    {
        var nameWidth = participant.Player is { } player ? PlayerNameText.WidthInPillRow(player) : DefaultTagLabel.TextWidth(participant.Name);
        return nameWidth + (IconsAfterName(participant, marksParty) * DefaultTagLabel.RowHeight);
    }

    private static float MarkerLineHeight() => DefaultTagLabel.RowHeight + ImGui.GetStyle().ItemSpacing.Y;

    private static void DrawMarkerLine(Participant participant, Vector2 rowStart, float lead)
    {
        var top = rowStart.Y + participant.RowHeight + ImGui.GetStyle().ItemSpacing.Y;
        var labelTop = top + ((DefaultTagLabel.RowHeight - PanelText.HeadingHeight()) / 2f);
        ImGui.SetCursorPos(new Vector2(rowStart.X + ((lead + MarkerIndent) * ImGuiHelpers.GlobalScale), labelTop));
        PanelText.Heading(participant.Team.HasValue ? MedalsHeading : MarkersHeading);
        ImGui.SameLine(0f, MarkerLabelGap * ImGuiHelpers.GlobalScale);
        ImGui.SetCursorPosY(top);
        DefaultTagLabel.Markers(participant.MarkerIds, participant.JobIds);
        ScrollCanvas.RequireLastItem();
    }

    private static string StatText(Participant participant, bool showsScores) =>
        (showsScores ? participant.Score?.ToString() : participant.Deaths?.ToString()) ?? string.Empty;

    private static void DrawTeam(Participant participant, Action<Participant> drawTeam)
    {
        MoveToCell(0f, participant);
        drawTeam(participant);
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

        if (participant.Player is { SeenCount: > 0 } player && ServiceContext.ConfigService.GetConfig().ShowTimesMetOnHover && ImGui.IsItemHovered())
        {
            ImGui.SetTooltip(MetText(TimesSeen.Meetings(player)));
        }
    }

    private static bool IsPartyFinderLeader(Participant participant) =>
        participant.MarkerIds.Contains((uint)EncounterMarker.PartyFinderLeader);

    private static bool QueuedTogether(Participant participant) =>
        participant.MarkerIds.Contains((uint)EncounterMarker.QueuedTogether);

    private static int IconsAfterName(Participant participant, bool marksParty) =>
        (marksParty && participant.InParty ? 1 : 0) + (IsPartyFinderLeader(participant) ? 1 : 0) + (QueuedTogether(participant) ? 1 : 0);

    private static void DrawIconsAfterName(Participant participant, bool marksParty)
    {
        var iconSize = DefaultTagLabel.RowHeight;
        var iconMin = new Vector2(ImGui.GetItemRectMax().X, ImGui.GetItemRectMin().Y);
        if (marksParty && participant.InParty)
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

    private static void DrawInsetIcon(uint iconId, Vector2 iconMin, float iconSize, string hoverText)
    {
        var inset = iconSize * (1f - InsetIconShare) / 2f;
        Helper.DrawGameIcon(iconId, iconMin + new Vector2(inset, inset), iconSize * InsetIconShare);
        ShowOnHover(iconMin, iconSize, hoverText);
    }

    private static void ShowOnHover(Vector2 iconMin, float iconSize, string text)
    {
        if (ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(iconMin, iconMin + new Vector2(iconSize, iconSize)))
        {
            ImGui.SetTooltip(text);
        }
    }

    private static string MetText(int timesMet) =>
        timesMet == 1 ? MetOnceText : string.Format(MetTimesFormat, timesMet);

    #endregion

    #region Nested Classes

    private readonly record struct ColumnLayout(bool HasTeam, bool ShowsScores, bool ShowsStat, IReadOnlyList<StatColumn> Columns, float Lead, float StatOffset, float ColumnsOffset, bool MarksParty)
    {
        #region Properties

        public float ClassOffset => ColumnsOffset + (Columns.Count * StatColumnWidth);

        #endregion

        #region Methods

        public float ColumnOffset(int column) => ColumnsOffset + (column * StatColumnWidth);

        public static ColumnLayout For(IReadOnlyList<Participant> participants, bool allowDeaths, bool hasTeam, IReadOnlyList<StatColumn> columns, bool marksParty)
        {
            var showsScores = allowDeaths && participants.Any(participant => participant.Score != null);
            var showsDeaths = allowDeaths && !showsScores && participants.Any(participant => participant.Deaths != null);
            var lead = hasTeam ? TeamColumnWidth : 0f;
            var statOffset = lead + NameColumnWidth(participants, marksParty);
            var columnsOffset = statOffset + (showsScores ? ScoreColumnWidth : showsDeaths ? DeathsColumnWidth : 0f);
            return new ColumnLayout(hasTeam, showsScores, showsScores || showsDeaths, columns, lead, statOffset, columnsOffset, marksParty);
        }

        #endregion
    }

    #endregion
}
