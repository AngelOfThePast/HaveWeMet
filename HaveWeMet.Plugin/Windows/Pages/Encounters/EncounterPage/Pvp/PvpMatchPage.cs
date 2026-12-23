using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace HaveWeMet;

public class PvpMatchPage : DutyPage
{
    #region Fields

    private const string MissingStat = "-";
    private const int SortPickerWidth = 150;
    private const float SortLabelGap = 10f;
    private const int MissingScoreLast = 1;
    private const string StatNumberFormat = "N0";

    #endregion

    #region Properties

    private static PlayerSort[] SortPriority { get; } = [PlayerSort.Kills, PlayerSort.Deaths, PlayerSort.Assists, PlayerSort.Team, PlayerSort.DamageDealt, PlayerSort.DamageToOther, PlayerSort.HpRestored, PlayerSort.DamageTaken, PlayerSort.Objective];
    private static PlayerSort[] ScoreSorts { get; } = [PlayerSort.Team, PlayerSort.Kills, PlayerSort.Deaths, PlayerSort.Assists];
    private static PlayerSort[] StatisticSorts { get; } = [PlayerSort.DamageDealt, PlayerSort.HpRestored, PlayerSort.DamageTaken];

    private PvpMatchResult Result { get; set; } = null!;
    private PlayerSort SortBy { get; set; }
    private string? ObjectiveName { get; set; }
    private bool SplitsDamage { get; set; }
    private List<PlayerSort> VisibleSorts { get; set; } = [];
    private List<StatColumn> StatColumns { get; set; } = [];

    public bool AreMedalsHidden { get; set; }

    #endregion

    #region Constructors

    public PvpMatchPage(IMainPresenter presenter, EncounterPlayers players) : base(presenter, players) { }

    #endregion

    #region Drawing

    public override void DrawHeading()
    {
        if (this.OpenedEncounter.IsRanked)
        {
            DefaultTagLabel.MapHeading(this.OpenedEncounter.TerritoryTypeId, this.Title, this.OpenedEncounter.IsRanked);
        }
        else
        {
            base.DrawHeading();
        }
    }

    protected override void DrawYourTeam()
    {
        if (this.Result.Mode != null && this.Result.YourTeam != null)
        {
            PanelText.LabelCenteredOn(Language.YourTeam, DefaultTagLabel.RowHeight);
            PvpTeamStyle.CrestAndName(this.Result.Mode.Value, this.Result.YourTeam.Value);
        }
    }

    protected override void DrawYourResults()
    {
        if (this.ShowsDeaths)
        {
            PanelText.LabelValue(Language.YourKda, YourScoreText(this.OpenedEncounter));
        }
        else
        {
            PanelText.LargeRowSpace();
        }
    }

    protected override void DrawPlayers()
    {
        if (this.Result.Mode == null || this.Result.TeamOrder.Count == 0)
        {
            base.DrawPlayers();
        }
        else
        {
            this.DrawTeams(this.Result.Mode.Value);
        }
    }

    private void DrawTeams(PvpMode mode)
    {
        this.DrawSortPicker();
        var keys = SortPriority.Where(s => s != this.SortBy)
                               .Prepend(this.SortBy)
                               .ToList();
        var ordered = this.Players.Participants.OrderBy(p => this.SortKey(keys[0], p));
        foreach (var key in keys.Skip(1))
        {
            ordered = ordered.ThenBy(p => this.SortKey(key, p));
        }

        this.Players.DrawTeams(this.WithVisibleMedals(ordered.ToList()), p => DrawTeamCell(mode, p), this.StatColumns);
    }

    private void DrawSortPicker()
    {
        using var block = ScrollCanvas.BeginBlock();
        var start = ImGui.GetCursorPos();
        var sortIndex = this.VisibleSorts.IndexOf(this.SortBy);
        ImGui.SetCursorPosX(start.X + PanelText.HeadingWidth(Language.SortBy) + (SortLabelGap * ImGuiHelpers.GlobalScale));
        if (Dropdown.Draw(Language.SortBy, ref sortIndex, this.VisibleSorts.Select(this.SortName), SortPickerWidth))
        {
            this.SortBy = this.VisibleSorts[sortIndex];
        }

        var comboHeight = ImGui.GetItemRectSize().Y;
        var below = ImGui.GetCursorPosY();
        ImGui.SetCursorPos(new Vector2(start.X, start.Y + ((comboHeight - PanelText.HeadingHeight()) / 2f)));
        PanelText.Heading(Language.SortBy);
        ImGui.SetCursorPosY(below);
    }

    private static void DrawTeamCell(PvpMode mode, Participant participant)
    {
        if (participant.Team != null)
        {
            PvpTeamStyle.RowCrest(mode, participant.Team.Value);
        }
    }

    #endregion

    #region Layout

    protected override RightPiece? ResultPiece() => this.Result.Piece();

    #endregion

    #region Loading

    public override void Load(Encounter opened_encounter)
    {
        base.Load(opened_encounter);
        this.AreMedalsHidden = false;
    }

    public override List<Participant> LoadPlayers()
    {
        var players = base.LoadPlayers();
        this.Result = new PvpMatchResult(this.OpenedEncounter, players.Select(p => p.Team));
        this.LoadStatistics(players);
        return players;
    }

    protected override bool IsAlly(Participant participant)
    {
        return this.Result.YourTeam == null || participant.Team == this.Result.YourTeam;
    }

    private void LoadStatistics(List<Participant> players)
    {
        this.ObjectiveName = PvpStats.ObjectiveName(this.OpenedEncounter.TerritoryTypeId);
        this.SplitsDamage = players.Any(p => p.Statistics?.DamageToOther != null);
        this.VisibleSorts = [.. ScoreSorts];
        if (PvpSettings.ForTerritory(this.OpenedEncounter.TerritoryTypeId).ShowMatchStatistics && players.Any(p => p.Statistics != null))
        {
            this.VisibleSorts.AddRange(StatisticSorts);
            if (this.SplitsDamage)
            {
                this.VisibleSorts.Insert(this.VisibleSorts.IndexOf(PlayerSort.DamageDealt) + 1, PlayerSort.DamageToOther);
            }

            if (this.ObjectiveName != null && players.Any(p => p.Statistics?.Objective != null))
            {
                this.VisibleSorts.Add(PlayerSort.Objective);
            }
        }

        this.StatColumns = this.VisibleSorts.Where(IsStatisticSort)
                                            .Select(s => new StatColumn(this.SortName(s), p => this.StatText(s, StatValue(s, p))))
                                            .ToList();
        if (players.Any(p => p.Tier != null))
        {
            this.StatColumns.Insert(0, new StatColumn(Language.Tier, p => p.Tier?.ToString() ?? string.Empty));
        }

        if (!this.VisibleSorts.Contains(this.SortBy))
        {
            this.SortBy = PlayerSort.Team;
        }
    }

    private List<Participant> WithVisibleMedals(List<Participant> participants)
    {
        return participants.Select(p => p with { MarkerIds = MedalToggle.Visible(p.MarkerIds, this.OpenedEncounter.TerritoryTypeId, this.AreMedalsHidden) })
                           .ToList();
    }

    private static bool IsStatisticSort(PlayerSort sort)
    {
        return sort == PlayerSort.Objective || sort == PlayerSort.DamageToOther || StatisticSorts.Contains(sort);
    }

    private string SortName(PlayerSort sort)
    {
        return sort switch
        {
            PlayerSort.DamageDealt => this.SplitsDamage ? Language.DamageToPlayers : Language.DamageDealt,
            PlayerSort.DamageToOther => Language.DamageToOther,
            PlayerSort.DamageTaken => Language.DamageTaken,
            PlayerSort.HpRestored => Language.HpRestored,
            PlayerSort.Objective => this.ObjectiveName ?? string.Empty,
            PlayerSort.Kills => Language.Kills,
            PlayerSort.Deaths => Language.Deaths,
            PlayerSort.Assists => Language.Assists,
            _ => Language.Team,
        };
    }

    private static int? StatValue(PlayerSort sort, Participant participant)
    {
        return sort switch
        {
            PlayerSort.DamageDealt => participant.Statistics?.DamageDealt,
            PlayerSort.DamageToOther => participant.Statistics?.DamageToOther,
            PlayerSort.DamageTaken => participant.Statistics?.DamageTaken,
            PlayerSort.HpRestored => participant.Statistics?.HpRestored,
            PlayerSort.Objective => participant.Statistics?.Objective,
            _ => null,
        };
    }

    private string StatText(PlayerSort sort, int? stat_value)
    {
        if (stat_value == null)
        {
            return string.Empty;
        }

        return sort == PlayerSort.Objective
            ? PvpStats.ObjectiveText(this.OpenedEncounter.TerritoryTypeId, stat_value.Value)
            : stat_value.Value.ToString(StatNumberFormat, CultureInfo.CurrentCulture);
    }

    private int SortKey(PlayerSort sort, Participant participant)
    {
        return sort switch
        {
            PlayerSort.Kills => -participant.Score?.Kills ?? MissingScoreLast,
            PlayerSort.Deaths => participant.Score?.Deaths ?? int.MaxValue,
            PlayerSort.Assists => -participant.Score?.Assists ?? MissingScoreLast,
            _ when IsStatisticSort(sort) => -StatValue(sort, participant) ?? MissingScoreLast,
            _ => this.TeamRank(participant),
        };
    }

    private int TeamRank(Participant participant)
    {
        var rank = this.Result.TeamOrder.FindIndex(t => t == participant.Team);
        return rank < 0 ? this.Result.TeamOrder.Count : rank;
    }

    private static string YourScoreText(Encounter match)
    {
        return PvpStats.YourScore(match)?.ToString() ?? $"{MissingStat} / {match.YourDeaths?.ToString() ?? MissingStat} / {MissingStat}";
    }

    #endregion

    #region Nested Classes

    private enum PlayerSort
    {
        Team,
        Kills,
        Deaths,
        Assists,
        DamageDealt,
        DamageToOther,
        DamageTaken,
        HpRestored,
        Objective,
    }

    #endregion
}
