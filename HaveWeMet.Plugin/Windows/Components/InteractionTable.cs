using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using static HaveWeMet.RowTable;

namespace HaveWeMet;

public class InteractionTable
{
    #region Fields

    private readonly Func<int, List<Interaction>> Load;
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

    public int PlayerCount => this.Rows.Select(r => r.PlayerId)
                                       .Distinct()
                                       .Count();

    public int EncounterCount => this.Rows.Select(r => r.EncounterId)
                                          .Distinct()
                                          .Count();

    private static PluginConfig Config => ServiceContext.ConfigService.GetConfig();

    #endregion

    #region Constructors

    public InteractionTable(Func<int, List<Interaction>> load)
    {
        this.Load = load;
    }

    #endregion

    #region Methods

    public bool HasRows(int id)
    {
        if (id != this.LoadedId ||
            Environment.TickCount64 - this.LoadedAt >= ReloadIntervalMs)
        {
            this.LoadedId = id;
            this.LoadedAt = Environment.TickCount64;
            this.Rows = this.Load(id);
        }

        return this.Rows.Count > 0;
    }

    public void DrawEncounter(uint? world_id, Action<int> open_player, Action? open_session, Action? open_visit)
    {
        this.DrawTime(open_session);
        DrawArea(this.Rows[0], open_visit);
        if (world_id is { } id)
        {
            PanelText.LabelValue(ServerLabel, Sheets.GetWorldNameById(id));
        }

        PanelText.SectionBreak();
        DrawEmoteSortCombo();
        var layout = LayOut(Columns, this.Rows);
        DrawHeadings(layout);
        if (DrawRows(this.InOrder(Config.ShowNewestEmotesFirst), layout) is { } clicked)
        {
            open_player(clicked.PlayerId);
        }
    }

    public void DrawEncounterList(bool shows_area, Action<int> open_encounter)
    {
        DrawListSortCombo();
        PanelText.SectionBreak();
        InteractionList.Draw(this.InOrder(!Config.ShowOldestInteractionsFirstInLists), shows_area, open_encounter);
    }

    private List<Interaction> InOrder(bool is_newest_first)
    {
        return is_newest_first ? this.Rows : this.Rows.AsEnumerable()
                                                      .Reverse()
                                                      .ToList();
    }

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

    private static bool? DrawSortCombo(bool is_newest_first)
    {
        var selected = is_newest_first ? 1 : 0;
        return Helper.Combo(SortComboKey, ref selected, SortLabels, SortComboWidth, false, false) ? selected == 1 : null;
    }

    private void DrawTime(Action? open_session)
    {
        if (open_session == null)
        {
            PanelText.LabelValue(TimeLabel, TimeRange(this.Rows));
        }
        else if (PanelText.LinkValue(TimeLabel, TimeRange(this.Rows), SessionTooltip))
        {
            open_session();
        }
    }

    private static void DrawArea(Interaction row, Action? open_visit)
    {
        var area = ZoneVisitNames.Name(row.TerritoryId, row.Ward);
        PanelText.LabelCenteredOn(AreaLabel, DefaultTagLabel.RowHeight);
        if (open_visit == null)
        {
            DefaultTagLabel.Area(row.TerritoryId, area);
        }
        else if (DefaultTagLabel.ClickableArea(AreaPillId, row.TerritoryId, area, VisitTooltip))
        {
            open_visit();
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

    private static string TimeRange(List<Interaction> rows)
    {
        return EncounterFormat.LocalTimeRange(rows.Min(r => r.Created), rows.Max(r => r.Created));
    }

    private static float MessageWidth(Interaction row)
    {
        return PlayerOf(row) is { } player ? EmoteSentence.Width(row, player, TargetOf(row)) : 0f;
    }

    private static void DrawMessage(Interaction row)
    {
        if (PlayerOf(row) is { } player)
        {
            EmoteSentence.Draw(row, player, TargetOf(row));
        }
    }

    private static Player? TargetOf(Interaction row)
    {
        return row.TargetPlayerId is { } targetId ? ServiceContext.PlayerCacheService.GetPlayer(targetId) : null;
    }

    private static Player? PlayerOf(Interaction row)
    {
        return ServiceContext.PlayerCacheService.GetPlayer(row.PlayerId);
    }

    #endregion
}
