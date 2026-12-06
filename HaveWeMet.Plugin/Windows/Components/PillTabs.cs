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
    private const float SpacingBelow = 4f;

    private int SelectedIndex;

    public int CurrentIndex => SelectedIndex;

    public void Select(int index) => SelectedIndex = index;

    public void Draw(IReadOnlyList<PillTab> tabs)
    {
        if (tabs.Count == 0)
            return;

        SelectedIndex = Math.Clamp(SelectedIndex, 0, tabs.Count - 1);
        if (tabs.Count > 1)
        {
            DrawPills(tabs);
            ImGuiHelpers.ScaledDummy(SpacingBelow);
        }

        tabs[SelectedIndex].Content();
    }

    private void DrawPills(IReadOnlyList<PillTab> tabs)
    {
        var labels = tabs.Select(tab => tab.Label).ToArray();
        ImGui.PushID(id);
        ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X);
        using (HoverGrow.BeginForItemWidth("Grow"))
            Gw.Segmented(ref SelectedIndex, labels);

        ImGui.PopID();
    }
}
