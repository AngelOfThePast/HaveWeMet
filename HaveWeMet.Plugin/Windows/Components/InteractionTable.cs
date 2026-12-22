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
        new(EmoteHeading, i => EmoteLabel.Width(i.EmoteId, i.IsMessageHidden), i => EmoteLabel.Draw(i.EmoteId, i.IsFromYou, i.IsMessageHidden)),
        new(MessageHeading, MessageWidth, DrawMessage, HoldsPills: true),
    ];
    private List<Interaction> ListedInteractions = [];
    private int LoadedId;
    private long LoadedAt;

    #endregion

    #region Properties

    public int PlayerCount => this.ListedInteractions.Select(i => i.PlayerId)
                                                     .Distinct()
                                                     .Count();

    public int EncounterCount => this.ListedInteractions.Select(i => i.EncounterId)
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

    public bool HasRows(int encounter_id)
    {
        if (encounter_id != this.LoadedId || Environment.TickCount64 - this.LoadedAt >= ReloadIntervalMs)
        {
            this.LoadedId = encounter_id;
            this.LoadedAt = Environment.TickCount64;
            this.ListedInteractions = this.Load(encounter_id);
        }

        return this.ListedInteractions.Count > 0;
    }

    public void DrawEncounter(uint? world_id, Action<int> open_player, Action? open_session, Action? open_visit)
    {
        var timeRange = EncounterFormat.LocalTimeRange(this.ListedInteractions.Min(i => i.Created), this.ListedInteractions.Max(i => i.Created));
        if (open_session == null)
        {
            PanelText.LabelValue(TimeLabel, timeRange);
        }
        else if (PanelText.LinkValue(TimeLabel, timeRange, SessionTooltip))
        {
            open_session();
        }

        var newestInteraction = this.ListedInteractions[0];
        var area = ZoneVisitNames.Name(newestInteraction.TerritoryId, newestInteraction.Ward);
        PanelText.LabelCenteredOn(AreaLabel, DefaultTagLabel.RowHeight);
        if (open_visit == null)
        {
            DefaultTagLabel.Area(newestInteraction.TerritoryId, area);
        }
        else if (DefaultTagLabel.ClickableArea(AreaPillId, newestInteraction.TerritoryId, area, VisitTooltip))
        {
            open_visit();
        }

        if (world_id is { } visitWorldId)
        {
            PanelText.LabelValue(ServerLabel, Sheets.GetWorldNameById(visitWorldId));
        }

        PanelText.SectionBreak();

        if (DrawSortCombo(Config.ShowNewestEmotesFirst) is { } isNewestFirst)
        {
            Config.ShowNewestEmotesFirst = isNewestFirst;
            ServiceContext.ConfigService.SaveConfig(Config);
        }

        var layout = LayOut(Columns, this.ListedInteractions);
        DrawHeadings(layout);
        if (DrawRows(this.InOrder(Config.ShowNewestEmotesFirst), layout) is { } clicked)
        {
            open_player(clicked.PlayerId);
        }
    }

    public void DrawEncounterList(bool shows_area, Action<int> open_encounter)
    {
        if (DrawSortCombo(!Config.ShowOldestInteractionsFirstInLists) is { } isNewestFirst)
        {
            Config.ShowOldestInteractionsFirstInLists = !isNewestFirst;
            ServiceContext.ConfigService.SaveConfig(Config);
        }

        PanelText.SectionBreak();
        InteractionList.Draw(this.InOrder(!Config.ShowOldestInteractionsFirstInLists), shows_area, open_encounter);
    }

    private List<Interaction> InOrder(bool is_newest_first)
    {
        return is_newest_first ? this.ListedInteractions : this.ListedInteractions.AsEnumerable()
                                                                                  .Reverse()
                                                                                  .ToList();
    }

    private static bool? DrawSortCombo(bool is_newest_first)
    {
        var selected = is_newest_first ? 1 : 0;
        return Helper.Combo(SortComboKey, ref selected, SortLabels, SortComboWidth, false, false) ? selected == 1 : null;
    }

    private static Interaction? DrawRows(List<Interaction> interactions, RowLayout<Interaction> layout)
    {
        Interaction? clicked = null;
        foreach (var listedInteraction in interactions)
        {
            var left = ImGui.GetCursorPosX();
            if (DefaultTagLabel.ClickableRow($"###Interaction_{listedInteraction.Id}"))
            {
                clicked = listedInteraction;
            }

            DrawCells(layout, listedInteraction, left);
        }

        return clicked;
    }

    private static float MessageWidth(Interaction shown_interaction)
    {
        return PlayerOf(shown_interaction) is { } player ? EmoteSentence.Width(shown_interaction, player, TargetOf(shown_interaction)) : 0f;
    }

    private static void DrawMessage(Interaction shown_interaction)
    {
        if (PlayerOf(shown_interaction) is { } player)
        {
            EmoteSentence.Draw(shown_interaction, player, TargetOf(shown_interaction));
        }
    }

    private static Player? TargetOf(Interaction shown_interaction)
    {
        return shown_interaction.TargetPlayerId is { } targetId ? ServiceContext.PlayerCacheService.GetPlayer(targetId) : null;
    }

    private static Player? PlayerOf(Interaction shown_interaction)
    {
        return ServiceContext.PlayerCacheService.GetPlayer(shown_interaction.PlayerId);
    }

    #endregion
}
