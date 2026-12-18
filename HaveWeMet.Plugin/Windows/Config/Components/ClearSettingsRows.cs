using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

internal class ClearSettingsRows
{
    #region Fields

    private readonly TagIconPicker DutyIconPicker;
    private readonly TagIconPicker[] PlayerIconPickers;

    #endregion

    #region Constructors

    public ClearSettingsRows(string id)
    {
        this.DutyIconPicker = new($"##{id}_ClearedDutyIconPicker");
        this.PlayerIconPickers = Enumerable.Range(0, PlayerConfig.ListIconSlotCount)
                                           .Select(s => new TagIconPicker($"##{id}_ClearedPlayerIconPicker{s}"))
                                           .ToArray();
    }

    #endregion

    #region Methods

    public void Draw(DutyLayerTarget target, IReadOnlyList<Helper.CheckOption> group_options, Action save)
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
            IdListCell(target, SettingHelp.ClearedGroups, group_options, layer => layer.ClearedCategoryIds, (layer, ids) => layer.ClearedCategoryIds = ids, target.InheritedClears.GroupIds, save),
            IdListCell(target, SettingHelp.ClearedTags, TagOptions(), layer => layer.ClearedTagIds, (layer, ids) => layer.ClearedTagIds = ids, target.InheritedClears.TagIds, save));
        Helper.PairedRow("ClearedDuty",
            ColorCell(target, SettingHelp.ClearedDutyColor, ClearedMark.ColorOf(clears.DutyColorId), layer => layer.ClearedDutyColorId, (layer, colorId) => layer.ClearedDutyColorId = colorId, save),
            this.DutyIconCell(target, clears, save));
        Helper.PairedRow("ClearedPlayer",
            ColorCell(target, SettingHelp.ClearedPlayerColor, Sheets.GetUiColorAsVector4(clears.PlayerColorId), layer => layer.ClearedPlayerColorId, (layer, colorId) => layer.ClearedPlayerColorId = colorId, save),
            this.PlayerIconsCell(target, clears, save));
    }

    private static List<Helper.CheckOption> TagOptions()
    {
        return PlayerAssignMenus.CustomTags()
            .Select(t => new Helper.CheckOption(t.Id, t.Name, new TagIconChoice(t.IconType, t.IconId)))
            .ToList();
    }

    private static Helper.PairCell IdListCell(DutyLayerTarget target, string label, IReadOnlyList<Helper.CheckOption> options, Func<DutySettingsLayer, List<int>?> field, Action<DutySettingsLayer, List<int>?> set_field, IReadOnlyList<int> inherited, Action save)
    {
        return new(label, () =>
        {
            var own = target.Layer == null ? null : field(target.Layer);
            var ids = (own ?? inherited).ToList();
            using var choice = target.BeginChoice(label, own == null, layer => field(layer), layer => set_field(layer, null), save);
            if (Helper.CheckComboField(label, options, ids))
            {
                target.Change(layer => set_field(layer, ids), save);
            }
        });
    }

    private static Helper.PairCell ColorCell(DutyLayerTarget target, string label, Vector4 color, Func<DutySettingsLayer, uint?> field, Action<DutySettingsLayer, uint?> set_field, Action save)
    {
        return new(label, () =>
        {
            using var choice = target.BeginChoice(label, target.Layer == null ||
                                                         field(target.Layer) == null, layer => field(layer), layer => set_field(layer, null), save);
            var chosen = color;
            if (!Helper.SimpleUiColorPicker(label, ref chosen, false))
            {
                return;
            }

            var chosenId = Sheets.FindClosestUiColor(chosen).Id;
            target.Change(layer => set_field(layer, chosenId), save);
        });
    }

    private Helper.PairCell DutyIconCell(DutyLayerTarget target, ClearSettings clears, Action save)
    {
        return new(SettingHelp.ClearedDutyIcon, () =>
        {
            using var choice = target.BeginChoice(SettingHelp.ClearedDutyIcon, target.Layer?.ClearedDutyIcon == null, layer => layer.ClearedDutyIcon, layer => layer.ClearedDutyIcon = null, save);
            if (TagIconPicker.DrawButton("##ClearedDutyIcon", clears.DutyIcon, ImGui.GetColorU32(ClearedMark.ColorOf(clears.DutyColorId))))
            {
                this.DutyIconPicker.Open();
            }

            if (this.DutyIconPicker.Draw() is { } icon)
            {
                target.Change(layer => layer.ClearedDutyIcon = icon, save);
            }
        });
    }

    private Helper.PairCell PlayerIconsCell(DutyLayerTarget target, ClearSettings clears, Action save)
    {
        return new(SettingHelp.ClearedPlayerIcons, () =>
        {
            using var choice = target.BeginChoice(SettingHelp.ClearedPlayerIcons, target.Layer?.ClearedPlayerIcons == null, layer => layer.ClearedPlayerIcons, layer => layer.ClearedPlayerIcons = null, save);
            for (var slot = 0; slot < PlayerConfig.ListIconSlotCount; slot++)
            {
                if (slot > 0)
                {
                    ImGui.SameLine();
                }

                this.DrawPlayerIcon(target, clears, slot, save);
            }
        });
    }

    private void DrawPlayerIcon(DutyLayerTarget target, ClearSettings clears, int slot, Action save)
    {
        if (TagIconPicker.DrawButton($"##ClearedPlayerIcon{slot}", clears.PlayerIcons[slot]))
        {
            this.PlayerIconPickers[slot].Open();
        }

        if (this.PlayerIconPickers[slot].Draw() is { } icon)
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
