using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using static HaveWeMet.RowTable;

namespace HaveWeMet;

public sealed class GroupedRunList
{
    #region Properties

    private List<GroupedRunSummary> ListedRuns { get; }
    private Dictionary<int, int> RunsByPlayer { get; }

    public RunGroup GroupedRuns { get; }

    public List<Encounter> Encounters { get; }

    public List<Participant> Players { get; }

    public long Duration => this.Encounters.Sum(r => Math.Max(r.Ended - r.Created, 0));

    public List<uint> YourJobIds => this.Encounters.SelectMany(r => r.YourJobIds)
                                                   .Distinct()
                                                   .ToList();

    public List<JobPair> YourJobPairs => this.Encounters.SelectMany(r => r.YourJobPairs)
                                                        .Distinct()
                                                        .ToList();

    public int? YourDeaths => Total(this.Encounters.Select(r => r.YourDeaths));

    public LongestPull? FurthestPull { get; }

    public int? Wipes => Total(this.Encounters.Select(r => r.Wipes));

    public int? YourBestScore => this.Encounters.Max(BrawlerScores.YourScore);

    public IReadOnlyList<StatColumn> PlayerColumns
    {
        get
        {
            var columns = new List<StatColumn>();
            if (this.RunsByPlayer.Values.Any(c => c < this.Encounters.Count))
            {
                columns.Add(new StatColumn(Language.Runs, this.RunsJoined));
            }

            if (this.Players.Any(p => p.BrawlerScore != null))
            {
                columns.Add(new StatColumn(Language.BestScore, p => BrawlerScores.Text(p.BrawlerScore)));
            }

            return columns;
        }
    }

    #endregion

    #region Constructors

    public GroupedRunList(RunGroup run_group)
    {
        this.GroupedRuns = run_group;
        this.Encounters = run_group.Runs.Select(r => PlayerEncounterService.GetEncounter(r.EncounterId))
                                        .OfType<Encounter>()
                                        .ToList();
        var players = this.Encounters.ToDictionary(r => r.Id, r => PlayerEncounterService.GetPlayerEncountersByEncounter(r.Id).ToList());
        this.ListedRuns = this.Encounters.Select(r => new GroupedRunSummary(r, players[r.Id].Count, RepositoryContext.TreasureDungeonRepository.GetSummons(r.Id), RepositoryContext.TreasureDungeonRepository.GetChamberReached(r.Id)))
                                         .Reverse()
                                         .ToList();
        var playerRuns = this.Encounters.SelectMany(r => players[r.Id])
                                        .GroupBy(p => p.PlayerId)
                                        .ToList();
        this.RunsByPlayer = playerRuns.ToDictionary(g => g.Key, g => g.Select(p => p.EncounterId)
                                                                      .Distinct()
                                                                      .Count());
        this.Players = playerRuns.Select(this.Combine)
                                 .ToList();
        this.FurthestPull = run_group.Clears == 0 ? LongestPullIn(this.Encounters) : null;
    }

    #endregion

    #region Drawing

    public void DrawList(Action<int> open_run)
    {
        var layout = LayOut(this.Columns(), this.ListedRuns);
        DrawHeadings(layout);
        ScrollCanvas.RequireLastItem();
        foreach (var groupedRun in this.ListedRuns)
        {
            var left = ImGui.GetCursorPosX();
            if (DefaultTagLabel.ClickableRow($"###FarmRun_{groupedRun.Run.Id}"))
            {
                open_run(groupedRun.Run.Id);
            }

            DrawCells(layout, groupedRun, left);
            ScrollCanvas.RequireLastItem();
        }
    }

    private List<RowColumn<GroupedRunSummary>> Columns()
    {
        List<RowColumn<GroupedRunSummary>> columns =
        [
            TextColumn<GroupedRunSummary>(Language.Date, r => EncounterFormat.LocalTime(r.Run.Created)),
            TextColumn<GroupedRunSummary>(Language.TimeAgo, r => r.Run.Created.ToTimeAgo()),
            TextColumn<GroupedRunSummary>(Language.Duration, r => EncounterFormat.Duration(r.Run.Created, r.Run.Ended)),
        ];
        if (DutyCategories.Of(this.GroupedRuns.TerritoryId) == DutyCategory.TreasureDungeon)
        {
            if (this.GroupedRuns.SpansDuties)
            {
                columns.Add(new(Language.TreasureDungeon, r => DefaultTagLabel.DutyWidth(r.Run.TerritoryTypeId, PlayerViewMapper.DutyName(r.Run.TerritoryTypeId)), r => DefaultTagLabel.Duty(r.Run.TerritoryTypeId, PlayerViewMapper.DutyName(r.Run.TerritoryTypeId)), HoldsPills: true));
            }

            var roomsHeading = this.ListedRuns.Any(r => r.Rooms.Count > 0) ? Language.TreasureInvocations : Language.TreasureRooms;
            columns.Add(new(roomsHeading, r => TreasureTiles.RoomsWidth(r.Rooms, r.ChamberReached), r => TreasureTiles.DrawRooms(r.Run.TerritoryTypeId, r.Rooms, r.ChamberReached)));
        }
        else
        {
            columns.Add(TextColumn<GroupedRunSummary>(Language.Pulls, r => (r.Run.Wipes + (r.Run.Cleared ? 1 : 0))?.ToString() ?? string.Empty));
            columns.Add(TextColumn<GroupedRunSummary>(Language.Result, r => r.Run.Cleared ? Language.Cleared : Language.NotCleared));
            columns.Add(TextColumn<GroupedRunSummary>(Language.Players, r => r.PlayerCount.ToString()));
        }

        if (this.YourBestScore != null)
        {
            columns.Add(TextColumn<GroupedRunSummary>(Language.YourScore, r => BrawlerScores.Text(BrawlerScores.YourScore(r.Run))));
        }

        return columns;
    }

    #endregion

    #region Loading

    private string RunsJoined(Participant participant)
    {
        return string.Format(Language.CountOfTotal, this.RunsByPlayer.GetValueOrDefault(participant.PlayerId), this.Encounters.Count);
    }

    private Participant Combine(IGrouping<int, PlayerEncounter> player_runs)
    {
        var jobIds = player_runs.SelectMany(r => r.AllJobIds)
                                .Distinct()
                                .ToList();
        var jobPairs = player_runs.SelectMany(r => r.JobPairs)
                                  .Distinct()
                                  .ToList();
        var markerIds = PlayerEncounterService.VisitMarkers(player_runs.SelectMany(r => r.MarkerIds)
                                                                       .Distinct());
        return Participant.Create(player_runs.Key, jobIds, jobPairs, Total(player_runs.Select(r => r.Deaths)), markerIds) with
        {
            InParty = player_runs.Any(r => r.InParty),
            BrawlerScore = player_runs.Max(r => BrawlerScores.Score(this.GroupedRuns.TerritoryId, r)),
        };
    }

    private static LongestPull? LongestPullIn(IEnumerable<Encounter> runs)
    {
        var longestPull = runs.Select(r => RepositoryContext.EncounterRepository.GetLongestPull(r.Id))
                              .OfType<LongestPull>()
                              .MaxBy(p => p.Milliseconds);
        return longestPull == null ? null : longestPull with { Number = null };
    }

    private static int? Total(IEnumerable<int?> counts)
    {
        var known = counts.OfType<int>()
                          .ToList();
        return known.Count == 0 ? null : known.Sum();
    }

    #endregion

    #region Nested Classes

    private readonly record struct GroupedRunSummary(Encounter Run, int PlayerCount, List<TreasureSummon> Rooms, int? ChamberReached);

    #endregion
}
