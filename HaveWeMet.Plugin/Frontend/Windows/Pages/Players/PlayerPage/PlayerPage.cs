using System.Collections.Generic;
using System.Numerics;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public class PlayerPage
{
    #region Fields

    private const float SettingsIndent = 6f;
    private const float SettingsSpacing = 3f;
    private const int FirstTabIndex = 0;
    private const int HighEndTabIndex = 1;
    private const int RegularTabIndex = 2;
    private const int OverworldTabIndex = 3;

    #endregion

    #region Properties

    private IMainPresenter Presenter { get; }
    private PlayerInfoTab SummaryTab { get; }
    private PlayerNotesTab NotesTab { get; }
    private PlayerDutiesTab HighEndDutyTab { get; }
    private PlayerDutiesTab RegularDutyTab { get; }
    private PlayerDutiesTab OverworldTab { get; }
    private PlayerActionsTab ActionsTab { get; }
    private TabSelector SettingsTabs { get; } = new("PlayerSettingsTabs");

    public TabSelector PlayerTabs { get; } = new("PlayerPanelTabs");

    #endregion

    #region Constructors

    public PlayerPage(IMainPresenter presenter)
    {
        this.Presenter = presenter;

        this.SummaryTab = new PlayerInfoTab(presenter);
        this.NotesTab = new PlayerNotesTab(presenter);
        this.HighEndDutyTab = new PlayerDutiesTab(presenter, LocationType.HighEndContent);
        this.RegularDutyTab = new PlayerDutiesTab(presenter, LocationType.Content);
        this.OverworldTab = new PlayerDutiesTab(presenter, LocationType.Overworld);
        this.ActionsTab = new PlayerActionsTab(presenter);
    }

    #endregion

    #region Drawing

    public void Draw()
    {
        var player = this.Presenter.SelectedPlayer;
        if (player == null)
        {
            return;
        }

        using var child = ImRaii.Child("###ConfigMenuOption_Player", new Vector2(-1, 0), false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        if (!child.Success)
        {
            return;
        }

        using var disabled = ImRaii.Disabled(this.Presenter.IsPlayerLoading);

        var openDutyTab = this.OpenDutyTab(player);
        var hasDutyFooter = openDutyTab != null && openDutyTab.HasFooter;
        var tabs = this.BuildTabs(player);
        var isSettingsOpen = this.PlayerTabs.CurrentIndex == tabs.Count - 1;
        var hasPageFooter = !isSettingsOpen && (this.Presenter.CanReturnToEncounter || hasDutyFooter);
        var footerHeight = hasPageFooter ? FooterButton.FooterHeight * ImGuiHelpers.GlobalScale : 0f;
        using (var content = ImRaii.Child("###PlayerPageContent", new Vector2(-1, -footerHeight), false))
        {
            if (content.Success)
            {
                this.PlayerTabs.Draw(tabs);
            }
        }

        if (hasPageFooter)
        {
            var hasReturn = this.DrawReturnToEncounter();
            if (hasDutyFooter)
            {
                openDutyTab!.DrawFooter(hasReturn);
            }
        }
    }

    private List<TabOption> BuildTabs(PlayerView player)
    {
        List<TabOption> tabs =
        [
            new(player.IsYourCharacter ? Language.Character : Language.PlayerInfo, this.SummaryTab.Draw),
            new(Language.HighEndDuties, this.HighEndDutyTab.Draw, !this.HighEndDutyTab.HasAnything(player)),
            new(Language.RegularDuties, this.RegularDutyTab.Draw, !this.RegularDutyTab.HasAnything(player)),
        ];

        if (!player.IsYourCharacter)
        {
            tabs.Add(new TabOption(Language.Overworld, this.OverworldTab.Draw, !this.OverworldTab.HasAnything(player)));
        }

        tabs.Add(new TabOption(Language.Notes, this.NotesTab.Draw));
        tabs.Add(new TabOption(Language.Settings, () => this.DrawSettings(player)));
        return tabs;
    }

    private PlayerDutiesTab? OpenDutyTab(PlayerView player)
    {
        return this.PlayerTabs.CurrentIndex switch
        {
            HighEndTabIndex => this.HighEndDutyTab,
            RegularTabIndex => this.RegularDutyTab,
            OverworldTabIndex when !player.IsYourCharacter => this.OverworldTab,
            _ => null,
        };
    }

    private void DrawSettings(PlayerView player)
    {
        using var indent = ImRaii.PushIndent(SettingsIndent);
        ImGuiHelpers.ScaledDummy(SettingsSpacing);

        player.PlayerConfig.PlayerConfigType = PlayerConfigType.Player;
        var drawnConfig = player.IsYourCharacter
            ? PlayerSettingsTabs.DrawPlayerConfigTabs(player, this.SettingsTabs)
            : PlayerSettingsTabs.DrawPlayerConfigTabs(player, this.SettingsTabs, new TabOption(Language.Actions, this.ActionsTab.Draw), has_footer: true);
        var wantsRestore = !player.IsYourCharacter && this.DrawSettingsFooter();
        if (wantsRestore)
        {
            PlayerConfigService.RestorePlayerDefaults(player.Id);
            player.PlayerConfig = new PlayerConfig(PlayerConfigType.Player) { PlayerId = player.Id };
        }
        else
        {
            player.PlayerConfig = drawnConfig;
            if (drawnConfig.IsChanged)
            {
                drawnConfig.IsChanged = false;
                PlayerConfigService.UpdateConfig(player.Id, drawnConfig);
            }
        }
    }

    private bool DrawSettingsFooter()
    {
        if (this.DrawReturnToEncounter())
        {
            ImGui.SameLine();
        }

        return FooterButton.DrawRight(Language.RestorePlayerDefaults, Language.RestorePlayerDefaultsTooltip);
    }

    private bool DrawReturnToEncounter()
    {
        if (!this.Presenter.CanReturnToEncounter)
        {
            return false;
        }

        if (FooterButton.DrawLeft(Language.ReturnToEncounter, Language.ReturnToEncounterTooltip))
        {
            this.Presenter.ReturnToEncounter();
        }

        return true;
    }

    #endregion

    #region Actions

    public void ShowFirstTab() => this.PlayerTabs.Select(FirstTabIndex);

    #endregion
}
