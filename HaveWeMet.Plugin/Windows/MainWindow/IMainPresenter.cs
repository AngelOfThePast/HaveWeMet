using System.Collections.Generic;

namespace HaveWeMet;

public interface IMainPresenter
{
    SettingsComponent Settings { get; }

    PlayerView? SelectedPlayer { get; }

    bool IsPlayerLoading { get; }

    int SelectedEncounterId { get; }

    int SelectedEventId { get; }

    long SelectedSessionStarted { get; }

    bool IsRunGroupOpen { get; }

    bool CanReturnToPlayer { get; }

    bool CanReturnToEncounter { get; }

    bool CanReturnToSession { get; }

    void SelectPlayer(Player selected_player);

    void OpenPlayer(Player player_to_open);

    void OpenPlayerInList(Player player_to_open, PlayerListFilter list_filter);

    void OpenPlayerFromEncounter(Player player_to_open);

    void ClosePlayer();

    void OpenEncounter(int encounter_id);

    void OpenEncounterFromPlayer(int encounter_id);

    void OpenEncounterFromSession(int encounter_id);

    void ShowEncounterInPlace(int encounter_id);

    void CloseEncounter();

    void OpenRunGroup(RunGroup run_group);

    void OpenRunGroupFromPlayer(RunGroup run_group);

    void ShowRunGroupInPlace(RunGroup run_group);

    void OpenEvent(EncounterEvent encounter_event);

    void OpenEventFromPlayer(EncounterEvent encounter_event);

    void OpenSession(long started);

    void CloseSession();

    void ReturnToPlayer();

    void ReturnToEncounter();

    void ReturnToSession();

    void RememberOpenItem();

    void RestoreOpenItem(MainListMode mode);

    void ShowPanel(PanelType panel_type);

    void HidePanel();

    void TogglePanel(PanelType panel_type);

    void OpenConfig(ConfigMenuOption config_menu_option);

    void OpenBatchDelete(DeletionType wanted_deletion);

    void ShowListingPlayers();

    void RestoreListFilter();

    int GetPlayersCount();

    List<Player> GetPlayers(int display_start, int display_end);

    int? ConsumeScrollTargetIndex();

    void RefreshSelectedPlayer(int player_id);

    void ClearCache();
}
