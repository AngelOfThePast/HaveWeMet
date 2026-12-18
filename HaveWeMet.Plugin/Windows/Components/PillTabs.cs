using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Glasswork.Backend;

namespace HaveWeMet.Windows.Components;

public readonly record struct PillTab(string Label, Action Content);

public class PillTabs(string id)
{
    #region Fields

    private const float SpacingBelow = 4f;
    private const float SegmentPadding = 32f;
    private int SelectedIndex;

    #endregion

    #region Properties

    public int CurrentIndex => SelectedIndex;

    #endregion

    #region Methods

    public void Select(int index) => SelectedIndex = index;

    public void Draw(IReadOnlyList<PillTab> tabs, bool showSingleTab = false)
    {
        if (tabs.Count == 0)
        {
            return;
        }

        SelectedIndex = Math.Clamp(SelectedIndex, 0, tabs.Count - 1);
        if (tabs.Count > 1 || showSingleTab)
        {
            DrawPills(tabs);
            ImGuiHelpers.ScaledDummy(SpacingBelow);
        }

        tabs[SelectedIndex].Content();
    }

    private static float MinWidth(IReadOnlyList<string> labels) =>
        labels.Sum(label => ImGui.CalcTextSize(label).X + (SegmentPadding * ImGuiHelpers.GlobalScale));

    private void DrawPills(IReadOnlyList<PillTab> tabs)
    {
        var labels = tabs.Select(tab => tab.Label).ToArray();
        ImGui.PushID(id);
        var minWidth = MinWidth(labels);
        var start = ImGui.GetCursorPosX();
        var width = Math.Max(minWidth, ScrollCanvas.VisibleWidth() - start);
        ScrollCanvas.RequireFrom(start, minWidth);
        ImGui.SetCursorPosX(ScrollCanvas.StickyLeft(start, width));
        ImGui.SetNextItemWidth(width);
        GlassControls.Segmented(ref SelectedIndex, labels);

        ImGui.PopID();
    }

    #endregion
}
