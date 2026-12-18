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
    #region Fields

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

    #endregion

    #region Properties

    public int PlayerCount => Rows.Select(row => row.PlayerId).Distinct().Count();

    public int EncounterCount => Rows.Select(row => row.EncounterId).Distinct().Count();

    private static PluginConfig Config => ServiceContext.ConfigService.GetConfig();

    #endregion

    #region Methods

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
        {
            PanelText.LabelValue(ServerLabel, Sheets.GetWorldNameById(id));
        }

        PanelText.SectionBreak();
        DrawEmoteSortCombo();
        var layout = LayOut(Columns, Rows);
        DrawHeadings(layout);
        if (DrawRows(InOrder(Config.ShowNewestEmotesFirst), layout) is { } clicked)
        {
            openPlayer(clicked.PlayerId);
        }
    }

    public void DrawEncounterList(bool showsArea, Action<int> openEncounter)
    {
        DrawListSortCombo();
        PanelText.SectionBreak();
        InteractionList.Draw(InOrder(!Config.ShowOldestInteractionsFirstInLists), showsArea, openEncounter);
    }

    private List<Interaction> InOrder(bool isNewestFirst) =>
        isNewestFirst ? Rows : Rows.AsEnumerable().Reverse().ToList();

    private static void DrawEmoteSortCombo()
    {
        if (DrawSortCombo(Config.ShowNewestEmotesFirst) is not { } isNewestFirst)
        {
            return;
        }

        Config.ShowNewestEmotesFirst = isNewestFirst;
        ServiceContext.ConfigService.SaveConfig(Config);
    }

    private static void DrawListSortCombo()
    {
        if (DrawSortCombo(!Config.ShowOldestInteractionsFirstInLists) is not { } isNewestFirst)
        {
            return;
        }

        Config.ShowOldestInteractionsFirstInLists = !isNewestFirst;
        ServiceContext.ConfigService.SaveConfig(Config);
    }

    private static bool? DrawSortCombo(bool isNewestFirst)
    {
        var selected = isNewestFirst ? 1 : 0;
        return Helper.Combo(SortComboKey, ref selected, SortLabels, SortComboWidth, false, false) ? selected == 1 : null;
    }

    private void DrawTime(Action? openSession)
    {
        if (openSession == null)
        {
            PanelText.LabelValue(TimeLabel, TimeRange(Rows));
        }
        else if (PanelText.LinkValue(TimeLabel, TimeRange(Rows), SessionTooltip))
        {
            openSession();
        }
    }

    private static void DrawArea(Interaction row, Action? openVisit)
    {
        var area = ZoneVisitNames.Name(row.TerritoryId, row.Ward);
        PanelText.LabelCenteredOn(AreaLabel, DefaultTagLabel.RowHeight);
        if (openVisit == null)
        {
            DefaultTagLabel.Area(row.TerritoryId, area);
        }
        else if (DefaultTagLabel.ClickableArea(AreaPillId, row.TerritoryId, area, VisitTooltip))
        {
            openVisit();
        }
    }

    private static Interaction? DrawRows(List<Interaction> rows, RowLayout<Interaction> layout)
    {
        Interaction? clicked = null;
        foreach (var row in rows)
        {
            var left = ImGui.GetCursorPosX();
            if (DefaultTagLabel.Row($"###Interaction_{row.Id}"))
            {
                clicked = row;
            }

            DrawCells(layout, row, left);
        }

        return clicked;
    }

    private static string TimeRange(List<Interaction> rows) =>
        EncounterFormat.LocalTimeRange(rows.Min(row => row.Created), rows.Max(row => row.Created));

    private static float MessageWidth(Interaction row) =>
        PlayerOf(row) is { } player ? EmoteSentence.Width(row, player, TargetOf(row)) : 0f;

    private static void DrawMessage(Interaction row)
    {
        if (PlayerOf(row) is { } player)
        {
            EmoteSentence.Draw(row, player, TargetOf(row));
        }
    }

    private static Player? TargetOf(Interaction row) =>
        row.TargetPlayerId is { } targetId ? ServiceContext.PlayerCacheService.GetPlayer(targetId) : null;

    private static Player? PlayerOf(Interaction row) => ServiceContext.PlayerCacheService.GetPlayer(row.PlayerId);

    #endregion
}
