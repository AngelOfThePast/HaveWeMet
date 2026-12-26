using System.Collections.Generic;
using System.Globalization;

namespace HaveWeMet;

public class DutyPage : EncounterPageBase
{
    #region Properties

    private LongestPull? Pull { get; set; }
    private List<TreasureSummon> Summons { get; set; } = [];
    private int? ChamberReached { get; set; }
    private bool IsInRunGroup { get; set; }
    private bool IsTreasureDungeon { get; set; }

    public override bool ListsInteractions => true;

    #endregion

    #region Constructors

    public DutyPage(IMainPresenter presenter, EncounterPlayers players) : base(presenter, players) { }

    #endregion

    #region Drawing

    protected override void DrawSummary()
    {
        PanelText.LabelValue(Language.Date, EncounterFormat.LocalTime(this.OpenedEncounter.Created));
        PanelText.LabelValue(Language.TimeAgo, this.OpenedEncounter.Created.ToTimeAgo());
        PanelText.LabelValue(Language.Duration, EncounterFormat.Duration(this.OpenedEncounter.Created, this.OpenedEncounter.Ended));
        if (this.ChamberReached != null)
        {
            PanelText.LabelValue(Language.TreasureChamberReached, this.ChamberReached.Value.ToString(CultureInfo.CurrentCulture));
        }

        this.DrawYourCharacter();
        this.DrawYourTeam();
        DefaultTagLabel.YourJobs(this.OpenedEncounter.YourJobIds, this.OpenedEncounter.YourJobPairs);
        this.DrawYourResults();
        var isCleared = this.OpenedEncounter.Cleared;
        var showsPull = this.Pull != null && !isCleared;
        if (!showsPull && DutySettings.ShowsClears(this.OpenedEncounter.TerritoryTypeId))
        {
            PanelText.LabelValue(Language.Result, isCleared ? Language.Cleared : Language.NotCleared, isCleared ? ClearedMark.Color(this.OpenedEncounter.TerritoryTypeId) : null);
        }

        this.DrawPulls(this.OpenedEncounter.Wipes, isCleared ? 1 : 0);
        if (showsPull)
        {
            PanelText.LabelValue(Language.LongestPull, DescribePull(this.Pull!));
        }
    }

    protected virtual void DrawYourTeam() { }

    protected virtual void DrawYourResults()
    {
        var brawlerScore = BrawlerScores.YourScore(this.OpenedEncounter);
        if (brawlerScore != null)
        {
            PanelText.LabelValue(Language.YourScore, BrawlerScores.Text(brawlerScore));
        }

        this.DrawYourDeaths(this.OpenedEncounter.YourDeaths);
    }

    #endregion

    #region Layout

    protected override RightPiece? PieceBesideSummary()
    {
        return this.ResultPiece() ?? (this.IsInRunGroup || this.IsTreasureDungeon ? null : this.PartyFinderPiece());
    }

    protected virtual RightPiece? ResultPiece() => TreasureTiles.Piece(this.OpenedEncounter.TerritoryTypeId, this.Summons);

    #endregion

    #region Loading

    public override void Load(Encounter opened_encounter)
    {
        base.Load(opened_encounter);
        this.Pull = this.IsHighEnd ? RepositoryContext.EncounterRepository.GetLongestPull(opened_encounter.Id) : null;
        this.Summons = RepositoryContext.TreasureDungeonRepository.GetSummons(opened_encounter.Id);
        this.IsInRunGroup = RunGroups.Find(opened_encounter.Id) != null;
        this.IsTreasureDungeon = DutyCategories.Of(opened_encounter.TerritoryTypeId) == DutyCategory.TreasureDungeon;
        this.ChamberReached = RepositoryContext.TreasureDungeonRepository.GetChamberReached(opened_encounter.Id);
    }

    public override List<TabOption> Tabs()
    {
        return [new TabOption(Language.Encounter, this.DrawMainTab)];
    }

    public override PartyFinderListingView? PartyFinderListingWithoutRoom()
    {
        var needsTab = !this.IsInRunGroup && (this.IsTreasureDungeon || this.ResultPiece() != null);
        return needsTab ? this.PartyFinderListing() : null;
    }

    #endregion
}
