using Dalamud.Bindings.ImGui;
using Glasswork.Backend;

namespace HaveWeMet;

public class SettingsListPage : ScreenBase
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

    private ScrollingList<ConfigMenuOption> MenuRows { get; }

    #endregion

    #region Constructors

    public SettingsListPage(SettingsPage settings_page)
    {
        this.MenuRows = new ScrollingList<ConfigMenuOption>("###Settings_Navigation", new ScrollingListRow<ConfigMenuOption>(o => o.ToString(), o => settings_page.SelectedOption == o, o => ImGui.GetTextLineHeight(), DrawOption, settings_page.Select));
    }

    #endregion

    #region Drawing

    public override void Draw() => this.MenuRows.Draw(MenuOptions);

    private static void DrawOption(ConfigMenuOption option)
    {
        Gw.TooltipFor(ImGui.IsItemHovered(), SettingHelp.ForPage(option));
        ImGui.TextUnformatted(LanguageLookup.TextOf(option.ToString()));
    }

    #endregion
}
