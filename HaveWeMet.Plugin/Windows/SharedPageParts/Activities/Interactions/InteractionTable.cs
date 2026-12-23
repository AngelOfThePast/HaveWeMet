using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using static HaveWeMet.RowTable;

namespace HaveWeMet;

public class InteractionTable
{
    #region Fields

    private const long ReloadIntervalMs = 1000;
    private const string SortComboKey = "###Interaction_Sort";
    private const int SortComboWidth = 160;
    private const string AreaPillId = "###Interaction_Area";

    #endregion

    #region Properties

    private Func<int, List<Interaction>> Load { get; }

    private static string[] SortLabels => [Language.OldestFirst, Language.NewestFirst];

    private static List<RowColumn<Interaction>> Columns =>
    [
        new(Language.Emote, i => EmoteLabel.Width(i.EmoteId, i.IsMessageHidden), i => EmoteLabel.Draw(i.EmoteId, i.IsFromYou, i.IsMessageHidden)),
        new(Language.Message, MessageWidth, DrawMessage, HoldsPills: true),
    ];

    private List<Interaction> ListedInteractions { get; set; } = [];
    private int LoadedId { get; set; }
    private long LoadedAt { get; set; }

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

    #region Drawing

    public void DrawEncounter(uint? world_id, Action<int> open_player, Action? open_session, Action? open_visit)
    {
        var timeRange = EncounterFormat.LocalTimeRange(this.ListedInteractions.Min(i => i.Created), this.ListedInteractions.Max(i => i.Created));
        if (open_session == null)
        {
            PanelText.LabelValue(Language.Time, timeRange);
        }
        else if (PanelText.LinkValue(Language.Time, timeRange, Language.OpenSessionTooltip))
        {
            open_session();
        }

        var newestInteraction = this.ListedInteractions[0];
        var area = ZoneVisitNames.Name(newestInteraction.TerritoryId, newestInteraction.Ward);
        PanelText.LabelCenteredOn(Language.Area, DefaultTagLabel.RowHeight);
        if (open_visit == null)
        {
            DefaultTagLabel.Area(newestInteraction.TerritoryId, area);
        }
        else if (DefaultTagLabel.ClickableArea(AreaPillId, newestInteraction.TerritoryId, area, Language.OpenVisitTooltip))
        {
            open_visit();
        }

        if (world_id != null)
        {
            PanelText.LabelValue(Language.Server, Sheets.GetWorldNameById(world_id.Value));
        }

        PanelText.SectionBreak();
        var isNewestFirst = Config.ShowNewestEmotesFirst;
        if (DrawSortCombo(ref isNewestFirst))
        {
            Config.ShowNewestEmotesFirst = isNewestFirst;
            ServiceContext.ConfigService.SaveConfig(Config);
        }

        var layout = LayOut(Columns, this.ListedInteractions);
        DrawHeadings(layout);
        var clicked = DrawRows(this.InOrder(Config.ShowNewestEmotesFirst), layout);
        if (clicked != null)
        {
            open_player(clicked.PlayerId);
        }
    }

    public void DrawEncounterList(bool shows_area, Action<int> open_encounter)
    {
        var isNewestFirst = !Config.ShowOldestInteractionsFirstInLists;
        if (DrawSortCombo(ref isNewestFirst))
        {
            Config.ShowOldestInteractionsFirstInLists = !isNewestFirst;
            ServiceContext.ConfigService.SaveConfig(Config);
        }

        PanelText.SectionBreak();
        InteractionList.Draw(this.InOrder(!Config.ShowOldestInteractionsFirstInLists), shows_area, open_encounter);
    }

    private static bool DrawSortCombo(ref bool is_newest_first)
    {
        var selected = is_newest_first ? 1 : 0;
        var isChanged = Dropdown.Draw(SortComboKey, ref selected, SortLabels, SortComboWidth);
        is_newest_first = selected == 1;
        return isChanged;
    }

    private static Interaction? DrawRows(IEnumerable<Interaction> interactions, RowLayout<Interaction> layout)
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

    private static void DrawMessage(Interaction shown_interaction)
    {
        var player = PlayerOf(shown_interaction);
        if (player != null)
        {
            EmoteSentence.Draw(shown_interaction, player, TargetOf(shown_interaction));
        }
    }

    #endregion

    #region Layout

    private static float MessageWidth(Interaction shown_interaction)
    {
        var player = PlayerOf(shown_interaction);
        return player == null ? 0f : EmoteSentence.Width(shown_interaction, player, TargetOf(shown_interaction));
    }

    #endregion

    #region Loading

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

    private IEnumerable<Interaction> InOrder(bool is_newest_first)
    {
        return is_newest_first ? this.ListedInteractions : this.ListedInteractions.AsEnumerable().Reverse();
    }

    #endregion

    #region Helpers

    private static Player? PlayerOf(Interaction shown_interaction) => ServiceContext.PlayerCacheService.GetPlayer(shown_interaction.PlayerId);

    private static Player? TargetOf(Interaction shown_interaction)
    {
        return shown_interaction.TargetPlayerId == null ? null : ServiceContext.PlayerCacheService.GetPlayer(shown_interaction.TargetPlayerId.Value);
    }

    #endregion
}
