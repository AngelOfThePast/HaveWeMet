using System.Collections.Generic;

namespace HaveWeMet;

public class DeepDungeonRunPage : EncounterPageBase
{
    #region Properties

    private long RunDuration { get; set; }
    private long LastPlayed { get; set; }

    public override bool ListsInteractions => true;

    #endregion

    #region Constructors

    public DeepDungeonRunPage(IMainPresenter presenter, EncounterPlayers players) : base(presenter, players) { }

    #endregion

    #region Drawing

    protected override void DrawSummary()
    {
        var status = DeepDungeonRun.Status(this.OpenedEncounter);
        PanelText.LabelValue(Language.Started, EncounterFormat.LocalTime(this.OpenedEncounter.Created));
        if (this.LastPlayed > 0)
        {
            PanelText.LabelValue(status == DeepDungeonRunStatus.Cleared ? Language.Completed : Language.LastPlayed, EncounterFormat.LocalTime(this.LastPlayed));
        }

        PanelText.LabelValue(Language.Duration, this.RunDuration.ToDuration());
        var floorReached = DeepDungeonRun.FloorReached(this.OpenedEncounter);
        if (floorReached != null)
        {
            PanelText.LabelValue(Language.FloorReached, floorReached.Value.ToString());
        }

        if (status != null)
        {
            var marker = DeepDungeonRun.StatusMarker(status.Value);
            PanelText.LabelCenteredOn(Language.Status, DefaultTagLabel.RowHeight);
            DefaultTagLabel.Default(TagType.Marker, (uint)marker, marker.ToString());
        }

        this.DrawYourCharacter();
        DefaultTagLabel.YourJobs(this.OpenedEncounter.YourJobIds, this.OpenedEncounter.YourJobPairs);
        this.DrawYourDeaths(this.OpenedEncounter.YourDeaths);
    }

    #endregion

    #region Layout

    protected override RightPiece? PieceBesideSummary() => this.PartyFinderPiece();

    #endregion

    #region Loading

    public override void Load(Encounter opened_encounter)
    {
        base.Load(opened_encounter);
        this.RunDuration = DeepDungeonRun.TotalDuration(opened_encounter.Id);
        this.LastPlayed = DeepDungeonRun.LastPlayed(opened_encounter.Id);
    }

    public override List<PillTab> Tabs()
    {
        return [new PillTab(Language.Run, this.DrawMainTab)];
    }

    #endregion
}
