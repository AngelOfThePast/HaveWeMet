using System;
using System.Numerics;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public class SettingsPage : IDisposable
{
    #region Properties

    private PluginConfig Config { get; } = ServiceContext.ConfigService.GetConfig();
    private MeetingSettingsPage MeetingSettings { get; } = new();
    private WindowSettingsPage WindowSettings { get; } = new();
    private PlayerDefaultsPage PlayerDefaults { get; } = new();
    private TabSelector IdentifierTabs { get; } = new("PlayerIdentifierTabs");
    private GroupSettingsTab GroupSettings { get; } = new();
    private TagSettingsTab TagSettings { get; } = new();
    private IconSettingsTab IconSettings { get; } = new();
    private NameplateMarksTab MarkSettings { get; } = new();
    private SocialListSettingsPage SocialListSettings { get; } = new();
    private IntegrationsPage IntegrationSettings { get; } = new();
    private DataSettingsPage DataSettings { get; } = new();

    private SettingsScreenBase[] Pages =>
    [
        this.MeetingSettings, this.WindowSettings, this.PlayerDefaults, this.GroupSettings, this.TagSettings,
        this.IconSettings, this.MarkSettings, this.SocialListSettings, this.IntegrationSettings, this.DataSettings,
    ];

    public ConfigMenuOption SelectedOption => Enum.IsDefined(this.Config.SelectedConfigOption) ? PageHolding(this.Config.SelectedConfigOption) : ConfigMenuOption.Window;

    #endregion

    #region Events

    public event Action? OnWindowConfigChanged;
    public event Action? OnPlayerConfigChanged;

    #endregion

    #region Constructors

    public SettingsPage()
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

    public void Draw()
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
            new TabOption(Language.Groups, this.GroupSettings.Draw),
            new TabOption(Language.Tags, this.TagSettings.Draw),
            new TabOption(Language.Icons, this.IconSettings.Draw),
            new TabOption(Language.NameplateMarksTab, this.MarkSettings.Draw),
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
