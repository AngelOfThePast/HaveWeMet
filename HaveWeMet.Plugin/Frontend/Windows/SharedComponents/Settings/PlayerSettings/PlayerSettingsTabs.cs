using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public static class PlayerSettingsTabs
{
    #region Fields

    private const int ListIconSourceWidth = 150;

    #endregion

    #region Properties

    private static string[] ListIconSourceNames => [Language.EmptyIcon, Language.CustomIcon, Language.MostSeenJob, Language.MostSeenDutyType, Language.RecentJob, Language.RecentDutyType];

    private static TagIconPicker[] ListIconPickers { get; } = Enumerable.Range(0, PlayerConfig.ListIconSlotCount)
                                                                        .Select(i => new TagIconPicker($"##ListIconPicker{i}"))
                                                                        .ToArray();

    #endregion

    #region Drawing

    public static PlayerConfig DrawPlayerConfigTabs(PlayerView player, TabSelector tabs, TabOption? extra_tab = null, bool has_footer = false)
    {
        var playerConfigSet = new PlayerConfigSet
        {
            PlayerConfigType = PlayerConfigType.Player,
            CurrentPlayerConfig = player.PlayerConfig,
            GroupPlayerConfigs = ServiceContext.GroupService.GetSettingsConfigs(player.AssignedGroups.Select(g => g.Id)),
        };
        return DrawConfigTabs(playerConfigSet, tabs, extra_tab, has_footer);
    }

    public static PlayerConfig DrawGroupConfigTabs(TabSelector tabs, PlayerConfig working_config, bool has_footer = false)
    {
        var playerConfigSet = new PlayerConfigSet
        {
            PlayerConfigType = PlayerConfigType.Group,
            CurrentPlayerConfig = working_config,
        };
        return DrawConfigTabs(playerConfigSet, tabs, null, has_footer);
    }

    public static PlayerConfig DrawDefaultConfigTabs(TabSelector tabs, PlayerConfig working_config, bool has_footer = false)
    {
        var playerConfigSet = new PlayerConfigSet
        {
            PlayerConfigType = PlayerConfigType.Default,
            CurrentPlayerConfig = working_config,
        };
        return DrawConfigTabs(playerConfigSet, tabs, null, has_footer);
    }

    private static PlayerConfig DrawConfigTabs(PlayerConfigSet player_config_set, TabSelector tabs, TabOption? extra_tab = null, bool has_footer = false)
    {
        var pills = new List<TabOption>
        {
            new(Language.Display, () => DrawTabContent("Display", () => DrawDisplayTab(player_config_set), has_footer)),
        };
        if (extra_tab != null)
        {
            var extra = extra_tab.Value;
            pills.Add(new TabOption(extra.Label, () => DrawTabContent(extra.Label, extra.Content, has_footer)));
        }

        tabs.Draw(pills);
        return player_config_set.CurrentPlayerConfig;
    }

    private static void DrawTabContent(string control_id, Action content, bool has_footer)
    {
        if (!has_footer)
        {
            content();
            return;
        }

        using var child = ImRaii.Child($"###ConfigTab_{control_id}", new Vector2(-1, -FooterButton.FooterHeight * ImGuiHelpers.GlobalScale), false);
        if (child.Success)
        {
            content();
        }
    }

    private static void DrawDisplayTab(PlayerConfigSet player_config_set)
    {
        ImGuiHelpers.ScaledDummy(2f);
        DrawColorPicker(Language.NameColor, player_config_set, c => c.PlayerListNameColor, ref player_config_set.CurrentPlayerConfig.PlayerListNameColor, ref player_config_set.CurrentPlayerConfig.IsChanged);
        for (var index = 0; index < PlayerConfig.ListIconSlotCount; index++)
        {
            DrawListIconSlot(player_config_set, index);
        }
    }

    private static void DrawColorPicker(string key, PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<uint>> property_selector, ref InheritableSetting<uint> saved_setting, ref bool is_changed)
    {
        var colorId = PlayerConfigService.ExtractProperty(player_config_set, property_selector).PropertyValue;
        using var rowScope = SettingRow.Begin(key, $"###{key}_SettingRow");
        using var choice = BeginDefaultChoice(key, player_config_set, property_selector, ref saved_setting, ref is_changed);

        var color = Sheets.GetUiColorAsVector4(colorId);
        if (ColorPicker.DrawButton(key, ref color))
        {
            saved_setting.Value = Sheets.FindClosestTextColor(color).Id;
            saved_setting.InheritOverride = ResolveInheritOverride(player_config_set, property_selector, saved_setting.Value);
            is_changed = true;
        }
    }

    private static IDisposable? BeginDefaultChoice<T>(string key, PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<T>> property_selector, ref InheritableSetting<T> saved_setting, ref bool is_changed)
    {
        if (!CanInherit(player_config_set))
        {
            return null;
        }

        var choice = InheritChoice.Begin(key, IsUsingDefault(player_config_set, property_selector), DefaultSourceLabel(player_config_set, property_selector), out var resetClicked);
        if (resetClicked)
        {
            ResetToDefault(player_config_set, property_selector, ref saved_setting, ref is_changed);
        }

        return choice;
    }

    private static void DrawListIconSlot(PlayerConfigSet player_config_set, int index)
    {
        Func<PlayerConfig, InheritableSetting<ListIconSlot>> selector = c => c.ListIcons[index];
        var slot = PlayerConfigService.ExtractProperty(player_config_set, selector).PropertyValue;
        using var rowScope = SettingRow.Begin(string.Format(Language.ListIcon, index + 1), $"###ListIcon{index}_SettingRow", Language.ListIconHelp);

        var canInherit = CanInherit(player_config_set);
        var firstSourceIndex = canInherit ? 1 : 0;
        var choices = canInherit ? ListIconChoicesWithDefault(player_config_set, selector) : ListIconSourceNames;
        var choiceIndex = IsUsingDefault(player_config_set, selector) ? 0 : (int)slot.Source + firstSourceIndex;
        if (Dropdown.Draw($"###ListIcon{index}_Source", ref choiceIndex, choices, ListIconSourceWidth))
        {
            if (choiceIndex < firstSourceIndex)
            {
                ResetToDefault(player_config_set, selector, ref player_config_set.CurrentPlayerConfig.ListIcons[index], ref player_config_set.CurrentPlayerConfig.IsChanged);
            }
            else
            {
                SetListIconSlot(player_config_set, index, WithSource(slot, (ListIconSource)(choiceIndex - firstSourceIndex)));
            }
        }

        if (slot.Source == ListIconSource.Custom)
        {
            DrawCustomIconPicker(player_config_set, index, slot);
        }
    }

    private static void DrawCustomIconPicker(PlayerConfigSet player_config_set, int index, ListIconSlot slot)
    {
        ImGui.SameLine();
        var picker = ListIconPickers[index];
        if (TagIconPicker.DrawButton($"##ListIcon{index}_Button", slot.CustomIcon))
        {
            picker.Open();
        }

        var pickedIcon = picker.Draw();
        if (pickedIcon != null)
        {
            SetListIconSlot(player_config_set, index, slot with { CustomIcon = pickedIcon.Value });
        }
    }

    #endregion

    #region Actions

    private static void SetListIconSlot(PlayerConfigSet player_config_set, int index, ListIconSlot slot)
    {
        var config = player_config_set.CurrentPlayerConfig;
        config.ListIcons[index].InheritOverride = ResolveInheritOverride(player_config_set, c => c.ListIcons[index], slot);
        config.ListIcons[index].Value = slot;
        config.IsChanged = true;
    }

    private static ListIconSlot WithSource(ListIconSlot slot, ListIconSource source)
    {
        return source == ListIconSource.Custom ? slot with { Source = source } : new ListIconSlot(source);
    }

    private static void ResetToDefault<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<T>> property_selector, ref InheritableSetting<T> saved_setting, ref bool is_changed)
    {
        saved_setting.InheritOverride = InheritOverride.Inherit;
        saved_setting.Value = PlayerConfigService.GetInheritedValue(player_config_set, property_selector);
        is_changed = true;
    }

    private static InheritOverride ResolveInheritOverride<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<T>> property_selector, object? new_value)
    {
        if (!CanInherit(player_config_set))
        {
            return InheritOverride.None;
        }

        return Equals(PlayerConfigService.GetInheritedValue(player_config_set, property_selector), new_value) ? InheritOverride.Inherit : InheritOverride.Override;
    }

    #endregion

    #region Loading

    private static string[] ListIconChoicesWithDefault(PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<ListIconSlot>> selector)
    {
        var inheritedSource = PlayerConfigService.GetInheritedValue(player_config_set, selector).Source;
        var sourceNames = ListIconSourceNames;
        return [$"{DefaultSourceLabel(player_config_set, selector)}: {sourceNames[(int)inheritedSource]}", .. sourceNames];
    }

    private static bool IsUsingDefault<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<T>> property_selector)
    {
        return CanInherit(player_config_set) && property_selector(player_config_set.CurrentPlayerConfig).InheritOverride != InheritOverride.Override;
    }

    private static string DefaultSourceLabel<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<T>> property_selector)
    {
        var inherited = PlayerConfigService.GetInheritedProperty(player_config_set, property_selector);
        var groupName = inherited.PlayerConfigType == PlayerConfigType.Group
            ? ServiceContext.GroupService.GetGroup(inherited.GroupId)?.Name
            : null;
        return InheritChoice.SourceLabel(groupName);
    }

    #endregion

    #region Helpers

    private static bool CanInherit(PlayerConfigSet player_config_set) => player_config_set.PlayerConfigType != PlayerConfigType.Default;

    #endregion
}
