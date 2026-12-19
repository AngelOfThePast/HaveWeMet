using System.Collections.Generic;
using System.Numerics;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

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
        this.Presenter = presenter;

        this.PlayerSummaryComponent = new PlayerSummaryComponent(presenter);
        this.PlayerNotesComponent = new PlayerNotesComponent(presenter);
        this.EncounterPage = new EncounterPageComponent(presenter);
        this.SessionPage = new SessionPageComponent(presenter);
        this.HighEndDutyComponent = new PlayerDutyComponent(presenter, LocationType.HighEndContent);
        this.RegularDutyComponent = new PlayerDutyComponent(presenter, LocationType.Content);
        this.OverworldComponent = new PlayerDutyComponent(presenter, LocationType.Overworld);
        this.PlayerActionComponent = new PlayerActionComponent(presenter);
    }

    #endregion

    #region Methods

    public void ShowFirstTab()
    {
        this.PlayerTabs.Select(FirstTabIndex);
    }

    public void Draw()
    {
        var player = this.Presenter.GetSelectedPlayer();
        var isLoadingPlayer = this.Presenter.IsPlayerLoading();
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

        var dutyFooter = this.OpenDutyComponent(player) is { HasFooter: true } duty ? duty : null;
        var hasPageFooter = (this.Presenter.CanReturnToEncounter ||
                             dutyFooter != null) &&
                            !this.IsSettingsTabOpen(player);
        var footerHeight = hasPageFooter ? Helper.FooterHeight * ImGuiHelpers.GlobalScale : 0f;
        using (var content = ImRaii.Child("###PlayerPageContent", new Vector2(-1, -footerHeight), false))
        {
            if (content.Success)
            {
                this.DrawTabs(player);
            }
        }

        if (!hasPageFooter)
        {
            return;
        }

        var hasReturn = this.DrawReturnToEncounter();
        dutyFooter?.DrawFooter(hasReturn);
    }

    private PlayerDutyComponent? OpenDutyComponent(PlayerView player)
    {
        return this.PlayerTabs.CurrentIndex switch
        {
            HighEndTabIndex => this.HighEndDutyComponent,
            RegularTabIndex => this.RegularDutyComponent,
            OverworldTabIndex when !player.IsYourCharacter => this.OverworldComponent,
            _ => null,
        };
    }

    private void DrawTabs(PlayerView player)
    {
        this.PlayerTabs.Draw(this.BuildTabs(player));
    }

    private bool IsSettingsTabOpen(PlayerView player)
    {
        return this.PlayerTabs.CurrentIndex == this.BuildTabs(player).Count - 1;
    }

    private List<PillTab> BuildTabs(PlayerView player)
    {
        List<PillTab> tabs =
        [
            new(player.IsYourCharacter ? CharacterTabLabel : Language.PlayerInfo, this.PlayerSummaryComponent.Draw),
            new("High End Duties", this.HighEndDutyComponent.Draw, !this.HighEndDutyComponent.HasAnything(player)),
            new("Regular Duties", this.RegularDutyComponent.Draw, !this.RegularDutyComponent.HasAnything(player)),
        ];

        if (!player.IsYourCharacter)
        {
            tabs.Add(new PillTab(Language.Overworld, this.OverworldComponent.Draw, !this.OverworldComponent.HasAnything(player)));
        }

        tabs.Add(new PillTab(Language.Notes, this.PlayerNotesComponent.Draw));
        tabs.Add(new PillTab(Language.Settings, () => this.DrawSettings(player)));
        return tabs;
    }

    private bool DrawReturnToEncounter()
    {
        if (!this.Presenter.CanReturnToEncounter)
        {
            return false;
        }

        if (Helper.FooterButtonLeft(PanelLabels.ReturnToEncounter, PanelLabels.ReturnToEncounterTooltip))
        {
            this.Presenter.ReturnToEncounter();
        }

        return true;
    }

    private void DrawSettingsFooter(ref bool restore_requested)
    {
        if (this.DrawReturnToEncounter())
        {
            ImGui.SameLine();
        }

        restore_requested = Helper.FooterButton(RestoreLabel, RestoreTooltip);
    }

    private void DrawSettings(PlayerView player)
    {
        using var indent = ImRaii.PushIndent(SettingsIndent);
        ImGuiHelpers.ScaledDummy(SettingsSpacing);

        player.PlayerConfig.PlayerConfigType = PlayerConfigType.Player;
        var restoreRequested = false;
        var drawnConfig = player.IsYourCharacter
            ? PlayerConfigComponent.DrawPlayerConfigTabs(player, this.SettingsTabs, display_only: true)
            : PlayerConfigComponent.DrawPlayerConfigTabs(
                player,
                this.SettingsTabs,
                new PillTab(Language.Actions, this.PlayerActionComponent.Draw),
                () => this.DrawSettingsFooter(ref restoreRequested));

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
