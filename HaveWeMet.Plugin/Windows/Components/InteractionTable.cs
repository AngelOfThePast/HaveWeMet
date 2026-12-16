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
    private const string SortComboKey = "###Interaction_Sort";
    private const int SortComboWidth = 160;
    private static readonly string[] SortLabels = ["Oldest first", "Newest first"];
    private const string TimeLabel = "Time";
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

    public void DrawEncounter(uint? worldId, Action<int> openPlayer)
    {
        PanelText.LabelValue(TimeLabel, TimeRange(Rows));
        PanelText.LabelValue(AreaLabel, ZoneVisitNames.Name(Rows[0].TerritoryId, Rows[0].Ward));
        if (worldId is { } id)
            PanelText.LabelValue(ServerLabel, Sheets.GetWorldNameById(id));

        PanelText.SectionBreak();
        DrawSortCombo();
        var layout = LayOut(Columns, Rows);
        DrawHeadings(layout);
        if (DrawRows(InSortOrder(Rows), layout) is { } clicked)
            openPlayer(clicked.PlayerId);
    }

    public void DrawByEncounter(Action<int> openEncounter)
    {
        Interaction? clicked = null;
        DrawSortCombo();
        var layout = LayOut(Columns, Rows);
        foreach (var encounter in InSortOrder(Rows).GroupBy(row => row.EncounterId).Select(group => group.ToList()))
        {
            PanelText.SectionBreak();
            DrawPlace(encounter);
            clicked = DrawRows(encounter, layout) ?? clicked;
        }

        if (clicked != null)
            openEncounter(clicked.EncounterId);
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

    private static void DrawPlace(List<Interaction> encounter)
    {
        DefaultTagLabel.Area(encounter[0].TerritoryId, ZoneVisitNames.Name(encounter[0].TerritoryId, encounter[0].Ward));
        ImGui.SameLine();
        DefaultTagLabel.Text(TimeRange(encounter));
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
