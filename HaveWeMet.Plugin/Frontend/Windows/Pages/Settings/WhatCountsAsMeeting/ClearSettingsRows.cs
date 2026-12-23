using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

internal class ClearSettingsRows
{
    #region Properties

    private TagIconPicker DutyIconPicker { get; }
    private TagIconPicker[] PlayerIconPickers { get; }

    #endregion

    #region Constructors

    public ClearSettingsRows(string control_id)
    {
        this.DutyIconPicker = new($"##{control_id}_ClearedDutyIconPicker");
        this.PlayerIconPickers = Enumerable.Range(0, PlayerConfig.ListIconSlotCount)
                                           .Select(s => new TagIconPicker($"##{control_id}_ClearedPlayerIconPicker{s}"))
                                           .ToArray();
    }

    #endregion

    #region Drawing

    public void Draw(DutyLayerTarget target, IReadOnlyList<DropdownOption> group_options, Action save)
    {
        if (!target.CanUseClears)
        {
            return;
        }

        using var idScope = ImRaii.PushId(target.Key);
        target.DrawToggle(Language.UseClearSettings, l => l.UseClearSettings, (l, v) => l.UseClearSettings = v, target.InheritedClears.Use, save);
        var clears = target.InheritedClears.With(target.Layer);
        if (!clears.Use)
        {
            return;
        }

        SettingControls.PairedRow("ClearedAssignments",
            IdListCell(target, Language.ClearedGroups, group_options, l => l.ClearedCategoryIds, (l, i) => l.ClearedCategoryIds = i, target.InheritedClears.GroupIds, save),
            IdListCell(target, Language.ClearedTags, TagOptions(), l => l.ClearedTagIds, (l, i) => l.ClearedTagIds = i, target.InheritedClears.TagIds, save));
        SettingControls.PairedRow("ClearedDuty",
            ColorCell(target, Language.ClearedDutyColor, ClearedMark.ColorOf(clears.DutyColorId), l => l.ClearedDutyColorId, (l, c) => l.ClearedDutyColorId = c, save),
            this.DutyIconCell(target, clears, save));
        SettingControls.PairedRow("ClearedPlayer",
            ColorCell(target, Language.ClearedPlayerColor, Sheets.GetUiColorAsVector4(clears.PlayerColorId), l => l.ClearedPlayerColorId, (l, c) => l.ClearedPlayerColorId = c, save),
            this.PlayerIconsCell(target, clears, save));
    }

    private static List<DropdownOption> TagOptions()
    {
        return PlayerAssignMenus.CustomTags()
                                .Select(t => new DropdownOption(t.Id, t.Name, new TagIconChoice(t.IconType, t.IconId)))
                                .ToList();
    }

    private static SettingPairHalf IdListCell(DutyLayerTarget target, string label, IReadOnlyList<DropdownOption> options, Func<DutySettingsLayer, List<int>?> field, Action<DutySettingsLayer, List<int>?> set_field, IReadOnlyList<int> inherited, Action save)
    {
        return new(label, () =>
        {
            var own = target.Layer == null ? null : field(target.Layer);
            var ids = (own ?? inherited).ToList();
            using var choice = target.BeginChoice(label, own == null, l => field(l), l => set_field(l, null), save);
            if (Dropdown.DrawChecks(label, options, ids))
            {
                target.Change(l => set_field(l, ids), save);
            }
        });
    }

    private static SettingPairHalf ColorCell(DutyLayerTarget target, string label, Vector4 color, Func<DutySettingsLayer, uint?> field, Action<DutySettingsLayer, uint?> set_field, Action save)
    {
        return new(label, () =>
        {
            using var choice = target.BeginChoice(label, target.Layer == null || field(target.Layer) == null, l => field(l), l => set_field(l, null), save);
            var chosen = color;
            if (ColorPicker.DrawButton(label, ref chosen))
            {
                var chosenId = Sheets.FindClosestTextColor(chosen).Id;
                target.Change(l => set_field(l, chosenId), save);
            }
        });
    }

    private SettingPairHalf DutyIconCell(DutyLayerTarget target, ClearSettings clears, Action save)
    {
        return new(Language.ClearedDutyIcon, () =>
        {
            using var choice = target.BeginChoice(Language.ClearedDutyIcon, target.Layer?.ClearedDutyIcon == null, l => l.ClearedDutyIcon, l => l.ClearedDutyIcon = null, save);
            if (TagIconPicker.DrawButton("##ClearedDutyIcon", clears.DutyIcon, ImGui.GetColorU32(ClearedMark.ColorOf(clears.DutyColorId))))
            {
                this.DutyIconPicker.Open();
            }

            var pickedIcon = this.DutyIconPicker.Draw();
            if (pickedIcon != null)
            {
                target.Change(l => l.ClearedDutyIcon = pickedIcon, save);
            }
        });
    }

    private SettingPairHalf PlayerIconsCell(DutyLayerTarget target, ClearSettings clears, Action save)
    {
        return new(Language.ClearedPlayerIcons, () =>
        {
            using var choice = target.BeginChoice(Language.ClearedPlayerIcons, target.Layer?.ClearedPlayerIcons == null, l => l.ClearedPlayerIcons, l => l.ClearedPlayerIcons = null, save);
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

        var pickedIcon = this.PlayerIconPickers[slot].Draw();
        if (pickedIcon != null)
        {
            target.Change(l => SetIcon(l, slot, pickedIcon.Value), save);
        }
    }

    #endregion

    #region Actions

    private static void SetIcon(DutySettingsLayer layer, int slot, TagIconChoice icon)
    {
        layer.ClearedPlayerIcons ??= new TagIconChoice?[PlayerConfig.ListIconSlotCount];
        layer.ClearedPlayerIcons[slot] = icon;
    }

    #endregion
}
