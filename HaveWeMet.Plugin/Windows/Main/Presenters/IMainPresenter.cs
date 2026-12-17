using System.Collections.Generic;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Windows.Config.Components;
using HaveWeMet.Windows.ViewModels;

namespace HaveWeMet.Windows.Main.Presenters;

public interface IMainPresenter
{
    SettingsComponent Settings { get; }

    PlayerView? GetSelectedPlayer();

    void ClosePlayer();

    bool IsPlayerLoading();

    int GetPlayersCount();

    List<Player> GetPlayers(int displayStart, int displayEnd);

    void TogglePanel(PanelType panelType);

    void HidePanel();

    void SelectPlayer(Player player);
    int SelectedEncounterId { get; }

    int SelectedEventId { get; }
    void OpenPlayer(Player player);
    void OpenPlayerInList(Player player, PlayerListFilter listFilter);
    int? ConsumeScrollTargetIndex();
    void ShowListingPlayers();
    void RestoreListFilter();
    void OpenPlayerFromEncounter(Player player);
    void OpenEncounter(int encounterId);
    void OpenFarm(FarmParty farm);
    void OpenFarmFromPlayer(FarmParty farm);
    void ShowFarmInPlace(FarmParty farm);
    void ShowEncounterInPlace(int encounterId);
    bool IsFarmOpen { get; }
    void CloseEncounter();
    void RefreshSelectedPlayer(int playerId);
    void RememberOpenItem();
    void RestoreOpenItem(MainListMode mode);
    void OpenEncounterFromPlayer(int encounterId);
    void OpenEventFromPlayer(EncounterEvent encounterEvent);
    void OpenEvent(EncounterEvent encounterEvent);
    bool CanReturnToPlayer { get; }
    bool CanReturnToEncounter { get; }
    void ReturnToPlayer();
    void ReturnToEncounter();
    long SelectedSessionStarted { get; }
    void OpenSession(long started);
    void CloseSession();
    void OpenEncounterFromSession(int encounterId);
    bool CanReturnToSession { get; }
    void ReturnToSession();

    void ShowPanel(PanelType panelType);

    void ClearCache();

    void OpenConfig(ConfigMenuOption configMenuOption);

    void OpenBatchDelete(DataActionType action);
}
