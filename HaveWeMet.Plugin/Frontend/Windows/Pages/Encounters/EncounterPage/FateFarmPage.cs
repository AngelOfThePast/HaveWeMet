using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HaveWeMet;

public class FateFarmPage : ZoneMapPageBase
{
    #region Properties

    private List<FateTally> FateTallies { get; set; } = [];
    private int LoadedVersion { get; set; }

    protected override string PreviousLabel => Language.PreviousMap;
    protected override string NextLabel => Language.NextMap;

    #endregion

    #region Constructors

    public FateFarmPage(IMainPresenter presenter, EncounterPlayers players) : base(presenter, players) { }

    #endregion

    #region Drawing

    public override void DrawHeading() => FateLabel.AllHeading();

    protected override void DrawZone(uint territory_id)
    {
        var fatePins = this.FateTallies.Where(t => t.TerritoryId == territory_id)
                                       .Select(FatePin)
                                       .ToList();
        this.Map.Draw(MapId, territory_id, [], fatePins);
    }

    private void DrawFatesTab()
    {
        using var block = ScrollCanvas.BeginBlock();
        DrawCenteredTable(this.FateColumns(), this.FateTallies);
    }

    protected override void DrawCounts()
    {
        DrawCountIfAny(Language.FatesBeaten, this.FateTallies.Sum(t => t.Beaten));
        DrawCountIfAny(Language.FatesFailed, this.FateTallies.Sum(t => t.Failed));
    }

    #endregion

    #region Loading

    public override void Load(Encounter opened_encounter)
    {
        base.Load(opened_encounter);
        this.Title = FateLabel.AllName;
        this.LoadFates();
        this.ShowFirstZone();
    }

    private void LoadFates()
    {
        this.LoadedVersion = FateFarms.Version;
        var tallies = FateFarms.Tallies(this.OpenedEncounter.Id);
        this.Zones = tallies.Select(t => t.TerritoryId)
                            .Distinct()
                            .Where(ZoneVisitMap.CanDraw)
                            .ToList();
        this.FateTallies = tallies.OrderBy(t => this.Zones.IndexOf(t.TerritoryId))
                                  .ThenByDescending(t => t.Attempts)
                                  .ToList();
    }

    public override List<TabOption> Tabs()
    {
        if (this.LoadedVersion != FateFarms.Version)
        {
            this.LoadFates();
            this.Players.Reload();
        }

        var tabs = base.Tabs();
        if (this.FateTallies.Count > 0)
        {
            tabs.Add(new TabOption(FateLabel.AllName, this.DrawFatesTab));
        }

        tabs.Add(new TabOption(Language.Players, this.DrawMainTab));
        return tabs;
    }

    private List<RowTable.RowColumn<FateTally>> FateColumns()
    {
        List<RowTable.RowColumn<FateTally>> columns =
        [
            new(Language.Fate, t => FateLabel.Width(t.FateId), t => FateLabel.Pill(t.FateId)),
            RowTable.TextColumn<FateTally>(Language.Location, t => ZoneName(t.TerritoryId)),
        ];
        if (this.FateTallies.Any(t => t.Beaten > 0))
        {
            columns.Add(RowTable.TextColumn<FateTally>(Language.Beaten, t => CountText(t.Beaten)));
        }

        if (this.FateTallies.Any(t => t.Failed > 0))
        {
            columns.Add(RowTable.TextColumn<FateTally>(Language.Failed, t => CountText(t.Failed)));
        }

        return columns;
    }

    private static string CountText(int count)
    {
        return count == 0 ? string.Empty : count.ToString(CultureInfo.CurrentCulture);
    }

    private static MapPin FatePin(FateTally tally)
    {
        var lines = new List<string> { FateLabel.Name(tally.FateId) };
        if (tally.Beaten > 0)
        {
            lines.Add(string.Format(Language.BeatenCount, tally.Beaten));
        }

        if (tally.Failed > 0)
        {
            lines.Add(string.Format(Language.FailedCount, tally.Failed));
        }

        return new(tally.X, tally.Z, string.Join('\n', lines), DutyCategories.FateIconId, tally.Attempts.ToString(CultureInfo.CurrentCulture));
    }

    #endregion
}
