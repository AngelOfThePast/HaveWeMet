using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Windows.Helpers;
using static HaveWeMet.Windows.Components.RowTable;

namespace HaveWeMet.Windows.Components;

public class InteractionTable(Func<int, List<Interaction>> load)
{
    private const long ReloadIntervalMs = 1000;
    private const string SessionTooltip = "Open the session this happened in.";
    private const string VisitTooltip = "Open the zone visit this happened in.";
    private const string SortComboKey = "###Interaction_Sort";
    private const int SortComboWidth = 160;
    private static readonly string[] SortLabels = ["Oldest first", "Newest first"];
    private const string TimeLabel = "Time";
    private const string AreaPillId = "###Interaction_Area";
    private const string AreaLabel = "Area";
    private const string ServerLabel = "Server";
    private const string EmoteHeading = "Emote";
    private const string MessageHeading = "Message";
    private static readonly List<RowColumn<Interaction>> Columns =
    [
        new(EmoteHeading, row => EmoteLabel.Width(row.EmoteId, row.IsMessageHidden), row => EmoteLabel.Draw(row.EmoteId, row.IsFromYou, row.IsMessageHidden)),
        new(MessageHeading, MessageWidth, DrawMessage, HoldsPills: true),
    ];

    private List<Interaction> Rows = [];
    private int LoadedId;
    private long LoadedAt;

    public int PlayerCount => Rows.Select(row => row.PlayerId).Distinct().Count();

    public int EncounterCount => Rows.Select(row => row.EncounterId).Distinct().Count();

    public bool HasRows(int id)
    {
        if (id != LoadedId || Environment.TickCount64 - LoadedAt >= ReloadIntervalMs)
        {
            LoadedId = id;
            LoadedAt = Environment.TickCount64;
            Rows = load(id);
        }

        return Rows.Count > 0;
    }

    public void DrawEncounter(uint? worldId, Action<int> openPlayer, Action? openSession, Action? openVisit)
    {
        DrawTime(openSession);
        DrawArea(Rows[0], openVisit);
        if (worldId is { } id)
            PanelText.LabelValue(ServerLabel, Sheets.GetWorldNameById(id));

        PanelText.SectionBreak();
        DrawSortCombo();
        var layout = LayOut(Columns, Rows);
        DrawHeadings(layout);
        if (DrawRows(InSortOrder(Rows), layout) is { } clicked)
            openPlayer(clicked.PlayerId);
    }

    public void DrawEncounterList(bool showsArea, Action<int> openEncounter)
    {
        DrawSortCombo();
        PanelText.SectionBreak();
        InteractionList.Draw(InSortOrder(Rows), showsArea, openEncounter);
    }

    private static PluginConfig Config => ServiceContext.ConfigService.GetConfig();

    private static List<Interaction> InSortOrder(List<Interaction> newestFirst) =>
        Config.ShowNewestInteractionsFirst ? newestFirst : newestFirst.AsEnumerable().Reverse().ToList();

    private static void DrawSortCombo()
    {
        var selected = Config.ShowNewestInteractionsFirst ? 1 : 0;
        if (!Helper.Combo(SortComboKey, ref selected, SortLabels, SortComboWidth, false, false))
            return;

        Config.ShowNewestInteractionsFirst = selected == 1;
        ServiceContext.ConfigService.SaveConfig(Config);
    }

    private void DrawTime(Action? openSession)
    {
        if (openSession == null)
            PanelText.LabelValue(TimeLabel, TimeRange(Rows));
        else if (PanelText.LinkValue(TimeLabel, TimeRange(Rows), SessionTooltip))
            openSession();
    }

    private static void DrawArea(Interaction row, Action? openVisit)
    {
        var area = ZoneVisitNames.Name(row.TerritoryId, row.Ward);
        PanelText.LabelCenteredOn(AreaLabel, DefaultTagLabel.RowHeight);
        if (openVisit == null)
            DefaultTagLabel.Area(row.TerritoryId, area);
        else if (DefaultTagLabel.ClickableArea(AreaPillId, row.TerritoryId, area, VisitTooltip))
            openVisit();
    }

    private static Interaction? DrawRows(List<Interaction> rows, RowLayout<Interaction> layout)
    {
        Interaction? clicked = null;
        foreach (var row in rows)
        {
            var left = ImGui.GetCursorPosX();
            if (DefaultTagLabel.Row($"###Interaction_{row.Id}"))
                clicked = row;

            DrawCells(layout, row, left);
        }

        return clicked;
    }

    private static string TimeRange(List<Interaction> rows) =>
        EncounterFormat.LocalTimeRange(rows.Min(row => row.Created), rows.Max(row => row.Created));

    private static float MessageWidth(Interaction row) =>
        PlayerOf(row) is { } player ? EmoteSentence.Width(row.EmoteId, row.IsFromYou, player) : 0f;

    private static void DrawMessage(Interaction row)
    {
        if (PlayerOf(row) is { } player)
            EmoteSentence.Draw(row.EmoteId, row.IsFromYou, player);
    }

    private static Player? PlayerOf(Interaction row) => ServiceContext.PlayerCacheService.GetPlayer(row.PlayerId);
}
