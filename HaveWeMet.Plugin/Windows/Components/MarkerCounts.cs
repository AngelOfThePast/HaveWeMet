using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace HaveWeMet;

public readonly record struct MarkerCount(uint MarkerId, int? Count, uint JobId = 0);

public static class MarkerCounts
{
    #region Fields

    private const float CountGap = 6f;
    private const float ItemGap = 14f;
    private const int MarkersPerRow = 3;

    #endregion

    #region Methods

    public static float DrawRightAligned(string heading, IReadOnlyList<MarkerCount> counts)
    {
        var start = ImGui.GetCursorPos();
        var available = ImGui.GetContentRegionAvail().X;
        var spacing = ImGui.GetStyle().ItemSpacing.Y;
        var rows = counts.Select(ToItem)
                         .Chunk(MarkersPerRow)
                         .Select(r => r.ToList())
                         .ToList();
        var boxWidth = Math.Min(rows.Select(RowWidth)
                                    .DefaultIfEmpty(0f)
                                    .Max(), available);
        var boxLeft = start.X + available - boxWidth;

        ImGui.SetCursorPos(new Vector2(boxLeft + ((boxWidth - PanelText.HeadingWidth(heading)) / 2f), start.Y));
        PanelText.Heading(heading);
        var y = start.Y + PanelText.HeadingHeight() + spacing;
        foreach (var row in rows)
        {
            DrawRow(row, boxLeft + ((boxWidth - RowWidth(row)) / 2f), y);
            y += DefaultTagLabel.RowHeight + spacing;
        }

        return y;
    }

    private static MarkerItem ToItem(MarkerCount marker)
    {
        var text = marker.Count?.ToString() ?? string.Empty;
        var pillWidth = DefaultTagLabel.MarkerWidth(marker.MarkerId);
        var countWidth = text.Length == 0 ? 0f : Scaled(CountGap) + DefaultTagLabel.TextWidth(text);
        return new MarkerItem(marker, text, pillWidth, pillWidth + countWidth);
    }

    private static float RowWidth(List<MarkerItem> row)
    {
        return row.Sum(i => i.Width) + (Scaled(ItemGap) * (row.Count - 1));
    }

    private static void DrawRow(List<MarkerItem> row, float x, float y)
    {
        foreach (var item in row)
        {
            ImGui.SetCursorPos(new Vector2(x, y));
            DefaultTagLabel.Marker(item.Marker.MarkerId, item.Marker.JobId);
            ImGui.SetCursorPos(new Vector2(x + item.PillWidth + Scaled(CountGap), y));
            DefaultTagLabel.Text(item.Count);
            x += item.Width + Scaled(ItemGap);
        }
    }

    private static float Scaled(float value)
    {
        return value * ImGuiHelpers.GlobalScale;
    }

    #endregion

    #region Nested Classes

    private readonly record struct MarkerItem(MarkerCount Marker, string Count, float PillWidth, float Width);

    #endregion
}
