using System;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows.Config.Components;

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

    public IDisposable? BeginChoice(string key, bool isInheriting, Func<DutySettingsLayer, object?> field, Action<DutySettingsLayer> reset, Action save)
    {
        if (IsRoot)
        {
            return null;
        }

        var choice = InheritChoice.Begin(key, isInheriting, SourceLabel(field), out var resetClicked);
        if (resetClicked)
        {
            Change(reset, save);
        }

        return choice;
    }

    public void DrawToggle(string label, Func<DutySettingsLayer, bool?> field, Action<DutySettingsLayer, bool?> setField, bool inherited, Action save)
    {
        var own = Layer == null ? null : field(Layer);
        var value = own ?? inherited;
        var key = $"{Key}_{label}";
        using var row = Helper.BeginSettingRow(label, $"###{key}_Row");
        using var choice = BeginChoice(key, own == null, layer => field(layer), layer => setField(layer, null), save);
        if (Helper.Toggle($"##{key}_Toggle", ref value))
        {
            Change(layer => setField(layer, value), save);
        }
    }

    public void DrawRestore(Action save)
    {
        if (!GlassControls.Button($"{RestoreLabel}###{Key}_Restore"))
        {
            return;
        }

        Restore();
        save();
    }

    public void Change(Action<DutySettingsLayer> change, Action save)
    {
        change(Edit());
        save();
    }

    private string SourceLabel(Func<DutySettingsLayer, object?> field) =>
        InheritChoice.SourceLabel(ParentLayer != null && field(ParentLayer) != null ? ParentName : null);

    #endregion
}
