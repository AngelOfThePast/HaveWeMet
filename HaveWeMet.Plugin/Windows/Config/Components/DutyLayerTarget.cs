using System;

namespace HaveWeMet;

internal readonly record struct DutyLayerTarget(
    string Key,
    DutySettingsLayer? Layer,
    Func<DutySettingsLayer> Edit,
    TrackingSettings Inherited,
    ClearSettings InheritedClears,
    DutySettingsLayer? ParentLayer,
    string? ParentName,
    GroupSource GroupSource,
    bool CanShowClears,
    bool CanShowDeaths,
    bool CanUseClears,
    Action Restore,
    bool IsRoot = false)
{
    #region Fields

    private const string RestoreLabel = "Restore Default Settings";

    #endregion

    #region Methods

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

    public void DrawToggle(string label, Func<DutySettingsLayer, bool?> field, Action<DutySettingsLayer, bool?> set_field, bool inherited, Action save)
    {
        var own = this.Layer == null ? null : field(this.Layer);
        var value = own ?? inherited;
        var key = $"{this.Key}_{label}";
        using var row = Helper.BeginSettingRow(label, $"###{key}_Row");
        using var choice = this.BeginChoice(key, own == null, layer => field(layer), layer => set_field(layer, null), save);
        if (Helper.Toggle($"##{key}_Toggle", ref value))
        {
            this.Change(layer => set_field(layer, value), save);
        }
    }

    public void DrawRestore(Action save)
    {
        if (!GlassControls.Button($"{RestoreLabel}###{this.Key}_Restore"))
        {
            return;
        }

        this.Restore();
        save();
    }

    public void Change(Action<DutySettingsLayer> change, Action save)
    {
        change(this.Edit());
        save();
    }

    private string SourceLabel(Func<DutySettingsLayer, object?> field)
    {
        return InheritChoice.SourceLabel(this.ParentLayer != null &&
                                         field(this.ParentLayer) != null ? this.ParentName : null);
    }

    #endregion
}
