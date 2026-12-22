using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;

namespace HaveWeMet;

public static class PlayerConfigComponent
{
    #region Fields

    private const string ListIconLabel = "Icon {0}";
    private const string ListIconHelp = "Shown before the player's name in the list.";
    private const int ListIconSourceWidth = 150;
    private static readonly string[] ListIconSourceNames = ["Empty", "Custom icon", "Most seen job", "Most seen duty type", "Recent job", "Recent duty type"];
    private static readonly TagIconPicker[] ListIconPickers = Enumerable.Range(0, PlayerConfig.ListIconSlotCount)
                                                                        .Select(i => new TagIconPicker($"##ListIconPicker{i}"))
                                                                        .ToArray();

    #endregion

    #region Properties

    public static string[] InheritOrOverride { get; } =
    {
        InheritOverride.Inherit.ToString(),
        InheritOverride.Override.ToString(),
    };

    #endregion

    #region Methods

    public static PlayerConfig DrawPlayerConfigTabs(PlayerView player, PillTabs tabs, PillTab? extra_tab = null, Action? footer = null, bool display_only = false)
    {

        var playerConfigSet = new PlayerConfigSet
        {
            PlayerConfigType = PlayerConfigType.Player,
            CurrentPlayerConfig = player.PlayerConfig,
            CategoryPlayerConfigs = ServiceContext.CategoryService.GetSettingsConfigs(player.AssignedCategories.Select(c => c.Id)),
        };

        return DrawConfigTabs(playerConfigSet, tabs, extra_tab, footer, display_only);
    }

    public static PlayerConfig DrawCategoryConfigTabs(PillTabs tabs, PlayerConfig working_config, Action? footer = null)
    {
        var playerConfigSet = new PlayerConfigSet
        {
            PlayerConfigType = PlayerConfigType.Category,
            CurrentPlayerConfig = working_config,
        };

        return DrawConfigTabs(playerConfigSet, tabs, null, footer);
    }

    public static PlayerConfig DrawDefaultConfigTabs(PillTabs tabs, PlayerConfig working_config, Action? footer = null)
    {
        var playerConfigSet = new PlayerConfigSet
        {
            PlayerConfigType = PlayerConfigType.Default,
            CurrentPlayerConfig = working_config,
        };

        return DrawConfigTabs(playerConfigSet, tabs, null, footer);
    }

    private static PlayerConfig DrawConfigTabs(PlayerConfigSet player_config_set, PillTabs tabs, PillTab? extra_tab = null, Action? footer = null, bool display_only = false)
    {
        var pills = new List<PillTab>
        {
            new(Language.Display, () => DrawTabContent("Display", () => DrawDisplayTab(player_config_set), footer)),
        };
        if (extra_tab is { } extra)
        {
            pills.Add(new PillTab(extra.Label, () => DrawTabContent(extra.Label, extra.Content, footer)));
        }

        tabs.Draw(pills);

        return player_config_set.CurrentPlayerConfig;
    }

    private static void DrawTabContent(string control_id, Action content, Action? footer)
    {
        if (footer == null)
        {
            content();
            return;
        }

        using (var child = ImRaii.Child($"###ConfigTab_{control_id}", new Vector2(-1, -Helper.FooterHeight * ImGuiHelpers.GlobalScale), false))
        {
            if (child.Success)
            {
                content();
            }
        }

        footer();
    }

    private static InheritOverride ResolveInheritOverride<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<T>> property_selector, object? new_value)
    {
        switch (player_config_set.PlayerConfigType)
        {
            case PlayerConfigType.Default:
                return InheritOverride.None;
            default:
                return Equals(PlayerConfigService.GetInheritedValue(player_config_set, property_selector), new_value) ? InheritOverride.Inherit : InheritOverride.Override;
        }
    }

    private static bool CanInherit(PlayerConfigSet player_config_set)
    {
        return player_config_set.PlayerConfigType != PlayerConfigType.Default;
    }

    private static bool IsUsingDefault<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<T>> property_selector)
    {
        return CanInherit(player_config_set) &&
               property_selector(player_config_set.CurrentPlayerConfig).InheritOverride != InheritOverride.Override;
    }

    private static string DefaultSourceLabel<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<T>> property_selector)
    {
        var inherited = PlayerConfigService.GetInheritedProperty(player_config_set, property_selector);
        var groupName = inherited.PlayerConfigType == PlayerConfigType.Category
            ? ServiceContext.CategoryService.GetCategoryById(inherited.CategoryId)?.Name
            : null;
        return InheritChoice.SourceLabel(groupName);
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

    private static void ResetToDefault<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<T>> property_selector, ref InheritableSetting<T> saved_setting, ref bool is_changed)
    {
        saved_setting.InheritOverride = InheritOverride.Inherit;
        saved_setting.Value = PlayerConfigService.GetInheritedValue(player_config_set, property_selector);
        is_changed = true;
    }

    private static void DrawDisplayTab(PlayerConfigSet player_config_set)
    {
        ImGuiHelpers.ScaledDummy(2f);

        DrawColorPicker(Language.NameColor, player_config_set, pc => pc.PlayerListNameColor,
                        ref player_config_set.CurrentPlayerConfig.PlayerListNameColor,
                        ref player_config_set.CurrentPlayerConfig.IsChanged);

        for (var index = 0; index < PlayerConfig.ListIconSlotCount; index++)
        {
            DrawListIconSlot(player_config_set, index);
        }
    }

    private static void DrawListIconSlot(PlayerConfigSet player_config_set, int index)
    {
        Func<PlayerConfig, InheritableSetting<ListIconSlot>> selector = pc => pc.ListIcons[index];
        var slot = PlayerConfigService.ExtractProperty(player_config_set, selector).PropertyValue;
        using var rowScope = Helper.BeginSettingRow(string.Format(ListIconLabel, index + 1), $"###ListIcon{index}_SettingRow", ListIconHelp);

        var canInherit = CanInherit(player_config_set);
        var firstSourceIndex = canInherit ? 1 : 0;
        var choices = canInherit ? ListIconChoicesWithDefault(player_config_set, selector) : ListIconSourceNames;
        var choiceIndex = IsUsingDefault(player_config_set, selector) ? 0 : (int)slot.Source + firstSourceIndex;
        if (Helper.Combo($"###ListIcon{index}_Source", ref choiceIndex, choices, ListIconSourceWidth, false, false))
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

        if (slot.Source != ListIconSource.Custom)
        {
            return;
        }

        ImGui.SameLine();
        var picker = ListIconPickers[index];
        if (TagIconPicker.DrawButton($"##ListIcon{index}_Button", slot.CustomIcon))
        {
            picker.Open();
        }

        if (picker.Draw() is { } choice)
        {
            SetListIconSlot(player_config_set, index, slot with { CustomIcon = choice });
        }
    }

    private static string[] ListIconChoicesWithDefault(PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<ListIconSlot>> selector)
    {
        var inheritedSource = PlayerConfigService.GetInheritedValue(player_config_set, selector).Source;
        return [$"{DefaultSourceLabel(player_config_set, selector)}: {ListIconSourceNames[(int)inheritedSource]}", .. ListIconSourceNames];
    }

    private static ListIconSlot WithSource(ListIconSlot slot, ListIconSource source)
    {
        return source == ListIconSource.Custom ? slot with { Source = source } : new ListIconSlot(source);
    }

    private static void SetListIconSlot(PlayerConfigSet player_config_set, int index, ListIconSlot slot)
    {
        var config = player_config_set.CurrentPlayerConfig;
        config.ListIcons[index].InheritOverride = ResolveInheritOverride(player_config_set, pc => pc.ListIcons[index], slot);
        config.ListIcons[index].Value = slot;
        config.IsChanged = true;
    }

    private static void DrawColorPicker(string key, PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<uint>> property_selector, ref InheritableSetting<uint> saved_setting, ref bool is_changed)
    {
        var colorId = PlayerConfigService.ExtractProperty(player_config_set, property_selector).PropertyValue;
        using var rowScope = Helper.BeginSettingRow(key, $"###{key}_SettingRow");
        using var choice = BeginDefaultChoice(key, player_config_set, property_selector, ref saved_setting, ref is_changed);

        var color = Sheets.GetUiColorAsVector4(colorId);
        if (Helper.SimpleUiColorPicker(key, ref color, false))
        {
            var selectedColorId = Sheets.FindClosestTextColor(color).Id;
            saved_setting.InheritOverride = ResolveInheritOverride(player_config_set, property_selector, selectedColorId);
            saved_setting.Value = selectedColorId;
            is_changed = true;
        }
    }

    #endregion
}
