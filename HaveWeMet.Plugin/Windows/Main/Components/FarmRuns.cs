using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using HaveWeMet.Domain;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Helpers;
using static HaveWeMet.Windows.Components.RowTable;

namespace HaveWeMet.Windows.Main.Components;

public sealed class FarmRuns
{
    #region Fields

    private const string PlayersHeading = "Players";
    private const string RunsHeading = "Runs";
    private const string BestScoreHeading = "Best Score";
    private const string YourScoreHeading = "Your Score";
    private readonly List<RunRow> Rows;
    private readonly Dictionary<int, int> RunsByPlayer;

    #endregion

    #region Properties

    public FarmParty Farm { get; }

    public List<Encounter> Encounters { get; }

    public List<Participant> Players { get; }

    public long Duration => Encounters.Sum(run => Math.Max(run.Ended - run.Created, 0));

    public List<uint> YourJobIds => Encounters.SelectMany(run => run.YourJobIds).Distinct().ToList();

    public List<JobPair> YourJobPairs => Encounters.SelectMany(run => run.YourJobPairs).Distinct().ToList();

    public int? YourDeaths => Total(Encounters.Select(run => run.YourDeaths));

    public LongestPull? FurthestPull { get; }

    public int? Wipes => Total(Encounters.Select(run => run.Wipes));

    public int? YourBestScore => Encounters.Max(BrawlerScores.YourScore);

    public IReadOnlyList<StatColumn> PlayerColumns
    {
        get
        {
            var columns = new List<StatColumn>();
            if (RunsByPlayer.Values.Any(count => count < Encounters.Count))
            {
                columns.Add(new StatColumn(RunsHeading, RunsJoined));
            }

            if (Players.Any(player => player.BrawlerScore != null))
            {
                columns.Add(new StatColumn(BestScoreHeading, player => BrawlerScores.Text(player.BrawlerScore)));
            }

            return columns;
        }
    }

    #endregion

    #region Constructors

    public FarmRuns(FarmParty farm)
    {
        Farm = farm;
        Encounters = farm.Runs.Select(run => PlayerEncounterService.GetEncounter(run.EncounterId)).OfType<Encounter>().ToList();
        var players = Encounters.ToDictionary(run => run.Id, run => PlayerEncounterService.GetPlayerEncountersByEncounter(run.Id).ToList());
        Rows = Encounters.Select(run => new RunRow(run, players[run.Id].Count)).Reverse().ToList();
        var byPlayer = Encounters.SelectMany(run => players[run.Id]).GroupBy(playerEncounter => playerEncounter.PlayerId).ToList();
        RunsByPlayer = byPlayer.ToDictionary(group => group.Key, group => group.Select(playerEncounter => playerEncounter.EncounterId).Distinct().Count());
        Players = byPlayer.Select(Combine).ToList();
        FurthestPull = farm.Clears == 0 ? LongestPullIn(Encounters) : null;
    }

    #endregion

    #region Methods

    public void DrawList(Action<int> openRun)
    {
        var layout = LayOut(YourBestScore == null ? Columns() : [.. Columns(), YourScoreColumn()], Rows);
        DrawHeadings(layout);
        ScrollCanvas.RequireLastItem();
        foreach (var row in Rows)
        {
            var left = ImGui.GetCursorPosX();
            if (DefaultTagLabel.Row($"###FarmRun_{row.Run.Id}"))
            {
                openRun(row.Run.Id);
            }

            DrawCells(layout, row, left);
            ScrollCanvas.RequireLastItem();
        }
    }

    private static List<RowColumn<RunRow>> Columns() =>
    [
        TextColumn<RunRow>(PanelLabels.Date, row => EncounterFormat.LocalTime(row.Run.Created)),
        TextColumn<RunRow>(PanelLabels.TimeAgo, row => row.Run.Created.ToTimeSpan()),
        TextColumn<RunRow>(Language.Duration, row => EncounterFormat.Duration(row.Run.Created, row.Run.Ended)),
        TextColumn<RunRow>(PanelLabels.Pulls, row => row.Run.Wipes is { } wipes ? (wipes + (row.Run.Cleared ? 1 : 0)).ToString() : string.Empty),
        TextColumn<RunRow>(PanelLabels.Result, row => row.Run.Cleared ? PanelLabels.Cleared : PanelLabels.NotCleared),
        TextColumn<RunRow>(PlayersHeading, row => row.PlayerCount.ToString()),
    ];

    private static RowColumn<RunRow> YourScoreColumn() =>
        TextColumn<RunRow>(YourScoreHeading, row => BrawlerScores.Text(BrawlerScores.YourScore(row.Run)));

    private string RunsJoined(Participant participant) =>
        $"{RunsByPlayer.GetValueOrDefault(participant.PlayerId)} of {Encounters.Count}";

    private Participant Combine(IGrouping<int, PlayerEncounter> runs) => Participant.Create(
        runs.Key,
        runs.SelectMany(run => run.AllJobIds).Distinct().ToList(),
        runs.SelectMany(run => run.JobPairs).Distinct().ToList(),
        Total(runs.Select(run => run.Deaths)),
        PlayerEncounterService.VisitMarkers(runs.SelectMany(run => run.MarkerIds).Distinct())) with { InParty = runs.Any(run => run.InParty), BrawlerScore = runs.Max(run => BrawlerScores.Score(Farm.TerritoryId, run)) };

    private static LongestPull? LongestPullIn(IEnumerable<Encounter> runs) =>
        runs.Select(run => RepositoryContext.EncounterRepository.GetLongestPull(run.Id)).OfType<LongestPull>().MaxBy(pull => pull.Milliseconds) is { } longest
            ? longest with { Number = null }
            : null;

    private static int? Total(IEnumerable<int?> counts)
    {
        var known = counts.OfType<int>().ToList();
        return known.Count == 0 ? null : known.Sum();
    }

    #endregion

    #region Nested Classes

    private readonly record struct RunRow(Encounter Run, int PlayerCount);

    #endregion
}
