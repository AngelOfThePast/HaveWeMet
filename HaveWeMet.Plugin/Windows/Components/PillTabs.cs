using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Glasswork.Backend;

namespace HaveWeMet;

public readonly record struct PillTab(string Label, Action Content, bool IsHidden = false);

public class PillTabs
{
    #region Fields

    private readonly string Id;
    private const float SpacingBelow = 4f;
    private const float SegmentPadding = 32f;
    private int SelectedIndex;
    private int ShownIndex;

    #endregion

    #region Properties

    public int CurrentIndex => this.ShownIndex;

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
        this.ShownIndex = index;
    }

    public void Draw(IReadOnlyList<PillTab> tabs, bool show_single_tab = false)
    {
        if (tabs.Count == 0)
        {
            return;
        }

        this.SelectedIndex = Math.Clamp(this.SelectedIndex, 0, tabs.Count - 1);
        this.ShownIndex = this.SelectedIndex;
        if (tabs[this.ShownIndex].IsHidden)
        {
            this.ShownIndex = 0;
        }

        var visibleTabs = Enumerable.Range(0, tabs.Count)
                                    .Where(i => !tabs[i].IsHidden)
                                    .ToList();
        if (visibleTabs.Count > 1 ||
            show_single_tab)
        {
            this.DrawPills(tabs, visibleTabs);
            ImGuiHelpers.ScaledDummy(SpacingBelow);
        }

        tabs[this.ShownIndex].Content();
    }

    private static float MinWidth(IReadOnlyList<string> labels)
    {
        return labels.Sum(l => ImGui.CalcTextSize(l).X + (SegmentPadding * ImGuiHelpers.GlobalScale));
    }

    private void DrawPills(IReadOnlyList<PillTab> tabs, List<int> visible_tabs)
    {
        var labels = visible_tabs.Select(i => tabs[i].Label)
                                 .ToArray();
        ImGui.PushID(this.Id);
        var minWidth = MinWidth(labels);
        var start = ImGui.GetCursorPosX();
        var width = Math.Max(minWidth, ScrollCanvas.VisibleWidth() - start);
        ScrollCanvas.RequireFrom(start, minWidth);
        ImGui.SetCursorPosX(ScrollCanvas.StickyLeft(start, width));
        ImGui.SetNextItemWidth(width);
        var position = visible_tabs.IndexOf(this.ShownIndex);
        GlassControls.Segmented(ref position, labels);
        if (visible_tabs[position] != this.ShownIndex)
        {
            this.Select(visible_tabs[position]);
        }


        ImGui.PopID();
    }

    #endregion
}
