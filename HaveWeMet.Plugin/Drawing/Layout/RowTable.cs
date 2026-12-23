using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace HaveWeMet;

public static class RowTable
{
    #region Fields

    public const float RowColumnGap = 24f;

    #endregion

    #region Drawing

    public static void DrawHeadings<T>(RowLayout<T> layout, params (float X, string Heading)[] trailing)
    {
        var left = ImGui.GetCursorPosX();
        foreach (var (column, x, columnWidth) in layout.Columns)
        {
            MoveTo(left, x + AlignmentShift(column, columnWidth, PanelText.HeadingWidth(column.Heading)), x == 0f);
            PanelText.Heading(column.Heading);
        }

        foreach (var (x, heading) in trailing)
        {
            MoveTo(left, x, false);
            PanelText.Heading(heading);
        }
    }

    public static void DrawCells<T>(RowLayout<T> layout, T listed_item, float left)
    {
        foreach (var (column, x, columnWidth) in layout.Columns)
        {
            MoveTo(left, x + AlignmentShift(column, columnWidth, column.Width(listed_item)), false);
            column.Draw(listed_item);
        }
    }

    private static float AlignmentShift<T>(RowColumn<T> column, float column_width, float content_width)
    {
        return column.HoldsPills ? 0f : (column_width - content_width) / 2f;
    }

    #endregion

    #region Layout

    public static RowColumn<T> TextColumn<T>(string heading, Func<T, string> text_of)
    {
        return new(heading, i => DefaultTagLabel.TextWidth(text_of(i)), i => DefaultTagLabel.Text(text_of(i)));
    }

    public static RowLayout<T> LayOut<T>(List<RowColumn<T>> columns, List<T> items)
    {
        var gap = RowColumnGap * ImGuiHelpers.GlobalScale;
        var placed = new List<PlacedColumn<T>>();
        var x = 0f;
        foreach (var column in columns)
        {
            var columnWidth = items.Select(column.Width)
                                   .Append(PanelText.HeadingWidth(column.Heading))
                                   .Max();
            placed.Add(new PlacedColumn<T>(column, x, columnWidth));
            x += columnWidth + gap;
        }

        return new RowLayout<T>(placed, x);
    }

    public static void MoveTo(float left, float x, bool starts_line)
    {
        if (!starts_line)
        {
            ImGui.SameLine();
        }

        ImGui.SetCursorPosX(left + x);
    }

    #endregion

    #region Nested Classes

    public readonly record struct RowColumn<T>(string Heading, Func<T, float> Width, Action<T> Draw, bool HoldsPills = false);

    public readonly record struct PlacedColumn<T>(RowColumn<T> Column, float X, float Width);

    public readonly record struct RowLayout<T>(List<PlacedColumn<T>> Columns, float EndX, float? MarkersX = null);

    #endregion
}
