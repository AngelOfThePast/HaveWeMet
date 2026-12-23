using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public class EncounterEventPage : EncounterPageBase
{
    #region Properties

    private static EncounterMarker[] BaldesionArsenalMarkers { get; } = [EncounterMarker.Soup];

    private EncounterEvent OpenedEvent { get; set; } = null!;
    private string EventName { get; set; } = string.Empty;
    private IReadOnlyList<uint> YourMarkers { get; set; } = [];

    private bool IsRaid => this.OpenedEvent.Type == EncounterEventType.FieldOpRaid;
    public override bool ShowsDeaths => this.IsRaid ? DutySettings.ForRaid(this.OpenedEvent.GameId).ShowDeaths : base.ShowsDeaths;
    public override bool CanPin => false;

    #endregion

    #region Constructors

    public EncounterEventPage(IMainPresenter presenter, EncounterPlayers players) : base(presenter, players) { }

    #endregion

    #region Drawing

    public override void DrawHeading() => DefaultTagLabel.EventHeading(this.OpenedEvent, this.EventName);

    protected override void DrawSummary()
    {
        PanelText.LabelValue(Language.Date, EncounterFormat.LocalTime(this.OpenedEvent.Started));
        PanelText.LabelValue(Language.TimeAgo, this.OpenedEvent.Started.ToTimeAgo());
        if (this.OpenedEvent.Ended > 0)
        {
            PanelText.LabelValue(Language.Duration, EncounterFormat.Duration(this.OpenedEvent.Started, this.OpenedEvent.Ended));
        }

        this.DrawYourCharacter();
        DefaultTagLabel.YourJobs(this.OpenedEvent.YourJobIds, this.OpenedEvent.YourJobPairs);
        this.DrawYourDeaths(this.OpenedEvent.YourDeaths);
        DefaultTagLabel.YourMarkers(this.YourMarkers);
    }

    #endregion

    #region Loading

    public void Load(Encounter visit, EncounterEvent opened_event)
    {
        this.Load(visit);
        this.OpenedEvent = opened_event;
        this.EventName = FieldOpEvents.Name(opened_event);
        var yourPlayer = visit.YourContentId == null ? null : ServiceContext.PlayerCacheService.GetPlayer(visit.YourContentId.Value);
        this.YourMarkers = yourPlayer == null ? [] : PlayerEncounterService.RaidMarkers(opened_event, yourPlayer.Id);
    }

    public override List<TabOption> Tabs()
    {
        var isFloorSet = DeepDungeonSets.IsSet(this.OpenedEncounter.TerritoryTypeId);
        return [new TabOption(isFloorSet ? Language.FloorSet : Language.Encounter, this.DrawMainTab)];
    }

    public override List<Participant> LoadPlayers()
    {
        var participants = FieldOpEvents.Players(this.OpenedEvent.Id)
                                        .Select(p => Participant.Create(p.PlayerId, p.AllJobIds, p.JobPairs, p.Deaths, PlayerEncounterService.RaidMarkers(this.OpenedEvent, p.PlayerId)) with { InParty = p.InParty });
        return this.WithPreviousMarkers(this.WithYouInParty(participants), this.IsRaid ? LeadMarkers.RaidMarkers : []);
    }

    public override EncounterMarker[] AssignableMarkers(Participant participant)
    {
        if (FieldOpRaids.IsBaldesionArsenal(this.OpenedEvent))
        {
            return [.. BaldesionArsenalMarkers, .. LeadMarkers.RaidMarkers];
        }

        return this.IsRaid ? LeadMarkers.RaidMarkers : [];
    }

    #endregion
}
