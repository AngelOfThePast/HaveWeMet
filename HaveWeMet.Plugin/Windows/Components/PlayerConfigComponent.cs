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
        .Select(index => new TagIconPicker($"##ListIconPicker{index}"))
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
            CategoryPlayerConfigs = ServiceContext.CategoryService.GetSettingsConfigs(player.AssignedCategories.Select(category => category.Id)),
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
        if (!display_only)
        {
            pills.Add(new(Language.Nameplate, () => DrawTabContent("Nameplate", () => DrawNameplateTab(player_config_set), footer)));
            pills.Add(new(Language.Alerts, () => DrawTabContent("Alerts", () => DrawAlertsTab(player_config_set), footer)));
        }

        if (extra_tab is { } extra)
        {
            pills.Add(new PillTab(extra.Label, () => DrawTabContent(extra.Label, extra.Content, footer)));
        }

        tabs.Draw(pills);

        return player_config_set.CurrentPlayerConfig;
    }

    private static void DrawTabContent(string id, Action content, Action? footer)
    {
        if (footer == null)
        {
            content();
            return;
        }

        using (var child = ImRaii.Child($"###ConfigTab_{id}", new Vector2(-1, -Helper.FooterHeight * ImGuiHelpers.GlobalScale), false))
        {
            if (child.Success)
            {
                content();
            }
        }

        footer();
    }

    private static InheritOverride ResolveInheritOverride<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, ConfigValue<T>> property_selector, object? new_value)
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

    private static bool IsUsingDefault<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, ConfigValue<T>> property_selector)
    {
        return CanInherit(player_config_set) && property_selector(player_config_set.CurrentPlayerConfig).InheritOverride != InheritOverride.Override;
    }

    private static string DefaultSourceLabel<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, ConfigValue<T>> property_selector)
    {
        var inherited = PlayerConfigService.GetInheritedProperty(player_config_set, property_selector);
        var groupName = inherited.PlayerConfigType == PlayerConfigType.Category
            ? ServiceContext.CategoryService.GetCategoryById(inherited.CategoryId)?.Name
            : null;
        return InheritChoice.SourceLabel(groupName);
    }

    private static IDisposable? BeginDefaultChoice<T>(
        string key,
        PlayerConfigSet player_config_set,
        Func<PlayerConfig, ConfigValue<T>> property_selector,
        ref ConfigValue<T> config,
        ref bool is_changed)
    {
        if (!CanInherit(player_config_set))
        {
            return null;
        }

        var choice = InheritChoice.Begin(key, IsUsingDefault(player_config_set, property_selector), DefaultSourceLabel(player_config_set, property_selector), out var resetClicked);
        if (resetClicked)
        {
            ResetToDefault(player_config_set, property_selector, ref config, ref is_changed);
        }

        return choice;
    }

    private static void ResetToDefault<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, ConfigValue<T>> property_selector, ref ConfigValue<T> config, ref bool is_changed)
    {
        config.InheritOverride = InheritOverride.Inherit;
        config.Value = PlayerConfigService.GetInheritedValue(player_config_set, property_selector);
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
        Func<PlayerConfig, ConfigValue<ListIconSlot>> selector = pc => pc.ListIcons[index];
        var slot = PlayerConfigService.ExtractProperty(player_config_set, selector).PropertyValue;
        using var row = Helper.BeginSettingRow(string.Format(ListIconLabel, index + 1), $"###ListIcon{index}_SettingRow", ListIconHelp);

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

    private static string[] ListIconChoicesWithDefault(PlayerConfigSet player_config_set, Func<PlayerConfig, ConfigValue<ListIconSlot>> selector)
    {
        var inheritedSource = PlayerConfigService.GetInheritedValue(player_config_set, selector).Source;
        var defaultChoice = $"{DefaultSourceLabel(player_config_set, selector)}: {ListIconSourceNames[(int)inheritedSource]}";
        return [defaultChoice, .. ListIconSourceNames];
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

    private static void DrawNameplateTab(PlayerConfigSet player_config_set)
    {
        using (SettingsSection.Begin(Language.NameplateColors))
        {
            DrawNameplateColorRows(player_config_set);
        }

        using (SettingsSection.Begin(Language.NameplateTitle))
        {
            DrawNameplateTitleRows(player_config_set);
        }

        using (SettingsSection.Begin(Language.NameplateConditions))
        {
            DrawNameplateConditionRows(player_config_set);
        }
    }

    private static void DrawNameplateColorRows(PlayerConfigSet player_config_set)
    {
        DrawCheckbox(Language.NameplateUseColor, player_config_set, pc => pc.NameplateUseColor,
                     ref player_config_set.CurrentPlayerConfig.NameplateUseColor,
                     ref player_config_set.CurrentPlayerConfig.IsChanged);
        DrawCheckbox(Language.NameplateUseColorIfDead, player_config_set, pc => pc.NameplateUseColorIfDead,
                     ref player_config_set.CurrentPlayerConfig.NameplateUseColorIfDead,
                     ref player_config_set.CurrentPlayerConfig.IsChanged);

        if (!player_config_set.CurrentPlayerConfig.NameplateUseColor.Value)
        {
            return;
        }

        DrawColorPicker(Language.NameplateColor, player_config_set, pc => pc.NameplateColor,
                        ref player_config_set.CurrentPlayerConfig.NameplateColor,
                        ref player_config_set.CurrentPlayerConfig.IsChanged);
    }

    private static void DrawNameplateTitleRows(PlayerConfigSet player_config_set)
    {
        DrawCombo(Language.NameplateTitle, player_config_set, pc => pc.NameplateTitleType,
                  ref player_config_set.CurrentPlayerConfig.NameplateTitleType,
                  ref player_config_set.CurrentPlayerConfig.IsChanged);
        if (player_config_set.CurrentPlayerConfig.NameplateTitleType.Value != NameplateTitleType.CustomTitle)
        {
            return;
        }

        DrawTextConfig(Language.CustomTitle, player_config_set, pc => pc.NameplateCustomTitle,
                       ref player_config_set.CurrentPlayerConfig.NameplateCustomTitle,
                       ref player_config_set.CurrentPlayerConfig.IsChanged);
    }

    private static void DrawNameplateConditionRows(PlayerConfigSet player_config_set)
    {
        DrawCheckbox(Language.ShowInOverworld, player_config_set, pc => pc.NameplateShowInOverworld,
                     ref player_config_set.CurrentPlayerConfig.NameplateShowInOverworld,
                     ref player_config_set.CurrentPlayerConfig.IsChanged);
        DrawCheckbox(Language.ShowInContent, player_config_set, pc => pc.NameplateShowInContent,
                     ref player_config_set.CurrentPlayerConfig.NameplateShowInContent,
                     ref player_config_set.CurrentPlayerConfig.IsChanged);
        DrawCheckbox(Language.ShowInHighEndContent, player_config_set, pc => pc.NameplateShowInHighEndContent,
                     ref player_config_set.CurrentPlayerConfig.NameplateShowInHighEndContent,
                     ref player_config_set.CurrentPlayerConfig.IsChanged);
    }

    private static void DrawAlertsTab(PlayerConfigSet player_config_set)
    {
        ImGuiHelpers.ScaledDummy(2f);

        DrawCheckbox(Language.NameChangeAlert, player_config_set, pc => pc.AlertNameChange,
                     ref player_config_set.CurrentPlayerConfig.AlertNameChange,
                     ref player_config_set.CurrentPlayerConfig.IsChanged);
        DrawCheckbox(Language.WorldTransferAlert, player_config_set, pc => pc.AlertWorldTransfer,
                     ref player_config_set.CurrentPlayerConfig.AlertWorldTransfer,
                     ref player_config_set.CurrentPlayerConfig.IsChanged);
        DrawCheckbox(Language.ProximityAlert, player_config_set, pc => pc.AlertProximity,
                     ref player_config_set.CurrentPlayerConfig.AlertProximity,
                     ref player_config_set.CurrentPlayerConfig.IsChanged);
    }

    private static void DrawCheckbox(
        string key,
        PlayerConfigSet player_config_set,
        Func<PlayerConfig, ConfigValue<bool>> property_selector,
        ref ConfigValue<bool> config,
        ref bool is_changed)
    {
        var boolValue = PlayerConfigService.ExtractProperty(player_config_set, property_selector).PropertyValue;
        using var row = Helper.BeginSettingRow(key, $"###{key}_SettingRow");
        using var choice = BeginDefaultChoice(key, player_config_set, property_selector, ref config, ref is_changed);

        if (Helper.Toggle($"##{key}_Toggle", ref boolValue))
        {
            config.InheritOverride = ResolveInheritOverride(player_config_set, property_selector, boolValue);
            config.Value = boolValue;
            is_changed = true;
        }
    }

    private static void DrawTextConfig(
        string key,
        PlayerConfigSet player_config_set,
        Func<PlayerConfig, ConfigValue<string>> property_selector,
        ref ConfigValue<string> config,
        ref bool is_changed)
    {
        var stringValue = PlayerConfigService.ExtractProperty(player_config_set, property_selector).PropertyValue;
        using var row = Helper.BeginSettingRow(key, $"###{key}_SettingRow");
        using var choice = BeginDefaultChoice(key, player_config_set, property_selector, ref config, ref is_changed);

        ImGui.SetNextItemWidth(Helper.CalcScaledComboWidth(150f));
        if (ImGui.InputText($"###{key}_Text", ref stringValue, 150))
        {
            config.InheritOverride = ResolveInheritOverride(player_config_set, property_selector, stringValue);
            config.Value = stringValue;
            is_changed = true;
        }
    }

    private static void DrawColorPicker(
        string key,
        PlayerConfigSet player_config_set,
        Func<PlayerConfig, ConfigValue<uint>> property_selector,
        ref ConfigValue<uint> config,
        ref bool is_changed)
    {
        var colorId = PlayerConfigService.ExtractProperty(player_config_set, property_selector).PropertyValue;
        using var row = Helper.BeginSettingRow(key, $"###{key}_SettingRow");
        using var choice = BeginDefaultChoice(key, player_config_set, property_selector, ref config, ref is_changed);

        var color = Sheets.GetUiColorAsVector4(colorId);
        if (Helper.SimpleUiColorPicker(key, ref color, false))
        {
            var selectedColorId = Sheets.FindClosestUiColor(color).Id;
            config.InheritOverride = ResolveInheritOverride(player_config_set, property_selector, selectedColorId);
            config.Value = selectedColorId;
            is_changed = true;
        }
    }

    private static void DrawCombo<TEnum>(
        string key,
        PlayerConfigSet player_config_set,
        Func<PlayerConfig, ConfigValue<TEnum>> property_selector,
        ref ConfigValue<TEnum> config,
        ref bool is_changed) where TEnum : struct, Enum
    {
        var enumValue = PlayerConfigService.ExtractProperty(player_config_set, property_selector).PropertyValue;
        using var row = Helper.BeginSettingRow(key, $"###{key}_SettingRow");
        using var choice = BeginDefaultChoice(key, player_config_set, property_selector, ref config, ref is_changed);

        var enumNames = Enum.GetNames<TEnum>();
        var selectedIndex = Array.IndexOf(enumNames, enumValue.ToString());
        if (Helper.Combo($"###{key}_ValueCombo", ref selectedIndex, enumNames.Select(Utils.GetLoc), 150, false, false))
        {
            var selectedEnum = Enum.Parse<TEnum>(enumNames[selectedIndex]);
            config.InheritOverride = ResolveInheritOverride(player_config_set, property_selector, selectedEnum);
            config.Value = selectedEnum;
            is_changed = true;
        }
    }

    #endregion
}
