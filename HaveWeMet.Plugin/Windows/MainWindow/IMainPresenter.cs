using System.Collections.Generic;

namespace HaveWeMet;

public interface IMainPresenter
{
    SettingsComponent Settings { get; }

    PlayerView? GetSelectedPlayer();

    void ClosePlayer();

    bool IsPlayerLoading();

    int GetPlayersCount();

    List<Player> GetPlayers(int display_start, int display_end);

    void TogglePanel(PanelType panel_type);

    void HidePanel();

    void SelectPlayer(Player selected_player);
    int SelectedEncounterId { get; }

    int SelectedEventId { get; }
    void OpenPlayer(Player player_to_open);
    void OpenPlayerInList(Player player_to_open, PlayerListFilter list_filter);
    int? ConsumeScrollTargetIndex();
    void ShowListingPlayers();
    void RestoreListFilter();
    void OpenPlayerFromEncounter(Player player_to_open);
    void OpenEncounter(int encounter_id);
    void OpenRunGroup(RunGroup run_group);
    void OpenRunGroupFromPlayer(RunGroup run_group);
    void ShowRunGroupInPlace(RunGroup run_group);
    void ShowEncounterInPlace(int encounter_id);
    bool IsRunGroupOpen { get; }
    void CloseEncounter();
    void RefreshSelectedPlayer(int player_id);
    void RememberOpenItem();
    void RestoreOpenItem(MainListMode mode);
    void OpenEncounterFromPlayer(int encounter_id);
    void OpenEventFromPlayer(EncounterEvent encounter_event);
    void OpenEvent(EncounterEvent encounter_event);
    bool CanReturnToPlayer { get; }
    bool CanReturnToEncounter { get; }
    void ReturnToPlayer();
    void ReturnToEncounter();
    long SelectedSessionStarted { get; }
    void OpenSession(long started);
    void CloseSession();
    void OpenEncounterFromSession(int encounter_id);
    bool CanReturnToSession { get; }
    void ReturnToSession();

    void ShowPanel(PanelType panel_type);

    void ClearCache();

    void OpenConfig(ConfigMenuOption config_menu_option);

    void OpenBatchDelete(DeletionType wanted_deletion);
}
