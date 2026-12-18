using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Glasswork.Backend;

namespace HaveWeMet;

public readonly record struct PillTab(string Label, Action Content);

public class PillTabs
{
    #region Fields

    private readonly string Id;
    private const float SpacingBelow = 4f;
    private const float SegmentPadding = 32f;
    private int SelectedIndex;

    #endregion

    #region Properties

    public int CurrentIndex => this.SelectedIndex;

    #endregion

    #region Constructors

    public PillTabs(string id)
    {
        this.Id = id;
    }

    #endregion

    #region Methods

    public void Select(int index)
    {
        this.SelectedIndex = index;
    }

    public void Draw(IReadOnlyList<PillTab> tabs, bool show_single_tab = false)
    {
        if (tabs.Count == 0)
        {
            return;
        }

        this.SelectedIndex = Math.Clamp(this.SelectedIndex, 0, tabs.Count - 1);
        if (tabs.Count > 1 ||
            show_single_tab)
        {
            this.DrawPills(tabs);
            ImGuiHelpers.ScaledDummy(SpacingBelow);
        }

        tabs[this.SelectedIndex].Content();
    }

    private static float MinWidth(IReadOnlyList<string> labels)
    {
        return labels.Sum(l => ImGui.CalcTextSize(l).X + (SegmentPadding * ImGuiHelpers.GlobalScale));
    }

    private void DrawPills(IReadOnlyList<PillTab> tabs)
    {
        var labels = tabs.Select(t => t.Label)
                         .ToArray();
        ImGui.PushID(this.Id);
        var minWidth = MinWidth(labels);
        var start = ImGui.GetCursorPosX();
        var width = Math.Max(minWidth, ScrollCanvas.VisibleWidth() - start);
        ScrollCanvas.RequireFrom(start, minWidth);
        ImGui.SetCursorPosX(ScrollCanvas.StickyLeft(start, width));
        ImGui.SetNextItemWidth(width);
        GlassControls.Segmented(ref this.SelectedIndex, labels);

        ImGui.PopID();
    }

    #endregion
}
