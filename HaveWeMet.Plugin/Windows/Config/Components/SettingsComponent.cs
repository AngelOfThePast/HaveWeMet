using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Main;

namespace HaveWeMet.Windows.Config.Components;

public class SettingsComponent : IDisposable
{
    #region Fields

    private const string IconsTabLabel = "Icons";
    private const string TagsTabLabel = "Tags";
    private const string GroupsTabLabel = "Groups";
    private static readonly ConfigMenuOption[] MenuOptions =
    [
        ConfigMenuOption.WhatCountsAsMeeting,
        ConfigMenuOption.Window,
        ConfigMenuOption.PlayerDefaults,
        ConfigMenuOption.PlayerIdentifiers,
        ConfigMenuOption.SocialLists,
        ConfigMenuOption.ContextMenu,
        ConfigMenuOption.Data,
    ];
    private readonly PillTabs IdentifierTabs = new("PlayerIdentifierTabs");
    private readonly PluginConfig Config = ServiceContext.ConfigService.GetConfig();
    private readonly WindowComponent WindowComponent = new();
    private readonly ContextMenuComponent ContextMenuComponent = new();
    private readonly IconComponent IconComponent = new();
    private readonly TagComponent TagComponent = new();
    private readonly PlayerDefaultsComponent PlayerDefaultsComponent = new();
    private readonly CategoryComponent CategoryComponent = new();
    private readonly WhatCountsAsMeetingComponent WhatCountsAsMeetingComponent = new();
    private readonly SocialListComponent SocialListComponent = new();
    private readonly BackupComponent BackupComponent = new();
    private readonly DataComponent DataComponent = new();
    private bool IsLanguageChanged = true;
    public event WindowConfigChangedDelegate? OnWindowConfigChanged;
    public event PlayerConfigChangedDelegate? OnPlayerConfigChanged;
    public event ContextMenuUpdatedDelegate? OnContextMenuUpdated;

    #endregion

    #region Properties

    private ConfigMenuOption SelectedOption => Enum.IsDefined(Config.SelectedConfigOption) ? MapLegacyOption(Config.SelectedConfigOption) : ConfigMenuOption.Window;

    #endregion

    #region Constructors

    public SettingsComponent()
    {
        BackupComponent.OnPlayerConfigChanged += () => OnPlayerConfigChanged?.Invoke();
        CategoryComponent.OnPlayerConfigChanged += () => OnPlayerConfigChanged?.Invoke();
        ContextMenuComponent.OnPlayerConfigChanged += () => OnPlayerConfigChanged?.Invoke();
        ContextMenuComponent.UpdateContextMenu += () => OnContextMenuUpdated?.Invoke();
        IconComponent.OnPlayerConfigChanged += () => OnPlayerConfigChanged?.Invoke();
        PlayerDefaultsComponent.OnPlayerConfigChanged += () => OnPlayerConfigChanged?.Invoke();
        TagComponent.OnPlayerConfigChanged += () => OnPlayerConfigChanged?.Invoke();
        WhatCountsAsMeetingComponent.OnPlayerConfigChanged += () => OnPlayerConfigChanged?.Invoke();
        SocialListComponent.OnPlayerConfigChanged += () => OnPlayerConfigChanged?.Invoke();
        WindowComponent.WindowConfigComponent_WindowConfigChanged += () => OnWindowConfigChanged?.Invoke();
        WindowComponent.OnPlayerConfigChanged += () => OnPlayerConfigChanged?.Invoke();
        DataComponent.DrawBackupsTab = BackupComponent.Draw;
        Plugin.PluginInterface.LanguageChanged += OnLanguageChanged;
    }

    #endregion

    #region Methods

    public void ShowBatchDelete(DataActionType action)
    {
        DataComponent.ShowDeleteRecords(action);
        Select(ConfigMenuOption.Data);
    }

    public void Select(ConfigMenuOption option)
    {
        Config.SelectedConfigOption = MapLegacyOption(option);
        ServiceContext.ConfigService.SaveConfig(Config);
    }

    public void DrawNavigation()
    {
        using var child = ImRaii.Child("###Settings_Navigation", new Vector2(PlayerListLayout.PanelWidth, 0), true, ImGuiWindowFlags.HorizontalScrollbar);
        if (!child.Success)
        {
            return;
        }

        foreach (var option in MenuOptions)
        {
            if (ImGui.Selectable(Utils.GetLoc(option.ToString()), SelectedOption == option))
            {
                Select(option);
            }

            Gw.TooltipFor(ImGui.IsItemHovered(), SettingHelp.ForPage(option));
        }
    }

    public void DrawPage()
    {
        RefreshSizesAfterLanguageChange();

        using var child = ImRaii.Child("###Settings_Page", new Vector2(-1, 0), false);
        if (!child.Success)
        {
            return;
        }

        switch (SelectedOption)
        {
            case ConfigMenuOption.Window:
                WindowComponent.Draw();
                break;
            case ConfigMenuOption.ContextMenu:
                ContextMenuComponent.Draw();
                break;
            case ConfigMenuOption.PlayerIdentifiers:
                DrawPlayerIdentifiers();
                break;
            case ConfigMenuOption.PlayerDefaults:
                PlayerDefaultsComponent.Draw();
                break;
            case ConfigMenuOption.WhatCountsAsMeeting:
                WhatCountsAsMeetingComponent.Draw();
                break;
            case ConfigMenuOption.SocialLists:
                SocialListComponent.Draw();
                break;
            case ConfigMenuOption.Data:
                DataComponent.Draw();
                break;
        }
    }

    public void Dispose()
    {
        Plugin.PluginInterface.LanguageChanged -= OnLanguageChanged;
        CategoryComponent.Dispose();
        PlayerDefaultsComponent.Dispose();
        TagComponent.Dispose();
        WhatCountsAsMeetingComponent.Dispose();
        SocialListComponent.Dispose();
        BackupComponent.Dispose();
        GC.SuppressFinalize(this);
    }

    private void OnLanguageChanged(string languageCode) => IsLanguageChanged = true;

    private void RefreshSizesAfterLanguageChange()
    {
        if (!IsLanguageChanged)
        {
            return;
        }

        IsLanguageChanged = false;
        BackupComponent.CalcSize();
    }

    private void DrawPlayerIdentifiers()
    {
        IdentifierTabs.Draw(
        [
            new PillTab(GroupsTabLabel, CategoryComponent.Draw),
            new PillTab(TagsTabLabel, TagComponent.Draw),
            new PillTab(IconsTabLabel, IconComponent.Draw),
        ]);
    }

    private static ConfigMenuOption MapLegacyOption(ConfigMenuOption option) => option switch
    {
        ConfigMenuOption.Icons or ConfigMenuOption.Tags or ConfigMenuOption.Categories => ConfigMenuOption.PlayerIdentifiers,
        ConfigMenuOption.Backups => ConfigMenuOption.Data,
        _ => option,
    };

    #endregion

    #region Nested Classes

    public delegate void WindowConfigChangedDelegate();

    public delegate void PlayerConfigChangedDelegate();

    public delegate void ContextMenuUpdatedDelegate();

    #endregion
}
