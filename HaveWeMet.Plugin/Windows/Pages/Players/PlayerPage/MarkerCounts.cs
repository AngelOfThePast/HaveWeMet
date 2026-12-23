using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace HaveWeMet;

public static class MarkerCounts
{
    #region Fields

    private const float CountGap = 6f;
    private const float ItemGap = 14f;
    private const int MarkersPerRow = 3;

    #endregion

    #region Drawing

    public static float DrawRightAligned(string heading, IReadOnlyList<MarkerCount> counts)
    {
        var start = ImGui.GetCursorPos();
        var available = ImGui.GetContentRegionAvail().X;
        var spacing = ImGui.GetStyle().ItemSpacing.Y;
        var markerRows = counts.Select(ToItem)
                               .Chunk(MarkersPerRow)
                               .Select(r => r.ToList())
                               .ToList();
        var widestRow = markerRows.Select(RowWidth)
                                  .DefaultIfEmpty(0f)
                                  .Max();
        var boxWidth = Math.Min(widestRow, available);
        var boxLeft = start.X + available - boxWidth;

        ImGui.SetCursorPos(new Vector2(boxLeft + ((boxWidth - PanelText.HeadingWidth(heading)) / 2f), start.Y));
        PanelText.Heading(heading);
        var y = start.Y + PanelText.HeadingHeight() + spacing;
        foreach (var markerRow in markerRows)
        {
            DrawRow(markerRow, boxLeft + ((boxWidth - RowWidth(markerRow)) / 2f), y);
            y += DefaultTagLabel.RowHeight + spacing;
        }

        return y;
    }

    private static void DrawRow(List<MarkerItem> marker_row, float x, float y)
    {
        foreach (var markerItem in marker_row)
        {
            ImGui.SetCursorPos(new Vector2(x, y));
            DefaultTagLabel.Marker(markerItem.Counted.MarkerId, markerItem.Counted.JobId);
            ImGui.SetCursorPos(new Vector2(x + markerItem.PillWidth + (CountGap * ImGuiHelpers.GlobalScale), y));
            DefaultTagLabel.Text(markerItem.CountText);
            x += markerItem.TotalWidth + (ItemGap * ImGuiHelpers.GlobalScale);
        }
    }

    #endregion

    #region Layout

    private static MarkerItem ToItem(MarkerCount marker_count)
    {
        var countText = marker_count.Count?.ToString() ?? string.Empty;
        var pillWidth = DefaultTagLabel.MarkerWidth(marker_count.MarkerId);
        var countWidth = countText.Length == 0 ? 0f : (CountGap * ImGuiHelpers.GlobalScale) + DefaultTagLabel.TextWidth(countText);
        return new MarkerItem(marker_count, countText, pillWidth, pillWidth + countWidth);
    }

    private static float RowWidth(List<MarkerItem> marker_row)
    {
        return marker_row.Sum(i => i.TotalWidth) + (ItemGap * ImGuiHelpers.GlobalScale * (marker_row.Count - 1));
    }

    #endregion

    #region Nested Classes

    private readonly record struct MarkerItem(MarkerCount Counted, string CountText, float PillWidth, float TotalWidth);

    #endregion
}

public readonly record struct MarkerCount(uint MarkerId, int? Count, uint JobId = 0);
