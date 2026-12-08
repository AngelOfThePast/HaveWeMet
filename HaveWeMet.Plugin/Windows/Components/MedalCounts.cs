using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace HaveWeMet.Windows.Components;

public static class MedalCounts
{
    private const string Heading = "Total Medals";
    private const float CountGap = 6f;
    private const float ItemGap = 14f;
    private const int MedalsPerRow = 3;

    private readonly record struct MedalItem(uint MarkerId, string Count, float PillWidth, float Width);

    public static float DrawRightAligned(IEnumerable<(uint MarkerId, int Count)> counts)
    {
        var start = ImGui.GetCursorPos();
        var available = ImGui.GetContentRegionAvail().X;
        var spacing = ImGui.GetStyle().ItemSpacing.Y;
        var rows = counts.Where(count => DefaultTagLabel.HasVisibleMarkers([count.MarkerId])).Select(ToItem).Chunk(MedalsPerRow).Select(row => row.ToList()).ToList();
        var boxWidth = Math.Min(rows.Select(RowWidth).DefaultIfEmpty(0f).Max(), available);
        var boxLeft = start.X + available - boxWidth;

        ImGui.SetCursorPos(new Vector2(boxLeft + ((boxWidth - PanelText.HeadingWidth(Heading)) / 2f), start.Y));
        PanelText.Heading(Heading);
        var y = start.Y + PanelText.HeadingHeight() + spacing;
        foreach (var row in rows)
        {
            DrawRow(row, boxLeft + ((boxWidth - RowWidth(row)) / 2f), y);
            y += DefaultTagLabel.RowHeight + spacing;
        }

        return y;
    }

    private static MedalItem ToItem((uint MarkerId, int Count) count)
    {
        var text = count.Count.ToString();
        var pillWidth = DefaultTagLabel.MarkerWidth(count.MarkerId);
        return new MedalItem(count.MarkerId, text, pillWidth, pillWidth + Scaled(CountGap) + DefaultTagLabel.TextWidth(text));
    }

    private static float RowWidth(List<MedalItem> row) => row.Sum(item => item.Width) + (Scaled(ItemGap) * (row.Count - 1));

    private static void DrawRow(List<MedalItem> row, float x, float y)
    {
        foreach (var item in row)
        {
            ImGui.SetCursorPos(new Vector2(x, y));
            DefaultTagLabel.Marker(item.MarkerId);
            ImGui.SetCursorPos(new Vector2(x + item.PillWidth + Scaled(CountGap), y));
            DefaultTagLabel.Text(item.Count);
            x += item.Width + Scaled(ItemGap);
        }
    }

    private static float Scaled(float value) => value * ImGuiHelpers.GlobalScale;
}
