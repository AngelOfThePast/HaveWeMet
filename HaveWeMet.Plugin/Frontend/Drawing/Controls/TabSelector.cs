using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using System.Collections.Generic;
using System;
using Dalamud.Interface.Utility;
using System.Linq;

namespace HaveWeMet;

public class TabSelector
{
    #region Fields

    private const float SpacingBelow = 4f;
    private const float SegmentPadding = 32f;

    #endregion

    #region Properties

    private string ControlId { get; }
    private int SelectedIndex { get; set; }
    public int CurrentIndex { get; private set; }

    #endregion

    #region Constructors

    public TabSelector(string control_id)
    {
        this.ControlId = control_id;
    }

    #endregion

    #region Drawing

    public void Draw(IReadOnlyList<TabOption> tabs, bool show_single_tab = false)
    {
        if (tabs.Count == 0)
        {
            return;
        }

        this.SelectedIndex = Math.Clamp(this.SelectedIndex, 0, tabs.Count - 1);
        this.CurrentIndex = this.SelectedIndex;
        if (tabs[this.CurrentIndex].IsHidden)
        {
            this.CurrentIndex = 0;
        }

        var visibleTabs = Enumerable.Range(0, tabs.Count)
                                    .Where(i => !tabs[i].IsHidden)
                                    .ToList();
        if (visibleTabs.Count > 1 || show_single_tab)
        {
            this.DrawPills(tabs, visibleTabs);
            ImGuiHelpers.ScaledDummy(SpacingBelow);
        }

        tabs[this.CurrentIndex].Content();
    }

    private void DrawPills(IReadOnlyList<TabOption> tabs, List<int> visible_tabs)
    {
        var labels = visible_tabs.Select(i => tabs[i].Label)
                                 .ToArray();
        using var idScope = ImRaii.PushId(this.ControlId);
        var minWidth = labels.Sum(l => ImGui.CalcTextSize(l).X + (SegmentPadding * ImGuiHelpers.GlobalScale));
        var start = ImGui.GetCursorPosX();
        var rowWidth = Math.Max(minWidth, ScrollCanvas.VisibleWidth() - start);
        ScrollCanvas.RequireFrom(start, minWidth);
        ImGui.SetCursorPosX(ScrollCanvas.StickyLeft(start, rowWidth));
        ImGui.SetNextItemWidth(rowWidth);
        var position = visible_tabs.IndexOf(this.CurrentIndex);
        GlassControls.Segmented(ref position, labels);
        if (visible_tabs[position] != this.CurrentIndex)
        {
            this.Select(visible_tabs[position]);
        }
    }

    #endregion

    #region Actions

    public void Select(int index)
    {
        this.SelectedIndex = index;
        this.CurrentIndex = index;
    }

    #endregion
}

public readonly record struct TabOption(string Label, Action Content, bool IsHidden = false);
