using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public abstract class EncounterPageBase
{
    #region Fields

    private const string PercentFormat = "0.#";

    #endregion

    #region Properties

    private static EncounterMarker[] PlayerMarkers { get; } = [EncounterMarker.FirstTimeClear, EncounterMarker.LeftEarly, EncounterMarker.FirstToLeave];
    private static EncounterMarker[] MemoryMarkers { get; } = [EncounterMarker.Goat, EncounterMarker.StarPlayer, EncounterMarker.Toxic];

    private string YourCharacterName { get; set; } = string.Empty;
    protected IMainPresenter Presenter { get; }
    protected EncounterPlayers Players { get; }
    protected bool IsHighEnd { get; private set; }

    public Encounter OpenedEncounter { get; private set; } = null!;
    public string Title { get; protected set; } = string.Empty;

    public virtual bool ShowsDeaths => DutySettings.ShowsDeaths(this.OpenedEncounter.TerritoryTypeId);
    public virtual bool CanPin => true;
    public virtual bool ListsInteractions => false;
    public virtual IReadOnlyList<StatColumn>? PlayerColumns => null;

    #endregion

    #region Constructors

    protected EncounterPageBase(IMainPresenter presenter, EncounterPlayers players)
    {
        this.Presenter = presenter;
        this.Players = players;
    }

    #endregion

    #region Drawing

    public virtual void DrawHeading() => DefaultTagLabel.DutyHeading(this.OpenedEncounter.TerritoryTypeId, this.Title);

    protected void DrawMainTab()
    {
        this.DrawTopOfPage();
        this.DrawPlayersBelow();
    }

    private void DrawTopOfPage()
    {
        using var block = ScrollCanvas.BeginBlock();
        var rightPiece = this.PieceBesideSummary();
        if (rightPiece == null)
        {
            this.DrawSummary();
        }
        else
        {
            CollisionRow.Draw(this.DrawSummary, rightPiece.Value);
        }
    }

    protected virtual void DrawSummary() { }

    protected void DrawYourCharacter()
    {
        if (ServiceContext.ConfigService.GetConfig().ShowYourCharacterOnEncounters && this.YourCharacterName.Length > 0)
        {
            PanelText.LabelValue(Language.Character, this.YourCharacterName);
        }
    }

    protected void DrawYourDeaths(int? your_deaths)
    {
        if (this.ShowsDeaths && your_deaths != null)
        {
            PanelText.LabelValue(Language.YourDeaths, your_deaths.Value.ToString());
        }
    }

    protected void DrawPulls(int? wipes, int clears)
    {
        var showsPulls = this.IsHighEnd || wipes > 0;
        if (wipes != null && showsPulls)
        {
            PanelText.LabelValue(Language.Pulls, (wipes.Value + clears).ToString(CultureInfo.CurrentCulture));
        }
    }

    private void DrawPlayersBelow()
    {
        if (this.Players.Participants.Count > 0)
        {
            PanelText.SectionBreak();
            this.DrawPlayers();
        }
    }

    protected virtual void DrawPlayers() => this.Players.Draw();

    #endregion

    #region Layout

    protected virtual RightPiece? PieceBesideSummary() => null;

    protected RightPiece? PartyFinderPiece() => this.PartyFinderListing()?.Piece();

    #endregion

    #region Loading

    public virtual void Load(Encounter opened_encounter)
    {
        this.OpenedEncounter = opened_encounter;
        this.YourCharacterName = opened_encounter.YourContentId == null ? string.Empty : LocalPlayerService.CharacterDisplayName(opened_encounter.YourContentId.Value);
        this.Title = Language.Unknown;
        this.IsHighEnd = false;
        if (Sheets.TerritoryLookup.TryGetValue(opened_encounter.TerritoryTypeId, out var encounterTerritory))
        {
            this.Title = DeepDungeonSets.RunName(opened_encounter.TerritoryTypeId) ?? encounterTerritory.GetName();
            this.IsHighEnd = encounterTerritory.LocationType == LocationType.HighEndContent;
        }
    }

    public abstract List<TabOption> Tabs();

    public virtual string PlayersHeading(int player_count) => PanelLabels.Players(player_count);

    public virtual PartyFinderListingView? PartyFinderListingWithoutRoom() => null;

    protected PartyFinderListingView? PartyFinderListing()
    {
        var leader = this.Players.Participants.FirstOrDefault(p => p.MarkerIds.Contains((uint)EncounterMarker.PartyFinderLeader)).Player;
        return PartyFinderListingView.For(this.OpenedEncounter, leader, this.Title, this.IsHighEnd);
    }

    public virtual List<Participant> LoadPlayers()
    {
        var territoryId = this.OpenedEncounter.TerritoryTypeId;
        var participants = PlayerEncounterService.GetPlayerEncountersByEncounter(this.OpenedEncounter.Id)
                                                 .Select(p => ToParticipant(p, territoryId));
        return this.WithGoats(this.WithPreviousMarkers(this.WithYouInParty(participants), LeadMarkers.For(territoryId)));
    }

    private static Participant ToParticipant(PlayerEncounter player_encounter, uint territory_id)
    {
        var markerIds = PlayerEncounterService.VisitMarkers(player_encounter.MarkerIds, territory_id);
        return Participant.Create(player_encounter.PlayerId, player_encounter.AllJobIds, player_encounter.JobPairs, player_encounter.Deaths, markerIds) with
        {
            Team = PvpStats.Team(player_encounter),
            Score = PvpStats.Score(player_encounter),
            Statistics = PvpStats.Statistics(player_encounter),
            Tier = PvpStats.Tier(player_encounter),
            InParty = player_encounter.InParty,
            BrawlerScore = BrawlerScores.Score(territory_id, player_encounter),
        };
    }

    protected List<Participant> WithYouInParty(IEnumerable<Participant> participants)
    {
        return ParticipantList.Sort(participants.Select(p => this.IsYou(p) ? p with { InParty = true } : p));
    }

    protected List<Participant> WithPreviousMarkers(List<Participant> participants, EncounterMarker[] shown)
    {
        var previousMarkers = LeadMarkers.PreviousMarkers(shown, this.OpenedEncounter.TerritoryTypeId, this.OpenedEncounter.Created, participants.Select(p => p.PlayerId));
        return participants.Select(p => p with { MarkerIds = [.. p.MarkerIds, .. previousMarkers.GetValueOrDefault(p.PlayerId) ?? []] })
                           .ToList();
    }

    protected List<Participant> WithGoats(List<Participant> participants)
    {
        var goatIds = GoatMarks.PlayerIdsIn(this.OpenedEncounter, participants.Select(p => p.PlayerId));
        return participants.Select(p => goatIds.Contains(p.PlayerId) ? p with { MarkerIds = GoatMarks.With(p.MarkerIds) } : p)
                           .ToList();
    }

    public bool MarksParty()
    {
        return this.Players.Participants.Any(p => p.InParty && !this.IsYou(p)) &&
               this.Players.Participants.Any(p => !p.InParty && this.IsAlly(p));
    }

    protected virtual bool IsAlly(Participant participant) => true;

    private bool IsYou(Participant participant)
    {
        return participant.Player != null && participant.Player.ContentId == this.OpenedEncounter.YourContentId;
    }

    public virtual EncounterMarker[] AssignableMarkers(Participant participant)
    {
        var territoryId = this.OpenedEncounter.TerritoryTypeId;
        var playerMarkers = PlayerMarkers.Where(m => DutyCategories.AllowsMarkers(territoryId))
                                         .Where(m => m != EncounterMarker.FirstToLeave || DutyCategories.AllowsFirstToLeave(territoryId));
        return [.. playerMarkers, .. LeadMarkers.For(territoryId), CalloutMarker(participant), .. MemoryMarkers];
    }

    private static EncounterMarker CalloutMarker(Participant participant)
    {
        var markerIds = participant.MarkerIds ?? [];
        var isQueen = markerIds.Contains((uint)EncounterMarker.CalloutQueen) || participant.Player?.IsFemale == true;
        return isQueen && !markerIds.Contains((uint)EncounterMarker.CalloutKing) ? EncounterMarker.CalloutQueen : EncounterMarker.CalloutKing;
    }

    protected static string DescribePull(LongestPull pull)
    {
        var pullDetails = PullDetails(pull);
        return pull.Number == null ? pullDetails : string.Format(Language.PullNumber, pull.Number, pullDetails);
    }

    private static string PullDetails(LongestPull pull)
    {
        var length = TimeSpan.FromMilliseconds(pull.Milliseconds).ToString(@"m\:ss", CultureInfo.CurrentCulture);
        if (pull.BossNameId == 0)
        {
            return length;
        }

        var bossName = Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.BNpcName>().GetRowOrDefault(pull.BossNameId)?.Singular.ExtractText();
        var boss = string.IsNullOrEmpty(bossName) ? string.Empty : DefaultTagCatalog.CapitalizeFirst(bossName);
        var hp = (pull.HpTenths / 10f).ToString(PercentFormat, CultureInfo.CurrentCulture);
        return boss.Length == 0 ? $"{length} - {hp}%" : $"{length} - {boss} {hp}%";
    }

    #endregion
}
