using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;

namespace HaveWeMet;

public class EncounterPage
{
    #region Fields

    private const int FirstTabIndex = 0;
    private const int RunsTabIndex = 1;

    #endregion

    #region Properties

    private IMainPresenter Presenter { get; }
    private EncounterPlayers Players { get; }
    private PartySettingsTab PartySettings { get; }
    private EncounterNotesTab Notes { get; } = new();
    private EncounterEventsTab Events { get; }
    private InteractionTable VisitInteractions { get; } = new(v => RepositoryContext.InteractionRepository.GetDuringVisit(v));
    private ScrollCanvas ContentCanvas { get; } = new("###EncounterPageContent");
    private ConfirmPrompt MergePrompt { get; } = new("##EncounterPageMergePrompt");

    private DutyPage DutyPage { get; }
    private PvpMatchPage PvpMatchPage { get; }
    private DeepDungeonRunPage DeepDungeonRunPage { get; }
    private HuntTrainPage HuntTrainPage { get; }
    private FateFarmPage FateFarmPage { get; }
    private ZoneVisitPage ZoneVisitPage { get; }
    private InteractionPage InteractionPage { get; }
    private EncounterEventPage EventPage { get; }
    private RunGroupPage RunGroupPage { get; }

    private EncounterPageBase? WholeEncounterPage { get; set; }
    private RunGroup? ParentRunGroup { get; set; }
    private bool IsDeepDungeonRun { get; set; }
    private bool HasEvents { get; set; }
    private int? EarlierVisitId { get; set; }
    private bool IsMerging { get; set; }

    public TabSelector Tabs { get; } = new("EncounterPageTabs");
    public EncounterEvent? CurrentEvent { get; private set; }
    public int OpenedEventId => this.CurrentEvent?.Id ?? 0;
    public bool IsRunGroupOpen { get; private set; }

    private string EventsTabLabel => this.IsDeepDungeonRun ? Language.FloorSets : Language.Events;

    private bool CanReturnToVisit => this.CurrentEvent != null;
    private bool CanReturnToRunGroup => this.ParentRunGroup != null && !this.IsRunGroupOpen;
    private bool CanReturn => this.Presenter.CanReturnToPlayer || this.Presenter.CanReturnToSession;
    private bool ShowsMedalToggle => this.WholeEncounterPage != null && this.CurrentEvent == null && MedalToggle.IsAvailable(this.WholeEncounterPage.OpenedEncounter.TerritoryTypeId);
    private bool ShowsMerge => this.CurrentEvent == null && this.EarlierVisitId != null;
    private bool ShowsMapPicker => this.WholeEncounterPage == this.ZoneVisitPage && this.CurrentEvent == null && ZoneVisitMap.HasMapChoice(this.ZoneVisitPage.OpenedEncounter.TerritoryTypeId);
    private bool HasFooter => this.CanReturnToVisit || this.CanReturnToRunGroup || this.CanReturn || this.ShowsMedalToggle || this.ShowsMerge || this.ShowsMapPicker;

    #endregion

    #region Constructors

    public EncounterPage(IMainPresenter presenter)
    {
        this.Presenter = presenter;
        this.Players = new EncounterPlayers(presenter);
        this.PartySettings = new PartySettingsTab(this.Players);
        this.Events = new EncounterEventsTab(this.OpenEvent, this.AfterEventDeleted);
        this.DutyPage = new DutyPage(presenter, this.Players);
        this.PvpMatchPage = new PvpMatchPage(presenter, this.Players);
        this.DeepDungeonRunPage = new DeepDungeonRunPage(presenter, this.Players);
        this.HuntTrainPage = new HuntTrainPage(presenter, this.Players);
        this.FateFarmPage = new FateFarmPage(presenter, this.Players);
        this.ZoneVisitPage = new ZoneVisitPage(presenter, this.Players);
        this.InteractionPage = new InteractionPage(presenter, this.Players);
        this.EventPage = new EncounterEventPage(presenter, this.Players);
        this.RunGroupPage = new RunGroupPage(presenter, this.Players);
    }

    #endregion

    #region Drawing

    public void Draw()
    {
        if (this.IsMerging && !FieldOpVisits.IsMergePending && this.EarlierVisitId != null)
        {
            this.IsMerging = false;
            this.Presenter.OpenEncounter(this.EarlierVisitId.Value);
        }

        this.MergePrompt.Draw();
        using var child = ImRaii.Child("###EncounterPage", new Vector2(-1, 0), false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        if (child.Success)
        {
            var footerHeight = this.HasFooter ? FooterButton.FooterHeight * ImGuiHelpers.GlobalScale : 0f;
            using (var canvas = this.ContentCanvas.Begin(new Vector2(-1, -footerHeight)))
            {
                if (canvas.IsVisible)
                {
                    this.DrawContent();
                }
            }

            this.DrawFooter();
        }
    }

    private void DrawContent()
    {
        if (this.WholeEncounterPage == null)
        {
            ImGui.TextUnformatted(Language.EncounterNotFound);
        }
        else if (this.CurrentEvent != null)
        {
            this.DrawPart(this.EventPage);
        }
        else if (this.IsRunGroupOpen)
        {
            this.DrawPart(this.RunGroupPage);
        }
        else
        {
            this.WholeEncounterPage.DrawHeading();
            RouletteLabel.UnderHeading(this.WholeEncounterPage.OpenedEncounter.RouletteId);
            PanelText.SectionBreak();
            this.Tabs.Draw(this.WholeEncounterTabs(this.WholeEncounterPage), show_single_tab: true);
        }
    }

    private void DrawPart(EncounterPageBase shown_page)
    {
        shown_page.DrawHeading();
        PanelText.SectionBreak();
        var tabs = shown_page.Tabs();
        this.AddPlayerSettingsTab(tabs);
        this.Tabs.Draw(tabs, show_single_tab: true);
    }

    private List<TabOption> WholeEncounterTabs(EncounterPageBase shown_page)
    {
        var tabs = shown_page.Tabs();
        if (shown_page.ListsInteractions && this.VisitInteractions.HasRows(shown_page.OpenedEncounter.Id))
        {
            tabs.Add(new TabOption(Language.Interactions, this.DrawInteractionsTab));
        }

        if (this.HasEvents)
        {
            tabs.Add(new TabOption(this.EventsTabLabel, this.Events.Draw));
        }

        var partyFinderListing = shown_page.PartyFinderListingWithoutRoom();
        if (partyFinderListing != null)
        {
            tabs.Add(new TabOption(Language.PartyFinder, () => DrawPartyFinderTab(partyFinderListing)));
        }

        this.AddPlayerSettingsTab(tabs);
        tabs.Add(new TabOption(Language.Notes, this.Notes.Draw));
        return tabs;
    }

    private void AddPlayerSettingsTab(List<TabOption> tabs)
    {
        if (this.Players.Participants.Count > 0)
        {
            tabs.Add(new TabOption(Language.PlayerSettings, this.PartySettings.Draw));
        }
    }

    private void DrawInteractionsTab() => this.VisitInteractions.DrawEncounterList(false, this.Presenter.OpenEncounter);

    private static void DrawPartyFinderTab(PartyFinderListingView listing)
    {
        using var block = ScrollCanvas.BeginBlock();
        listing.DrawPage();
    }

    private void DrawFooter()
    {
        var hasReturnButton = this.CanReturnToVisit || this.CanReturnToRunGroup;
        var hasBackButton = this.CanReturn;
        if (this.CanReturnToVisit)
        {
            this.DrawReturnToVisit();
        }

        if (this.CanReturnToRunGroup && FooterButton.DrawLeft(this.ParentRunGroup!.IsFocused ? Language.ReturnToAllRuns : Language.ReturnToFarm, Language.ReturnToFarmTooltip))
        {
            this.Presenter.ShowRunGroupInPlace(this.ParentRunGroup);
            this.Tabs.Select(RunsTabIndex);
        }

        if (hasBackButton)
        {
            this.DrawBackButton(hasReturnButton);
        }

        if (this.ShowsMedalToggle && MedalToggle.DrawFooterButton(hasBackButton, this.PvpMatchPage.AreMedalsHidden))
        {
            this.PvpMatchPage.AreMedalsHidden = !this.PvpMatchPage.AreMedalsHidden;
        }

        if (this.ShowsMerge)
        {
            this.DrawMergeButton(hasBackButton);
        }

        if (this.ShowsMapPicker)
        {
            if (hasReturnButton || hasBackButton)
            {
                ImGui.SameLine();
            }

            this.ZoneVisitPage.DrawMapPicker();
        }
    }

    private void DrawReturnToVisit()
    {
        if (this.WholeEncounterPage == null)
        {
            return;
        }

        ImGui.SetCursorPosX(ImGui.GetWindowContentRegionMin().X);
        var isClicked = DefaultTagLabel.ClickableDuty("###ReturnToVisit", this.WholeEncounterPage.OpenedEncounter.TerritoryTypeId, this.WholeEncounterPage.Title, $"{Language.ReturnTo} ");
        Gw.TooltipFor(ImGui.IsItemHovered(), this.IsDeepDungeonRun ? Language.ReturnToRunTooltip : Language.ReturnToVisitTooltip);
        if (isClicked)
        {
            this.CurrentEvent = null;
            this.ShowPlayersOf(this.WholeEncounterPage);
            this.Tabs.Select(this.WholeEncounterTabs(this.WholeEncounterPage).FindIndex(t => t.Label == this.EventsTabLabel));
        }
    }

    private void DrawBackButton(bool after_other_button)
    {
        var returnsToSession = this.Presenter.CanReturnToSession;
        var label = returnsToSession ? Language.BackToSession : Language.BackToPlayer;
        var tooltip = returnsToSession ? Language.BackToSessionTooltip : Language.BackToPlayerTooltip;
        if (after_other_button ? FooterButton.DrawAfterLast(label, tooltip) : FooterButton.DrawLeft(label, tooltip))
        {
            if (returnsToSession)
            {
                this.Presenter.ReturnToSession();
            }
            else
            {
                this.Presenter.ReturnToPlayer();
            }
        }
    }

    private void DrawMergeButton(bool after_other_button)
    {
        if (after_other_button)
        {
            ImGui.SameLine();
        }

        if (FooterButton.DrawRight(Language.MergeVisit, Language.MergeVisitTooltip, !this.IsMerging))
        {
            this.MergePrompt.AskToConfirm(string.Format(Language.MergeVisitQuestion, this.WholeEncounterPage?.Title), Language.Merge, this.MergeWithEarlierVisit);
        }
    }

    #endregion

    #region Actions

    public void Open(int encounter_id)
    {
        if (this.WholeEncounterPage?.OpenedEncounter.Id != encounter_id || this.IsRunGroupOpen)
        {
            this.Tabs.Select(FirstTabIndex);
        }

        this.CurrentEvent = null;
        this.IsRunGroupOpen = false;
        this.ParentRunGroup = RunGroups.Find(encounter_id);
        this.LoadPage(PlayerEncounterService.GetEncounter(encounter_id));
        this.LoadEvents(encounter_id);
        this.Notes.Load(encounter_id);
    }

    public void OpenRunGroup(RunGroup run_group)
    {
        this.Open(run_group.Latest.EncounterId);
        if (this.WholeEncounterPage != null)
        {
            this.IsRunGroupOpen = true;
            this.RunGroupPage.Load(this.WholeEncounterPage.OpenedEncounter, run_group);
            this.ShowPlayersOf(this.RunGroupPage);
            this.Tabs.Select(FirstTabIndex);
        }
    }

    public void OpenEvent(EncounterEvent encounter_event)
    {
        this.CurrentEvent = encounter_event;
        this.Tabs.Select(FirstTabIndex);
        if (this.WholeEncounterPage != null)
        {
            this.EventPage.Load(this.WholeEncounterPage.OpenedEncounter, encounter_event);
            this.ShowPlayersOf(this.EventPage);
        }
    }

    public void Close()
    {
        this.CurrentEvent = null;
        this.IsRunGroupOpen = false;
        this.ParentRunGroup = null;
        this.WholeEncounterPage = null;
    }

    private void AfterEventDeleted(bool encounter_remains)
    {
        if (!encounter_remains)
        {
            this.Presenter.HidePanel();
        }
        else if (this.WholeEncounterPage != null)
        {
            this.Open(this.WholeEncounterPage.OpenedEncounter.Id);
        }
    }

    private void MergeWithEarlierVisit()
    {
        if (this.WholeEncounterPage != null && this.EarlierVisitId != null)
        {
            FieldOpVisits.RequestMerge(this.WholeEncounterPage.OpenedEncounter.Id, this.EarlierVisitId.Value);
            this.IsMerging = true;
        }
    }

    #endregion

    #region Loading

    private void LoadPage(Encounter? opened_encounter)
    {
        this.WholeEncounterPage = opened_encounter == null ? null : this.PageFor(opened_encounter);
        if (this.WholeEncounterPage == null)
        {
            this.Players.Clear();
        }
        else
        {
            this.WholeEncounterPage.Load(opened_encounter!);
            this.ShowPlayersOf(this.WholeEncounterPage);
        }
    }

    private EncounterPageBase PageFor(Encounter opened_encounter)
    {
        if (opened_encounter.IsHuntTrain)
        {
            return this.HuntTrainPage;
        }

        if (opened_encounter.IsFateFarm)
        {
            return this.FateFarmPage;
        }

        if (opened_encounter.IsInteraction)
        {
            return this.InteractionPage;
        }

        if (opened_encounter.IsZoneVisit)
        {
            return this.ZoneVisitPage;
        }

        if (DeepDungeonSets.IsSet(opened_encounter.TerritoryTypeId))
        {
            return this.DeepDungeonRunPage;
        }

        return opened_encounter.IsPvpMatch() ? this.PvpMatchPage : this.DutyPage;
    }

    private void ShowPlayersOf(EncounterPageBase shown_page)
    {
        this.Players.Load(shown_page);
        this.PartySettings.Load();
    }

    private void LoadEvents(int encounter_id)
    {
        var territoryId = this.WholeEncounterPage?.OpenedEncounter.TerritoryTypeId ?? 0;
        var isFieldOpVisit = this.WholeEncounterPage != null && DutyCategories.IsFieldOpVisit(territoryId);
        this.IsDeepDungeonRun = this.WholeEncounterPage != null && DeepDungeonSets.IsSet(territoryId);
        this.HasEvents = this.IsDeepDungeonRun || isFieldOpVisit;
        this.EarlierVisitId = isFieldOpVisit && !this.IsDeepDungeonRun ? FieldOpVisits.EarlierVisit(encounter_id) : null;
        this.IsMerging = false;
        this.Events.Load(encounter_id, this.IsDeepDungeonRun);
    }

    #endregion
}
