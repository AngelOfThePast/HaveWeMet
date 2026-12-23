using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace HaveWeMet;

public class EncounterPlayers
{
    #region Fields

    private const string ParticipantListId = "EncounterPagePlayer";
    private const string ParticipantMenuPopupId = "###EncounterPagePlayerMenu";
    private const string MarkerMenuPopupId = "###AssignMarkerMenu";

    #endregion

    #region Properties

    private IMainPresenter Presenter { get; }
    private EncounterPageBase? ShownPage { get; set; }
    private int MenuPlayerId { get; set; }

    public List<Participant> Participants { get; private set; } = [];
    public IEnumerable<int> PlayerIds => this.Participants.Select(p => p.PlayerId);

    #endregion

    #region Constructors

    public EncounterPlayers(IMainPresenter presenter)
    {
        this.Presenter = presenter;
    }

    #endregion

    #region Drawing

    public void Draw()
    {
        var marksParty = this.ShownPage!.MarksParty();
        var players = this.Participants;
        var statColumns = this.ShownPage.PlayerColumns;
        if (this.Participants.Any(p => p.BrawlerScore != null))
        {
            players = this.Participants.OrderByDescending(p => p.BrawlerScore ?? 0)
                                       .ToList();
            statColumns ??= [new StatColumn(Language.Score, p => BrawlerScores.Text(p.BrawlerScore))];
        }
        else if (marksParty)
        {
            players = this.Participants.OrderByDescending(p => p.InParty)
                                       .ToList();
        }

        ParticipantList.Draw(ParticipantListId, players, this.ShownPage.ShowsDeaths, this.OpenPlayer, this.OpenMenu, stat_columns: statColumns, marks_party: marksParty, heading: this.ShownPage.PlayersHeading(players.Count));
        this.DrawMenu();
    }

    public void DrawTeams(List<Participant> ordered_players, Action<Participant> draw_team, List<StatColumn> stat_columns)
    {
        ParticipantList.Draw(ParticipantListId, ordered_players, this.ShownPage!.ShowsDeaths, this.OpenPlayer, this.OpenMenu, draw_team, stat_columns, this.ShownPage.MarksParty());
        this.DrawMenu();
    }

    private void DrawMenu()
    {
        using var popup = GlassMenu.Begin(ParticipantMenuPopupId);
        if (!popup.Success)
        {
            return;
        }

        var clickedPlayer = ServiceContext.PlayerCacheService.GetPlayer(this.MenuPlayerId);
        if (clickedPlayer == null)
        {
            ImGui.CloseCurrentPopup();
            return;
        }

        if (GlassMenu.Item(Language.OpenPlayer, FontAwesomeIcon.User))
        {
            this.Presenter.OpenPlayerFromEncounter(clickedPlayer);
        }

        PlayerAssignMenus.Draw(clickedPlayer);
        var encounterId = this.ShownPage!.OpenedEncounter.Id;
        if (this.ShownPage.CanPin && GlassMenu.CheckItem(Language.PinRun, PinnedRuns.IsPinned(clickedPlayer.Id, encounterId)))
        {
            PinnedRuns.Toggle(clickedPlayer.Id, encounterId);
        }

        this.DrawMarkerMenu(encounterId);
    }

    private void DrawMarkerMenu(int encounter_id)
    {
        var participant = this.Participants.FirstOrDefault(p => p.PlayerId == this.MenuPlayerId);
        var markers = this.ShownPage!.AssignableMarkers(participant);
        if (markers.Length == 0)
        {
            return;
        }

        GlassMenu.Submenu(Language.AssignMarker, FontAwesomeIcon.Flag, MarkerMenuPopupId);
        using var menu = GlassMenu.Begin(MarkerMenuPopupId);
        if (!menu.Success)
        {
            return;
        }

        var markerIds = participant.MarkerIds ?? [];
        foreach (var marker in markers)
        {
            var markerTag = ServiceContext.TagService.GetDefaultTag(TagType.Marker, (uint)marker);
            var isClicked = GlassMenu.CheckItem(markerTag?.Name ?? marker.ToString(), markerIds.Contains((uint)marker));
            if (ImGui.IsItemHovered() && !string.IsNullOrEmpty(markerTag?.Description))
            {
                ImGui.SetTooltip(markerTag.Description);
            }

            if (isClicked)
            {
                PlayerEncounterService.ToggleMarker(encounter_id, this.MenuPlayerId, marker);
                this.Reload();
                this.Presenter.RefreshSelectedPlayer(this.MenuPlayerId);
            }
        }
    }

    #endregion

    #region Actions

    public void OpenPlayer(int player_id)
    {
        var clickedPlayer = ServiceContext.PlayerCacheService.GetPlayer(player_id);
        if (clickedPlayer != null)
        {
            this.Presenter.OpenPlayerFromEncounter(clickedPlayer);
        }
    }

    private void OpenMenu(int player_id)
    {
        this.MenuPlayerId = player_id;
        ImGui.OpenPopup(ParticipantMenuPopupId);
    }

    #endregion

    #region Loading

    public void Load(EncounterPageBase shown_page)
    {
        this.ShownPage = shown_page;
        this.Reload();
    }

    public void Reload() => this.Participants = this.ShownPage!.LoadPlayers();

    public void Clear()
    {
        this.Participants = [];
    }

    #endregion
}
