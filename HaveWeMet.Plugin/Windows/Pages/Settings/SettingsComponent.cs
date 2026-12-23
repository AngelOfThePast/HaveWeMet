using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;

namespace HaveWeMet;

public class SettingsComponent : IDisposable
{
    #region Properties

    private static ConfigMenuOption[] MenuOptions { get; } =
    [
        ConfigMenuOption.WhatCountsAsMeeting,
        ConfigMenuOption.Window,
        ConfigMenuOption.PlayerDefaults,
        ConfigMenuOption.PlayerIdentifiers,
        ConfigMenuOption.SocialLists,
        ConfigMenuOption.ContextMenu,
        ConfigMenuOption.Data,
    ];

    private PluginConfig Config { get; } = ServiceContext.ConfigService.GetConfig();
    private WhatCountsAsMeetingComponent MeetingSettings { get; } = new();
    private WindowComponent WindowSettings { get; } = new();
    private PlayerDefaultsComponent PlayerDefaults { get; } = new();
    private PillTabs IdentifierTabs { get; } = new("PlayerIdentifierTabs");
    private GroupComponent GroupSettings { get; } = new();
    private TagComponent TagSettings { get; } = new();
    private IconComponent IconSettings { get; } = new();
    private MarkRuleComponent MarkSettings { get; } = new();
    private SocialListComponent SocialListSettings { get; } = new();
    private ContextMenuComponent IntegrationSettings { get; } = new();
    private DataComponent DataSettings { get; } = new();

    private ConfigComponentBase[] Pages =>
    [
        this.MeetingSettings, this.WindowSettings, this.PlayerDefaults, this.GroupSettings, this.TagSettings,
        this.IconSettings, this.MarkSettings, this.SocialListSettings, this.IntegrationSettings, this.DataSettings,
    ];

    private ConfigMenuOption SelectedOption => Enum.IsDefined(this.Config.SelectedConfigOption) ? PageHolding(this.Config.SelectedConfigOption) : ConfigMenuOption.Window;

    #endregion

    #region Events

    public event Action? OnWindowConfigChanged;
    public event Action? OnPlayerConfigChanged;

    #endregion

    #region Constructors

    public SettingsComponent()
    {
        this.WindowSettings.OnWindowConfigChanged += () => this.OnWindowConfigChanged?.Invoke();
        foreach (var page in this.Pages)
        {
            page.OnPlayerConfigChanged += () => this.OnPlayerConfigChanged?.Invoke();
        }
    }

    #endregion

    #region Start and Stop

    public void Dispose()
    {
        foreach (var page in this.Pages)
        {
            page.Dispose();
        }

        GC.SuppressFinalize(this);
    }

    #endregion

    #region Drawing

    public void DrawNavigation()
    {
        using var child = ImRaii.Child("###Settings_Navigation", new Vector2(PlayerListLayout.PanelWidth, 0), true, ImGuiWindowFlags.HorizontalScrollbar);
        if (!child.Success)
        {
            return;
        }

        foreach (var option in MenuOptions)
        {
            if (ImGui.Selectable(LanguageLookup.TextOf(option.ToString()), this.SelectedOption == option))
            {
                this.Select(option);
            }

            Gw.TooltipFor(ImGui.IsItemHovered(), SettingHelp.ForPage(option));
        }
    }

    public void DrawPage()
    {
        using var child = ImRaii.Child("###Settings_Page", new Vector2(-1, 0), false);
        if (!child.Success)
        {
            return;
        }

        switch (this.SelectedOption)
        {
            case ConfigMenuOption.WhatCountsAsMeeting:
                this.MeetingSettings.Draw();
                break;
            case ConfigMenuOption.Window:
                this.WindowSettings.Draw();
                break;
            case ConfigMenuOption.PlayerDefaults:
                this.PlayerDefaults.Draw();
                break;
            case ConfigMenuOption.PlayerIdentifiers:
                this.DrawPlayerIdentifiers();
                break;
            case ConfigMenuOption.SocialLists:
                this.SocialListSettings.Draw();
                break;
            case ConfigMenuOption.ContextMenu:
                this.IntegrationSettings.Draw();
                break;
            case ConfigMenuOption.Data:
                this.DataSettings.Draw();
                break;
        }
    }

    private void DrawPlayerIdentifiers()
    {
        this.IdentifierTabs.Draw(
        [
            new PillTab(Language.Groups, this.GroupSettings.Draw),
            new PillTab(Language.Tags, this.TagSettings.Draw),
            new PillTab(Language.Icons, this.IconSettings.Draw),
            new PillTab(Language.NameplateMarksTab, this.MarkSettings.Draw),
        ]);
    }

    #endregion

    #region Actions

    public void ShowBatchDelete(DeletionType wanted_deletion)
    {
        this.DataSettings.ShowDeleteRecords(wanted_deletion);
        this.Select(ConfigMenuOption.Data);
    }

    public void Select(ConfigMenuOption option)
    {
        this.Config.SelectedConfigOption = PageHolding(option);
        ServiceContext.ConfigService.SaveConfig(this.Config);
    }

    #endregion

    #region Helpers

    private static ConfigMenuOption PageHolding(ConfigMenuOption option)
    {
        return option switch
        {
            ConfigMenuOption.Icons or ConfigMenuOption.Tags or ConfigMenuOption.Groups => ConfigMenuOption.PlayerIdentifiers,
            ConfigMenuOption.Backups => ConfigMenuOption.Data,
            _ => option,
        };
    }

    #endregion
}
