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
        var markerRows = counts.Select(ToItem)
                               .Chunk(MarkersPerRow)
                               .Select(r => r.ToList())
                               .ToList();
        var boxWidth = Math.Min(markerRows.Select(RowWidth)
                                          .DefaultIfEmpty(0f)
                                          .Max(), available);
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

    private static MarkerItem ToItem(MarkerCount marker)
    {
        var countText = marker.Count?.ToString() ?? string.Empty;
        var pillWidth = DefaultTagLabel.MarkerWidth(marker.MarkerId);
        var countWidth = countText.Length == 0 ? 0f : Scaled(CountGap) + DefaultTagLabel.TextWidth(countText);
        return new MarkerItem(marker, countText, pillWidth, pillWidth + countWidth);
    }

    private static float RowWidth(List<MarkerItem> marker_row)
    {
        return marker_row.Sum(i => i.Width) + (Scaled(ItemGap) * (marker_row.Count - 1));
    }

    private static void DrawRow(List<MarkerItem> marker_row, float x, float y)
    {
        foreach (var markerCount in marker_row)
        {
            ImGui.SetCursorPos(new Vector2(x, y));
            DefaultTagLabel.Marker(markerCount.Marker.MarkerId, markerCount.Marker.JobId);
            ImGui.SetCursorPos(new Vector2(x + markerCount.PillWidth + Scaled(CountGap), y));
            DefaultTagLabel.Text(markerCount.Count);
            x += markerCount.Width + Scaled(ItemGap);
        }
    }

    private static float Scaled(float unscaled_length)
    {
        return unscaled_length * ImGuiHelpers.GlobalScale;
    }

    #endregion

    #region Nested Classes

    private readonly record struct MarkerItem(MarkerCount Marker, string Count, float PillWidth, float Width);

    #endregion
}
