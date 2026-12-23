using System;

namespace HaveWeMet;

internal readonly record struct DutyLayerTarget(string Key, DutySettingsLayer? Layer, Func<DutySettingsLayer> Edit, TrackingSettings Inherited, ClearSettings InheritedClears, DutySettingsLayer? ParentLayer, string? ParentName, GroupSource GroupSource, bool CanShowClears, bool CanShowDeaths, bool CanUseClears, Action Restore, bool IsRoot = false)
{
    #region Drawing

    public void DrawToggle(string label, Func<DutySettingsLayer, bool?> field, Action<DutySettingsLayer, bool?> set_field, bool inherited, Action save)
    {
        var own = this.Layer == null ? null : field(this.Layer);
        var shownValue = own ?? inherited;
        var key = $"{this.Key}_{label}";
        using var rowScope = SettingRow.Begin(label, $"###{key}_Row");
        using var choice = this.BeginChoice(key, own == null, l => field(l), l => set_field(l, null), save);
        if (GlassControls.Toggle(ref shownValue, $"##{key}_Toggle"))
        {
            this.Change(l => set_field(l, shownValue), save);
        }
    }

    public IDisposable? BeginChoice(string key, bool is_inheriting, Func<DutySettingsLayer, object?> field, Action<DutySettingsLayer> reset, Action save)
    {
        if (this.IsRoot)
        {
            return null;
        }

        var choice = InheritChoice.Begin(key, is_inheriting, this.SourceLabel(field), out var resetClicked);
        if (resetClicked)
        {
            this.Change(reset, save);
        }

        return choice;
    }

    public void DrawRestore(Action save)
    {
        if (GlassControls.Button($"{Language.RestoreDefaultSettings}###{this.Key}_Restore"))
        {
            this.Restore();
            save();
        }
    }

    private string SourceLabel(Func<DutySettingsLayer, object?> field)
    {
        return InheritChoice.SourceLabel(this.ParentLayer != null && field(this.ParentLayer) != null ? this.ParentName : null);
    }

    #endregion

    #region Actions

    public void Change(Action<DutySettingsLayer> change, Action save)
    {
        change(this.Edit());
        save();
    }

    #endregion
}
