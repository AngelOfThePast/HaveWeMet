using System.Numerics;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Main.Presenters;
using HaveWeMet.Windows.ViewModels;

namespace HaveWeMet.Windows.Main.Components;

public class PlayerComponent
{
    private const float SettingsIndent = 6f;
    private const float SettingsSpacing = 3f;
    private const float ReturnButtonSpacing = 2f;
    private const string RestoreLabel = "Restore Player Defaults";
    private const string RestoreTooltip = "Removes this player's custom settings so they use their group and default settings again.";
    private const int PlayersTabIndex = 0;

    private readonly IMainPresenter Presenter;

    private readonly PlayerSummaryComponent PlayerSummaryComponent;
    private readonly PlayerNotesComponent PlayerNotesComponent;
    private readonly PlayerDutyComponent HighEndDutyComponent;
    private readonly PlayerDutyComponent RegularDutyComponent;
    private readonly PlayerActionComponent PlayerActionComponent;
    public EncounterPageComponent EncounterPage { get; }
    private readonly PillTabs PlayerTabs = new("PlayerPanelTabs");
    private readonly PillTabs SettingsTabs = new("PlayerSettingsTabs");

    public PlayerComponent(IMainPresenter presenter)
    {
        Presenter = presenter;

        PlayerSummaryComponent = new PlayerSummaryComponent(presenter);
        PlayerNotesComponent = new PlayerNotesComponent(presenter);
        EncounterPage = new EncounterPageComponent(presenter);
        HighEndDutyComponent = new PlayerDutyComponent(presenter, true);
        RegularDutyComponent = new PlayerDutyComponent(presenter, false);
        PlayerActionComponent = new PlayerActionComponent(presenter);
    }

    public void RequestPlayersTab() => PlayerTabs.Select(PlayersTabIndex);

    public void Draw()
    {
        var player = Presenter.GetSelectedPlayer();
        var isLoadingPlayer = Presenter.IsPlayerLoading();
        if (player == null)
            return;

        using var child = ImRaii.Child("###ConfigMenuOption_Player", new Vector2(-1, 0), false);
        if (!child.Success)
            return;

        using var disabled = ImRaii.Disabled(isLoadingPlayer);

        DrawReturnToEncounter();
        PlayerTabs.Draw(
        [
            new PillTab(Language.Players, PlayerSummaryComponent.Draw),
            new PillTab("High End Duties", HighEndDutyComponent.Draw),
            new PillTab("Regular Duties", RegularDutyComponent.Draw),
            new PillTab(Language.Notes, PlayerNotesComponent.Draw),
            new PillTab(Language.Settings, () => DrawSettings(player)),
        ]);
    }

    private void DrawReturnToEncounter()
    {
        if (!Presenter.CanReturnToEncounter)
            return;

        if (Helper.GlassButton(PanelLabels.ReturnToEncounter))
            Presenter.ReturnToEncounter();

        ImGuiHelpers.ScaledDummy(ReturnButtonSpacing);
    }

    private void DrawSettings(PlayerView player)
    {
        using var indent = ImRaii.PushIndent(SettingsIndent);
        ImGuiHelpers.ScaledDummy(SettingsSpacing);

        player.PlayerConfig.PlayerConfigType = PlayerConfigType.Player;
        var restoreRequested = false;
        var drawnConfig = PlayerConfigComponent.DrawPlayerConfigTabs(
            player,
            SettingsTabs,
            new PillTab(Language.Actions, PlayerActionComponent.Draw),
            () => restoreRequested = Helper.FooterButton(RestoreLabel, RestoreTooltip));

        if (restoreRequested)
        {
            PlayerConfigService.RestorePlayerDefaults(player.Id);
            player.PlayerConfig = new PlayerConfig(PlayerConfigType.Player) { PlayerId = player.Id };
            return;
        }

        player.PlayerConfig = drawnConfig;
        if (!player.PlayerConfig.IsChanged)
            return;

        player.PlayerConfig.IsChanged = false;
        PlayerConfigService.UpdateConfig(player.Id, player.PlayerConfig);
    }
}
