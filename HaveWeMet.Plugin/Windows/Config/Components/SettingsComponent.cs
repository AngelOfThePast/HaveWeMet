using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;

namespace HaveWeMet;

public class SettingsComponent : IDisposable
{
    #region Fields

    private const string IconsTabLabel = "Icons";
    private const string TagsTabLabel = "Tags";
    private const string GroupsTabLabel = "Groups";
    private const string MarksTabLabel = "Marks";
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
    private readonly MarkRuleComponent MarkRuleComponent = new();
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

    private ConfigMenuOption SelectedOption => Enum.IsDefined(this.Config.SelectedConfigOption) ? MapLegacyOption(this.Config.SelectedConfigOption) : ConfigMenuOption.Window;

    #endregion

    #region Constructors

    public SettingsComponent()
    {
        this.BackupComponent.OnPlayerConfigChanged += () => this.OnPlayerConfigChanged?.Invoke();
        this.CategoryComponent.OnPlayerConfigChanged += () => this.OnPlayerConfigChanged?.Invoke();
        this.MarkRuleComponent.OnPlayerConfigChanged += () => this.OnPlayerConfigChanged?.Invoke();
        this.ContextMenuComponent.OnPlayerConfigChanged += () => this.OnPlayerConfigChanged?.Invoke();
        this.ContextMenuComponent.UpdateContextMenu += () => this.OnContextMenuUpdated?.Invoke();
        this.IconComponent.OnPlayerConfigChanged += () => this.OnPlayerConfigChanged?.Invoke();
        this.PlayerDefaultsComponent.OnPlayerConfigChanged += () => this.OnPlayerConfigChanged?.Invoke();
        this.TagComponent.OnPlayerConfigChanged += () => this.OnPlayerConfigChanged?.Invoke();
        this.WhatCountsAsMeetingComponent.OnPlayerConfigChanged += () => this.OnPlayerConfigChanged?.Invoke();
        this.SocialListComponent.OnPlayerConfigChanged += () => this.OnPlayerConfigChanged?.Invoke();
        this.WindowComponent.WindowConfigComponentWindowConfigChanged += () => this.OnWindowConfigChanged?.Invoke();
        this.WindowComponent.OnPlayerConfigChanged += () => this.OnPlayerConfigChanged?.Invoke();
        this.DataComponent.DrawBackupsTab = this.BackupComponent.Draw;
        Plugin.PluginInterface.LanguageChanged += this.OnLanguageChanged;
    }

    #endregion

    #region Methods

    public void ShowBatchDelete(DataActionType action)
    {
        this.DataComponent.ShowDeleteRecords(action);
        this.Select(ConfigMenuOption.Data);
    }

    public void Select(ConfigMenuOption option)
    {
        this.Config.SelectedConfigOption = MapLegacyOption(option);
        ServiceContext.ConfigService.SaveConfig(this.Config);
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
            if (ImGui.Selectable(Utils.GetLoc(option.ToString()), this.SelectedOption == option))
            {
                this.Select(option);
            }

            Gw.TooltipFor(ImGui.IsItemHovered(), SettingHelp.ForPage(option));
        }
    }

    public void DrawPage()
    {
        this.RefreshSizesAfterLanguageChange();

        using var child = ImRaii.Child("###Settings_Page", new Vector2(-1, 0), false);
        if (!child.Success)
        {
            return;
        }

        switch (this.SelectedOption)
        {
            case ConfigMenuOption.Window:
                this.WindowComponent.Draw();
                break;
            case ConfigMenuOption.ContextMenu:
                this.ContextMenuComponent.Draw();
                break;
            case ConfigMenuOption.PlayerIdentifiers:
                this.DrawPlayerIdentifiers();
                break;
            case ConfigMenuOption.PlayerDefaults:
                this.PlayerDefaultsComponent.Draw();
                break;
            case ConfigMenuOption.WhatCountsAsMeeting:
                this.WhatCountsAsMeetingComponent.Draw();
                break;
            case ConfigMenuOption.SocialLists:
                this.SocialListComponent.Draw();
                break;
            case ConfigMenuOption.Data:
                this.DataComponent.Draw();
                break;
        }
    }

    public void Dispose()
    {
        Plugin.PluginInterface.LanguageChanged -= this.OnLanguageChanged;
        this.CategoryComponent.Dispose();
        this.MarkRuleComponent.Dispose();
        this.PlayerDefaultsComponent.Dispose();
        this.TagComponent.Dispose();
        this.WhatCountsAsMeetingComponent.Dispose();
        this.SocialListComponent.Dispose();
        this.BackupComponent.Dispose();
        GC.SuppressFinalize(this);
    }

    private void OnLanguageChanged(string language_code)
    {
        this.IsLanguageChanged = true;
    }

    private void RefreshSizesAfterLanguageChange()
    {
        if (!this.IsLanguageChanged)
        {
            return;
        }

        this.IsLanguageChanged = false;
        this.BackupComponent.CalcSize();
    }

    private void DrawPlayerIdentifiers()
    {
        this.IdentifierTabs.Draw(
        [
            new PillTab(GroupsTabLabel, this.CategoryComponent.Draw),
            new PillTab(TagsTabLabel, this.TagComponent.Draw),
            new PillTab(IconsTabLabel, this.IconComponent.Draw),
            new PillTab(MarksTabLabel, this.MarkRuleComponent.Draw),
        ]);
    }

    private static ConfigMenuOption MapLegacyOption(ConfigMenuOption option)
    {
        return option switch
        {
            ConfigMenuOption.Icons or ConfigMenuOption.Tags or ConfigMenuOption.Categories => ConfigMenuOption.PlayerIdentifiers,
            ConfigMenuOption.Backups => ConfigMenuOption.Data,
            _ => option,
        };
    }

    #endregion

    #region Nested Classes

    public delegate void WindowConfigChangedDelegate();

    public delegate void PlayerConfigChangedDelegate();

    public delegate void ContextMenuUpdatedDelegate();

    #endregion
}
