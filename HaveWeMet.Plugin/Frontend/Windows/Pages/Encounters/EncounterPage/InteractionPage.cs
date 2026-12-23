using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public class InteractionPage : EncounterPageBase
{
    #region Properties

    private InteractionTable Interactions { get; } = new(e => RepositoryContext.InteractionRepository.GetByEncounter(e));
    private int? VisitId { get; set; }

    #endregion

    #region Constructors

    public InteractionPage(IMainPresenter presenter, EncounterPlayers players) : base(presenter, players) { }

    #endregion

    #region Drawing

    public override void DrawHeading()
    {
        var playerNames = this.Players.Participants.Select(p => p.Name)
                                                   .ToList();
        InteractionLabel.Heading(EncounterFormat.LocalTime(this.OpenedEncounter.Created), playerNames);
    }

    private void DrawInteractions()
    {
        if (!this.Interactions.HasRows(this.OpenedEncounter.Id))
        {
            return;
        }

        if (this.Interactions.PlayerCount != this.Players.Participants.Count)
        {
            this.Players.Reload();
        }

        Action? openVisit = this.VisitId == null ? null : this.OpenVisit;
        Action? openSession = this.VisitId == null || this.OpenedEncounter.SessionStarted == null ? null : this.OpenSession;
        this.Interactions.DrawEncounter(this.OpenedEncounter.WorldId, this.Players.OpenPlayer, openSession, openVisit);
    }

    #endregion

    #region Actions

    private void OpenVisit() => this.Presenter.OpenEncounter(this.VisitId!.Value);

    private void OpenSession() => this.Presenter.OpenSession(this.OpenedEncounter.SessionStarted!.Value);

    #endregion

    #region Loading

    public override void Load(Encounter opened_encounter)
    {
        base.Load(opened_encounter);
        this.Title = ZoneVisitNames.Name(opened_encounter.TerritoryTypeId, opened_encounter.Ward);
        this.VisitId = RepositoryContext.InteractionRepository.FindVisitId(opened_encounter.Id);
    }

    public override List<TabOption> Tabs()
    {
        var tabs = new List<TabOption> { new(Language.Interactions, this.DrawInteractions) };
        if (this.Players.Participants.Count > 1)
        {
            tabs.Add(new TabOption(Language.Players, this.DrawPlayers));
        }

        return tabs;
    }

    #endregion
}
