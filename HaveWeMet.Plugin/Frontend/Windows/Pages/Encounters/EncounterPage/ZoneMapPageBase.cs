using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace HaveWeMet;

public abstract class ZoneMapPageBase : EncounterPageBase
{
    #region Fields

    protected const string MapId = "###EncounterPageHuntMap";
    private const string ZonePickerKey = "HuntMapZone";
    private const int ZonePickerWidth = 220;
    private int ZoneIndex;

    #endregion

    #region Properties

    protected ZoneVisitMap Map { get; } = new();
    protected List<uint> Zones { get; set; } = [];

    protected abstract string PreviousLabel { get; }
    protected abstract string NextLabel { get; }

    #endregion

    #region Constructors

    protected ZoneMapPageBase(IMainPresenter presenter, EncounterPlayers players) : base(presenter, players) { }

    #endregion

    #region Drawing

    private void DrawMapTab()
    {
        if (this.Zones.Count > 1)
        {
            this.DrawZonePicker();
        }

        this.DrawZone(this.ShownZone());
    }

    protected abstract void DrawZone(uint territory_id);

    private void DrawZonePicker()
    {
        var start = ImGui.GetCursorPosX();
        var available = ScrollCanvas.VisibleWidth() - start;
        if (GlassControls.Button(this.PreviousLabel))
        {
            this.StepZone(-1);
        }

        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var previousEnd = start + ImGui.GetItemRectSize().X + spacing;
        var buttonPadding = ImGui.GetItemRectSize().X - ImGui.CalcTextSize(this.PreviousLabel).X;
        var pickerWidth = ZonePickerWidth * ImGuiHelpers.GlobalScale;
        var pickerStart = Math.Max(start + ((available - pickerWidth) / 2f), previousEnd);
        ImGui.SameLine(pickerStart);
        if (Dropdown.Draw(ZonePickerKey, ref this.ZoneIndex, this.Zones.Select(ZoneName), ZonePickerWidth))
        {
            this.ShowZone();
        }

        var nextWidth = ImGui.CalcTextSize(this.NextLabel).X + buttonPadding;
        ImGui.SameLine(Math.Max(start + available - nextWidth, pickerStart + pickerWidth + spacing));
        if (GlassControls.Button(this.NextLabel))
        {
            this.StepZone(1);
        }
    }

    protected static void DrawCenteredTable<T>(List<RowTable.RowColumn<T>> columns, List<T> table_items)
    {
        var layout = RowTable.LayOut(columns, table_items);
        var start = ImGui.GetCursorPosX();
        var tableWidth = layout.EndX - (RowTable.RowColumnGap * ImGuiHelpers.GlobalScale);
        var left = start + Math.Max(0f, (ScrollCanvas.VisibleWidth() - start - tableWidth) / 2f);
        ImGui.SetCursorPosX(left);
        RowTable.DrawHeadings(layout);
        foreach (var tableItem in table_items)
        {
            ImGui.SetCursorPosX(left);
            ImGui.Dummy(Vector2.Zero);
            ImGui.SameLine();
            RowTable.DrawCells(layout, tableItem, left);
        }
    }

    protected override void DrawSummary()
    {
        PanelText.LabelValue(Language.Date, EncounterFormat.LocalTime(this.OpenedEncounter.Created));
        PanelText.LabelValue(Language.TimeAgo, this.OpenedEncounter.Created.ToTimeAgo());
        PanelText.LabelValue(Language.Duration, EncounterFormat.Duration(this.OpenedEncounter.Created, this.OpenedEncounter.Ended));
        this.DrawYourCharacter();
        DefaultTagLabel.YourJobs(this.OpenedEncounter.YourJobIds, this.OpenedEncounter.YourJobPairs);
        this.DrawCounts();
    }

    protected abstract void DrawCounts();

    protected static void DrawCountIfAny(string label, int count)
    {
        if (count > 0)
        {
            PanelText.LabelValue(label, count.ToString(CultureInfo.CurrentCulture));
        }
    }

    #endregion

    #region Actions

    private void StepZone(int step)
    {
        this.ZoneIndex = (this.ZoneIndex + step + this.Zones.Count) % this.Zones.Count;
        this.ShowZone();
    }

    protected void ShowFirstZone()
    {
        this.ZoneIndex = 0;
        this.ShowZone();
    }

    private void ShowZone()
    {
        this.Map.Reset();
        if (this.Zones.Count > 0)
        {
            this.FocusOnZone(this.ShownZone());
        }
    }

    protected virtual void FocusOnZone(uint territory_id) { }

    #endregion

    #region Loading

    public override List<TabOption> Tabs()
    {
        return this.Zones.Count > 0 ? [new TabOption(Language.MapInfo, this.DrawMapTab)] : [];
    }

    private uint ShownZone()
    {
        return this.Zones[Math.Clamp(this.ZoneIndex, 0, this.Zones.Count - 1)];
    }

    protected static string ZoneName(uint territory_id) => ZoneVisitNames.Name(territory_id, null);

    #endregion
}
