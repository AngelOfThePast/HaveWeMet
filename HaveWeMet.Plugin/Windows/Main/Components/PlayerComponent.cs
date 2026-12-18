using System.Collections.Generic;
using System.Numerics;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Data;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Main.Presenters;
using HaveWeMet.Windows.ViewModels;

namespace HaveWeMet.Windows.Main.Components;

public class PlayerComponent
{
    #region Fields

    private const float SettingsIndent = 6f;
    private const float SettingsSpacing = 3f;
    private const string RestoreLabel = "Restore Player Defaults";
    private const string RestoreTooltip = "Removes this player's custom settings so they use their group and default settings again.";
    private const int FirstTabIndex = 0;
    private const int HighEndTabIndex = 1;
    private const int RegularTabIndex = 2;
    private const int OverworldTabIndex = 3;
    private const string CharacterTabLabel = "Character";
    private readonly IMainPresenter Presenter;
    private readonly PlayerSummaryComponent PlayerSummaryComponent;
    private readonly PlayerNotesComponent PlayerNotesComponent;
    private readonly PlayerDutyComponent HighEndDutyComponent;
    private readonly PlayerDutyComponent RegularDutyComponent;
    private readonly PlayerDutyComponent OverworldComponent;
    private readonly PlayerActionComponent PlayerActionComponent;
    private readonly PillTabs SettingsTabs = new("PlayerSettingsTabs");

    #endregion

    #region Properties

    public EncounterPageComponent EncounterPage { get; }

    public SessionPageComponent SessionPage { get; }

    public PillTabs PlayerTabs { get; } = new("PlayerPanelTabs");

    #endregion

    #region Constructors

    public PlayerComponent(IMainPresenter presenter)
    {
        Presenter = presenter;

        PlayerSummaryComponent = new PlayerSummaryComponent(presenter);
        PlayerNotesComponent = new PlayerNotesComponent(presenter);
        EncounterPage = new EncounterPageComponent(presenter);
        SessionPage = new SessionPageComponent(presenter);
        HighEndDutyComponent = new PlayerDutyComponent(presenter, LocationType.HighEndContent);
        RegularDutyComponent = new PlayerDutyComponent(presenter, LocationType.Content);
        OverworldComponent = new PlayerDutyComponent(presenter, LocationType.Overworld);
        PlayerActionComponent = new PlayerActionComponent(presenter);
    }

    #endregion

    #region Methods

    public void ShowFirstTab() => PlayerTabs.Select(FirstTabIndex);

    public void Draw()
    {
        var player = Presenter.GetSelectedPlayer();
        var isLoadingPlayer = Presenter.IsPlayerLoading();
        if (player == null)
        {
            return;
        }

        using var child = ImRaii.Child("###ConfigMenuOption_Player", new Vector2(-1, 0), false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        if (!child.Success)
        {
            return;
        }

        using var disabled = ImRaii.Disabled(isLoadingPlayer);

        var dutyFooter = OpenDutyComponent(player) is { HasFooter: true } duty ? duty : null;
        var hasPageFooter = (Presenter.CanReturnToEncounter || dutyFooter != null) && !IsSettingsTabOpen(player);
        var footerHeight = hasPageFooter ? Helper.FooterHeight * ImGuiHelpers.GlobalScale : 0f;
        using (var content = ImRaii.Child("###PlayerPageContent", new Vector2(-1, -footerHeight), false))
        {
            if (content.Success)
            {
                DrawTabs(player);
            }
        }

        if (!hasPageFooter)
        {
            return;
        }

        var hasReturn = DrawReturnToEncounter();
        dutyFooter?.DrawFooter(hasReturn);
    }

    private PlayerDutyComponent? OpenDutyComponent(PlayerView player) => PlayerTabs.CurrentIndex switch
    {
        HighEndTabIndex => HighEndDutyComponent,
        RegularTabIndex => RegularDutyComponent,
        OverworldTabIndex when !player.IsYourCharacter => OverworldComponent,
        _ => null,
    };

    private void DrawTabs(PlayerView player) => PlayerTabs.Draw(BuildTabs(player));

    private bool IsSettingsTabOpen(PlayerView player) => PlayerTabs.CurrentIndex == BuildTabs(player).Count - 1;

    private List<PillTab> BuildTabs(PlayerView player)
    {
        List<PillTab> tabs =
        [
            new(player.IsYourCharacter ? CharacterTabLabel : Language.PlayerInfo, PlayerSummaryComponent.Draw),
            new("High End Duties", HighEndDutyComponent.Draw),
            new("Regular Duties", RegularDutyComponent.Draw),
        ];

        if (!player.IsYourCharacter)
        {
            tabs.Add(new PillTab(Language.Overworld, OverworldComponent.Draw));
        }

        tabs.Add(new PillTab(Language.Notes, PlayerNotesComponent.Draw));
        tabs.Add(new PillTab(Language.Settings, () => DrawSettings(player)));
        return tabs;
    }

    private bool DrawReturnToEncounter()
    {
        if (!Presenter.CanReturnToEncounter)
        {
            return false;
        }

        if (Helper.FooterButtonLeft(PanelLabels.ReturnToEncounter, PanelLabels.ReturnToEncounterTooltip))
        {
            Presenter.ReturnToEncounter();
        }

        return true;
    }

    private void DrawSettingsFooter(ref bool restoreRequested)
    {
        if (DrawReturnToEncounter())
        {
            ImGui.SameLine();
        }

        restoreRequested = Helper.FooterButton(RestoreLabel, RestoreTooltip);
    }

    private void DrawSettings(PlayerView player)
    {
        using var indent = ImRaii.PushIndent(SettingsIndent);
        ImGuiHelpers.ScaledDummy(SettingsSpacing);

        player.PlayerConfig.PlayerConfigType = PlayerConfigType.Player;
        var restoreRequested = false;
        var drawnConfig = player.IsYourCharacter
            ? PlayerConfigComponent.DrawPlayerConfigTabs(player, SettingsTabs, displayOnly: true)
            : PlayerConfigComponent.DrawPlayerConfigTabs(
                player,
                SettingsTabs,
                new PillTab(Language.Actions, PlayerActionComponent.Draw),
                () => DrawSettingsFooter(ref restoreRequested));

        if (restoreRequested)
        {
            PlayerConfigService.RestorePlayerDefaults(player.Id);
            player.PlayerConfig = new PlayerConfig(PlayerConfigType.Player) { PlayerId = player.Id };
            return;
        }

        player.PlayerConfig = drawnConfig;
        if (!player.PlayerConfig.IsChanged)
        {
            return;
        }

        player.PlayerConfig.IsChanged = false;
        PlayerConfigService.UpdateConfig(player.Id, player.PlayerConfig);
    }

    #endregion
}
