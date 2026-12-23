using System.Collections.Generic;
using System.Globalization;

namespace HaveWeMet;

public class RunGroupPage : EncounterPageBase
{
    #region Properties

    private RunGroup GroupedRuns { get; set; } = null!;
    private GroupedRunList RunList { get; set; } = null!;

    public override bool CanPin => false;
    public override IReadOnlyList<StatColumn> PlayerColumns => this.RunList.PlayerColumns;

    #endregion

    #region Constructors

    public RunGroupPage(IMainPresenter presenter, EncounterPlayers players) : base(presenter, players) { }

    #endregion

    #region Drawing

    public override void DrawHeading() => RunGroupLabel.Heading(this.GroupedRuns, this.Title);

    protected override void DrawSummary()
    {
        PanelText.LabelValue(Language.Started, EncounterFormat.LocalTime(this.GroupedRuns.First.Created));
        PanelText.LabelValue(Language.LastPlayed, EncounterFormat.LocalTime(this.GroupedRuns.Latest.Created));
        PanelText.LabelValue(Language.Duration, this.RunList.Duration.ToDuration());
        this.DrawYourCharacter();
        DefaultTagLabel.YourJobs(this.RunList.YourJobIds, this.RunList.YourJobPairs);
        if (this.RunList.YourBestScore != null)
        {
            PanelText.LabelValue(Language.YourBestScore, BrawlerScores.Text(this.RunList.YourBestScore));
        }

        this.DrawYourDeaths(this.RunList.YourDeaths);
        var clears = this.GroupedRuns.Clears;
        this.DrawPulls(this.RunList.Wipes, clears);
        if (DutySettings.ShowsClears(this.GroupedRuns.TerritoryId))
        {
            PanelText.LabelValue(Language.TimesCleared, clears.ToString(CultureInfo.CurrentCulture), clears > 0 ? ClearedMark.Color(this.GroupedRuns.TerritoryId) : null);
        }

        if (this.IsHighEnd && this.RunList.FurthestPull != null)
        {
            PanelText.LabelValue(Language.LongestPull, DescribePull(this.RunList.FurthestPull));
        }
    }

    private void DrawEncountersTab() => this.RunList.DrawList(this.Presenter.ShowEncounterInPlace);

    #endregion

    #region Layout

    protected override RightPiece? PieceBesideSummary() => this.PartyFinderPiece();

    #endregion

    #region Loading

    public void Load(Encounter latest_run, RunGroup run_group)
    {
        this.Load(latest_run);
        this.GroupedRuns = run_group;
    }

    public override List<TabOption> Tabs()
    {
        return
        [
            new TabOption(this.GroupedRuns.IsFocused ? this.GroupedRuns.Name : Language.Farm, this.DrawMainTab),
            new TabOption(Language.Encounters, this.DrawEncountersTab),
        ];
    }

    public override List<Participant> LoadPlayers()
    {
        this.RunList = new GroupedRunList(this.GroupedRuns);
        return this.WithGoats(this.WithYouInParty(this.RunList.Players));
    }

    public override EncounterMarker[] AssignableMarkers(Participant participant)
    {
        return [];
    }

    #endregion
}
