using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows.Config.Components;

internal class ClearSettingsRows(string id)
{
    #region Fields

    private readonly TagIconPicker DutyIconPicker = new($"##{id}_ClearedDutyIconPicker");
    private readonly TagIconPicker[] PlayerIconPickers = Enumerable.Range(0, PlayerConfig.ListIconSlotCount)
        .Select(slot => new TagIconPicker($"##{id}_ClearedPlayerIconPicker{slot}"))
        .ToArray();

    #endregion

    #region Methods

    public void Draw(DutyLayerTarget target, IReadOnlyList<Helper.CheckOption> groupOptions, Action save)
    {
        if (!target.CanUseClears)
        {
            return;
        }

        using var idScope = ImRaii.PushId(target.Key);
        target.DrawToggle(SettingHelp.UseClearSettings, layer => layer.UseClearSettings, (layer, value) => layer.UseClearSettings = value, target.InheritedClears.Use, save);
        var clears = target.InheritedClears.With(target.Layer);
        if (!clears.Use)
        {
            return;
        }

        Helper.PairedRow("ClearedAssignments",
            IdListCell(target, SettingHelp.ClearedGroups, groupOptions, layer => layer.ClearedCategoryIds, (layer, ids) => layer.ClearedCategoryIds = ids, target.InheritedClears.GroupIds, save),
            IdListCell(target, SettingHelp.ClearedTags, TagOptions(), layer => layer.ClearedTagIds, (layer, ids) => layer.ClearedTagIds = ids, target.InheritedClears.TagIds, save));
        Helper.PairedRow("ClearedDuty",
            ColorCell(target, SettingHelp.ClearedDutyColor, ClearedMark.ColorOf(clears.DutyColorId), layer => layer.ClearedDutyColorId, (layer, colorId) => layer.ClearedDutyColorId = colorId, save),
            DutyIconCell(target, clears, save));
        Helper.PairedRow("ClearedPlayer",
            ColorCell(target, SettingHelp.ClearedPlayerColor, Sheets.GetUiColorAsVector4(clears.PlayerColorId), layer => layer.ClearedPlayerColorId, (layer, colorId) => layer.ClearedPlayerColorId = colorId, save),
            PlayerIconsCell(target, clears, save));
    }

    private static List<Helper.CheckOption> TagOptions() =>
        PlayerAssignMenus.CustomTags()
            .Select(tag => new Helper.CheckOption(tag.Id, tag.Name, new TagIconChoice(tag.IconType, tag.IconId)))
            .ToList();

    private static Helper.PairCell IdListCell(DutyLayerTarget target, string label, IReadOnlyList<Helper.CheckOption> options, Func<DutySettingsLayer, List<int>?> field, Action<DutySettingsLayer, List<int>?> setField, IReadOnlyList<int> inherited, Action save) =>
        new(label, () =>
        {
            var own = target.Layer == null ? null : field(target.Layer);
            var ids = (own ?? inherited).ToList();
            using var choice = target.BeginChoice(label, own == null, layer => field(layer), layer => setField(layer, null), save);
            if (Helper.CheckComboField(label, options, ids))
            {
                target.Change(layer => setField(layer, ids), save);
            }
        });

    private static Helper.PairCell ColorCell(DutyLayerTarget target, string label, Vector4 color, Func<DutySettingsLayer, uint?> field, Action<DutySettingsLayer, uint?> setField, Action save) =>
        new(label, () =>
        {
            using var choice = target.BeginChoice(label, target.Layer == null || field(target.Layer) == null, layer => field(layer), layer => setField(layer, null), save);
            var chosen = color;
            if (!Helper.SimpleUiColorPicker(label, ref chosen, false))
            {
                return;
            }

            var chosenId = Sheets.FindClosestUiColor(chosen).Id;
            target.Change(layer => setField(layer, chosenId), save);
        });

    private Helper.PairCell DutyIconCell(DutyLayerTarget target, ClearSettings clears, Action save) =>
        new(SettingHelp.ClearedDutyIcon, () =>
        {
            using var choice = target.BeginChoice(SettingHelp.ClearedDutyIcon, target.Layer?.ClearedDutyIcon == null, layer => layer.ClearedDutyIcon, layer => layer.ClearedDutyIcon = null, save);
            if (TagIconPicker.DrawButton("##ClearedDutyIcon", clears.DutyIcon, ImGui.GetColorU32(ClearedMark.ColorOf(clears.DutyColorId))))
            {
                DutyIconPicker.Open();
            }

            if (DutyIconPicker.Draw() is { } icon)
            {
                target.Change(layer => layer.ClearedDutyIcon = icon, save);
            }
        });

    private Helper.PairCell PlayerIconsCell(DutyLayerTarget target, ClearSettings clears, Action save) =>
        new(SettingHelp.ClearedPlayerIcons, () =>
        {
            using var choice = target.BeginChoice(SettingHelp.ClearedPlayerIcons, target.Layer?.ClearedPlayerIcons == null, layer => layer.ClearedPlayerIcons, layer => layer.ClearedPlayerIcons = null, save);
            for (var slot = 0; slot < PlayerConfig.ListIconSlotCount; slot++)
            {
                if (slot > 0)
                {
                    ImGui.SameLine();
                }

                DrawPlayerIcon(target, clears, slot, save);
            }
        });

    private void DrawPlayerIcon(DutyLayerTarget target, ClearSettings clears, int slot, Action save)
    {
        if (TagIconPicker.DrawButton($"##ClearedPlayerIcon{slot}", clears.PlayerIcons[slot]))
        {
            PlayerIconPickers[slot].Open();
        }

        if (PlayerIconPickers[slot].Draw() is { } icon)
        {
            target.Change(layer => SetIcon(layer, slot, icon), save);
        }
    }

    private static void SetIcon(DutySettingsLayer layer, int slot, TagIconChoice icon)
    {
        layer.ClearedPlayerIcons ??= new TagIconChoice?[PlayerConfig.ListIconSlotCount];
        layer.ClearedPlayerIcons[slot] = icon;
    }

    #endregion
}
