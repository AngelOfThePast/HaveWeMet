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
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Models.Structs;
using HaveWeMet.Resource;
using HaveWeMet.Windows.ViewModels;

namespace HaveWeMet.Windows.Components;

public static class PlayerConfigComponent
{
    private const string ListIconLabel = "Icon {0}";
    private const string ListIconHelp = "Shown before the player's name in the list.";
    private const int ListIconSourceWidth = 150;

    private static readonly string[] ListIconSourceNames = ["Empty", "Custom icon", "Most seen job", "Most seen duty type", "Recent job", "Recent duty type"];

    private static readonly TagIconPicker[] ListIconPickers = Enumerable.Range(0, PlayerConfig.ListIconSlotCount)
        .Select(index => new TagIconPicker($"##ListIconPicker{index}"))
        .ToArray();

    public static string[] InheritOrOverride { get; } =
    {
        InheritOverride.Inherit.ToString(),
        InheritOverride.Override.ToString(),
    };

    public static PlayerConfig DrawPlayerConfigTabs(PlayerView player, PillTabs tabs, PillTab? extraTab = null, Action? footer = null)
    {

        var playerConfigSet = new PlayerConfigSet
        {
            PlayerConfigType = PlayerConfigType.Player,
            CurrentPlayerConfig = player.PlayerConfig,
            CategoryPlayerConfigs = ServiceContext.CategoryService.GetSettingsConfigs(player.AssignedCategories.Select(category => category.Id)),
        };

        return DrawConfigTabs(playerConfigSet, tabs, extraTab, footer);
    }

    public static PlayerConfig DrawCategoryConfigTabs(PillTabs tabs, PlayerConfig workingConfig, Action? footer = null)
    {
        var playerConfigSet = new PlayerConfigSet
        {
            PlayerConfigType = PlayerConfigType.Category,
            CurrentPlayerConfig = workingConfig,
        };

        return DrawConfigTabs(playerConfigSet, tabs, null, footer);
    }

    public static PlayerConfig DrawDefaultConfigTabs(PillTabs tabs, PlayerConfig workingConfig, Action? footer = null)
    {
        var playerConfigSet = new PlayerConfigSet
        {
            PlayerConfigType = PlayerConfigType.Default,
            CurrentPlayerConfig = workingConfig,
        };

        return DrawConfigTabs(playerConfigSet, tabs, null, footer);
    }

    private static PlayerConfig DrawConfigTabs(PlayerConfigSet playerConfigSet, PillTabs tabs, PillTab? extraTab = null, Action? footer = null)
    {
        var pills = new List<PillTab>
        {
            new(Language.Display, () => DrawTabContent("Display", () => DrawDisplayTab(playerConfigSet), footer)),
            new(Language.Nameplate, () => DrawTabContent("Nameplate", () => DrawNameplateTab(playerConfigSet), footer)),
            new(Language.Alerts, () => DrawTabContent("Alerts", () => DrawAlertsTab(playerConfigSet), footer)),
        };
        if (extraTab is { } extra)
            pills.Add(new PillTab(extra.Label, () => DrawTabContent(extra.Label, extra.Content, footer)));

        tabs.Draw(pills);

        return playerConfigSet.CurrentPlayerConfig;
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
                content();
        }

        footer();
    }

    private static InheritOverride ResolveInheritOverride<T>(PlayerConfigSet playerConfigSet, Func<PlayerConfig, ConfigValue<T>> propertySelector, object? newValue)
    {
        switch (playerConfigSet.PlayerConfigType)
        {
            case PlayerConfigType.Default:
                return InheritOverride.None;
            default:
                return Equals(PlayerConfigService.GetInheritedValue(playerConfigSet, propertySelector), newValue) ? InheritOverride.Inherit : InheritOverride.Override;
        }
    }

    private static void DrawDisplayTab(PlayerConfigSet playerConfigSet)
    {
        ImGuiHelpers.ScaledDummy(2f);

        DrawColorPicker(Language.NameColor, playerConfigSet, pc => pc.PlayerListNameColor,
                        ref playerConfigSet.CurrentPlayerConfig.PlayerListNameColor,
                        ref playerConfigSet.CurrentPlayerConfig.IsChanged);

        for (var index = 0; index < PlayerConfig.ListIconSlotCount; index++)
            DrawListIconSlot(playerConfigSet, index);
    }

    private static void DrawListIconSlot(PlayerConfigSet playerConfigSet, int index)
    {
        var slot = PlayerConfigService.ExtractProperty(playerConfigSet, config => config.ListIcons[index]).PropertyValue;
        using var row = Helper.BeginSettingRow(string.Format(ListIconLabel, index + 1), $"###ListIcon{index}_SettingRow", ListIconHelp);

        var sourceIndex = (int)slot.Source;
        if (Helper.Combo($"###ListIcon{index}_Source", ref sourceIndex, ListIconSourceNames, ListIconSourceWidth, false, false))
            SetListIconSlot(playerConfigSet, index, WithSource(slot, (ListIconSource)sourceIndex));

        if (slot.Source != ListIconSource.Custom)
            return;

        ImGui.SameLine();
        var picker = ListIconPickers[index];
        if (TagIconPicker.DrawButton($"##ListIcon{index}_Button", slot.CustomIcon))
            picker.Open();

        if (picker.Draw() is { } choice)
            SetListIconSlot(playerConfigSet, index, slot with { CustomIcon = choice });
    }

    private static ListIconSlot WithSource(ListIconSlot slot, ListIconSource source) =>
        source == ListIconSource.Custom ? slot with { Source = source } : new ListIconSlot(source);

    private static void SetListIconSlot(PlayerConfigSet playerConfigSet, int index, ListIconSlot slot)
    {
        var config = playerConfigSet.CurrentPlayerConfig;
        config.ListIcons[index].InheritOverride = ResolveInheritOverride(playerConfigSet, pc => pc.ListIcons[index], slot);
        config.ListIcons[index].Value = slot;
        config.IsChanged = true;
    }

    private static void DrawNameplateTab(PlayerConfigSet playerConfigSet)
    {
        ImGuiHelpers.ScaledDummy(1f);

        Helper.TextColored(ImGuiColors.DalamudViolet, Language.NameplateColors);
        DrawCheckbox(Language.NameplateUseColor, playerConfigSet, pc => pc.NameplateUseColor,
                     ref playerConfigSet.CurrentPlayerConfig.NameplateUseColor,
                     ref playerConfigSet.CurrentPlayerConfig.IsChanged);
        DrawCheckbox(Language.NameplateUseColorIfDead, playerConfigSet, pc => pc.NameplateUseColorIfDead,
                     ref playerConfigSet.CurrentPlayerConfig.NameplateUseColorIfDead,
                     ref playerConfigSet.CurrentPlayerConfig.IsChanged);

        if (playerConfigSet.CurrentPlayerConfig.NameplateUseColor.Value)
        {
            DrawColorPicker(Language.NameplateColor, playerConfigSet, pc => pc.NameplateColor,
                            ref playerConfigSet.CurrentPlayerConfig.NameplateColor,
                            ref playerConfigSet.CurrentPlayerConfig.IsChanged);
        }

        ImGuiHelpers.ScaledDummy(3f);

        Helper.TextColored(ImGuiColors.DalamudViolet, Language.NameplateTitle);
        DrawCombo(Language.NameplateTitle, playerConfigSet, pc => pc.NameplateTitleType,
                  ref playerConfigSet.CurrentPlayerConfig.NameplateTitleType,
                  ref playerConfigSet.CurrentPlayerConfig.IsChanged, true);
        if (playerConfigSet.CurrentPlayerConfig.NameplateTitleType.Value == NameplateTitleType.CustomTitle)
        {
            DrawTextConfig(Language.CustomTitle, playerConfigSet, pc => pc.NameplateCustomTitle,
                           ref playerConfigSet.CurrentPlayerConfig.NameplateCustomTitle,
                           ref playerConfigSet.CurrentPlayerConfig.IsChanged);
        }

        ImGuiHelpers.ScaledDummy(3f);

        Helper.TextColored(ImGuiColors.DalamudViolet, Language.NameplateConditions);
        DrawCheckbox(Language.ShowInOverworld, playerConfigSet, pc => pc.NameplateShowInOverworld,
                     ref playerConfigSet.CurrentPlayerConfig.NameplateShowInOverworld,
                     ref playerConfigSet.CurrentPlayerConfig.IsChanged);
        DrawCheckbox(Language.ShowInContent, playerConfigSet, pc => pc.NameplateShowInContent,
                     ref playerConfigSet.CurrentPlayerConfig.NameplateShowInContent,
                     ref playerConfigSet.CurrentPlayerConfig.IsChanged);
        DrawCheckbox(Language.ShowInHighEndContent, playerConfigSet, pc => pc.NameplateShowInHighEndContent,
                     ref playerConfigSet.CurrentPlayerConfig.NameplateShowInHighEndContent,
                     ref playerConfigSet.CurrentPlayerConfig.IsChanged);

        ImGuiHelpers.ScaledDummy(3f);
    }

    private static void DrawAlertsTab(PlayerConfigSet playerConfigSet)
    {
        ImGuiHelpers.ScaledDummy(2f);

        DrawCheckbox(Language.NameChangeAlert, playerConfigSet, pc => pc.AlertNameChange,
                     ref playerConfigSet.CurrentPlayerConfig.AlertNameChange,
                     ref playerConfigSet.CurrentPlayerConfig.IsChanged);
        DrawCheckbox(Language.WorldTransferAlert, playerConfigSet, pc => pc.AlertWorldTransfer,
                     ref playerConfigSet.CurrentPlayerConfig.AlertWorldTransfer,
                     ref playerConfigSet.CurrentPlayerConfig.IsChanged);
        DrawCheckbox(Language.ProximityAlert, playerConfigSet, pc => pc.AlertProximity,
                     ref playerConfigSet.CurrentPlayerConfig.AlertProximity,
                     ref playerConfigSet.CurrentPlayerConfig.IsChanged);
    }

    private static void DrawCheckbox<T>(
        string key,
        PlayerConfigSet playerConfigSet,
        Func<PlayerConfig, ConfigValue<T>> propertySelector,
        ref ConfigValue<bool> config,
        ref bool isChanged)
    {
        var extractedProperty = PlayerConfigService.ExtractProperty(playerConfigSet, propertySelector);
        if (extractedProperty.PropertyValue is not bool boolValue)
            return;

        using var row = Helper.BeginSettingRow(key, $"###{key}_SettingRow");

        if (Helper.Toggle($"##{key}_Toggle", ref boolValue))
        {
            config.InheritOverride = ResolveInheritOverride(playerConfigSet, propertySelector, boolValue);
            config.Value = boolValue;
            isChanged = true;
        }
    }

    private static void DrawTextConfig<T>(
        string key,
        PlayerConfigSet playerConfigSet,
        Func<PlayerConfig, ConfigValue<T>> propertySelector,
        ref ConfigValue<string> config,
        ref bool isChanged)
    {
        var extractedProperty = PlayerConfigService.ExtractProperty(playerConfigSet, propertySelector);
        if (extractedProperty.PropertyValue is not string stringValue)
            return;

        using var row = Helper.BeginSettingRow(key, $"###{key}_SettingRow");

        ImGui.SetNextItemWidth(Helper.CalcScaledComboWidth(150f));
        if (ImGui.InputText($"###{key}_Text", ref stringValue, 150))
        {
            config.InheritOverride = ResolveInheritOverride(playerConfigSet, propertySelector, stringValue);
            config.Value = stringValue;
            isChanged = true;
        }
    }

    private static void DrawColorPicker<T>(
        string key,
        PlayerConfigSet playerConfigSet,
        Func<PlayerConfig, ConfigValue<T>> propertySelector,
        ref ConfigValue<uint> config,
        ref bool isChanged)
    {
        var extractedProperty = PlayerConfigService.ExtractProperty(playerConfigSet, propertySelector);
        if (extractedProperty.PropertyValue is not uint uintValue)
            return;

        using var row = Helper.BeginSettingRow(key, $"###{key}_SettingRow");

        var color = Sheets.GetUiColorAsVector4(uintValue);
        if (Helper.SimpleUiColorPicker(key, uintValue, ref color, false))
        {
            var selectedColorId = Sheets.FindClosestUiColor(color).Id;
            config.InheritOverride = ResolveInheritOverride(playerConfigSet, propertySelector, selectedColorId);
            config.Value = selectedColorId;
            isChanged = true;
        }
    }

    private static void DrawCombo<TEnum>(
        string key,
        PlayerConfigSet playerConfigSet,
        Func<PlayerConfig, ConfigValue<TEnum>> propertySelector,
        ref ConfigValue<TEnum> config,
        ref bool isChanged,
        bool isAvailableForDefault) where TEnum : Enum
    {
        var extractedProperty = PlayerConfigService.ExtractProperty(playerConfigSet, propertySelector);
        object displayValue = config.InheritOverride == InheritOverride.Inherit ? extractedProperty.PropertyValue : config.Value;
        if (!isAvailableForDefault && extractedProperty.PlayerConfigType == PlayerConfigType.Default)
            extractedProperty.PlayerConfigType = PlayerConfigType.Category;

        if (displayValue is not TEnum enumValue)
        {
            Plugin.PluginLog.Error($"Failed to cast {displayValue} to {typeof(TEnum)}");
            return;
        }

        using var row = Helper.BeginSettingRow(key, $"###{key}_SettingRow");

        var enumNames = Enum.GetNames(typeof(TEnum));
        var selectedIndex = Array.IndexOf(enumNames, enumValue.ToString());

        if (Helper.Combo($"###{key}_ValueCombo", ref selectedIndex, enumNames, 150, false, false))
        {
            var selectedEnum = (TEnum)Enum.Parse(typeof(TEnum), enumNames[selectedIndex]);
            config.Value = selectedEnum;
            isChanged = true;
            config.InheritOverride = ResolveInheritOverride(playerConfigSet, propertySelector, selectedEnum);
        }
    }
}
