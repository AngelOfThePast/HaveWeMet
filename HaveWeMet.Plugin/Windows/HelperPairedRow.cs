using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork;
using Glasswork.Backend;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows;

public static partial class Helper
{
    #region Fields

    private const float PairInset = 14f;
    private const float PairDividerInset = 10f;
    private static readonly TextStyle PairLabelStyle = new(TextRole.Body, null);
    private static readonly Dictionary<uint, float> MeasuredPairWidths = [];

    #endregion

    #region Methods

    public static void PairedRow(string id, PairCell left, PairCell right)
    {
        var rowMin = ImGui.GetCursorScreenPos();
        var rowWidth = ImGui.GetContentRegionAvail().X;
        var rowHeight = Plugin.Glass.Look.RowHeight * Plugin.Glass.Scale;
        var halfWidth = rowWidth / 2f;
        var inset = PairInset * Plugin.Glass.Scale;

        DrawCell(id, left, rowMin, halfWidth - inset, rowHeight);
        DrawCell(id, right, rowMin with { X = rowMin.X + halfWidth + inset }, halfWidth - inset, rowHeight);
        DrawPairDivider(rowMin.X + halfWidth, rowMin.Y, rowMin.Y + rowHeight);

        ImGui.SetCursorScreenPos(rowMin);
        ImGui.Dummy(new Vector2(rowWidth, rowHeight));
        ShowRowHelp(left.Label, rowMin, halfWidth);
        ShowRowHelp(right.Label, rowMin with { X = rowMin.X + halfWidth }, halfWidth);
    }

    private static void DrawCell(string id, PairCell cell, Vector2 cellMin, float cellWidth, float rowHeight)
    {
        var key = ImGui.GetID($"{id}_{cell.Label}");
        var controlWidth = MeasuredPairWidths.GetValueOrDefault(key);
        var controlTop = cellMin.Y + ((rowHeight - ControlHeight) / 2f);
        ImGui.SetCursorScreenPos(new Vector2(cellMin.X + cellWidth - controlWidth, controlTop));
        using (ImRaii.Group())
        {
            cell.Draw();
        }

        MeasuredPairWidths[key] = ImGui.GetItemRectSize().X;
        DrawPairLabel(cell.Label, cellMin.X, cellMin.Y + (rowHeight / 2f));
    }

    private static void DrawPairLabel(string label, float x, float centerY)
    {
        var look = Plugin.Glass.Look;
        var scale = Plugin.Glass.Scale;
        var lineHeight = TextPaint.LineHeight(PairLabelStyle, in look, scale);
        TextPaint.Draw(ImGui.GetWindowDrawList(), new Vector2(x, centerY - (lineHeight / 2f)), label, PairLabelStyle, look.Label, in look, scale);
    }

    private static void DrawPairDivider(float x, float top, float bottom)
    {
        var inset = PairDividerInset * Plugin.Glass.Scale;
        ImGui.GetWindowDrawList().AddLine(new Vector2(x, top + inset), new Vector2(x, bottom - inset), Plugin.Glass.Look.Separator.ToAbgr());
    }

    public static bool CheckComboField(string id, IReadOnlyList<CheckOption> options, ICollection<int> selectedIds, string emptyText = NothingCheckedText)
    {
        var summary = CheckComboSummary(options, selectedIds, emptyText);
        var widthTexts = options.Select(option => option.Name).Append(summary).ToArray();
        var fieldWidth = ResolveComboWidth(widthTexts, DefaultComboWidth, null) + ComboRowExtraWidth(options.Any(option => TagIcon.Has(option.Icon.Type)), options.Count);

        using var idScope = ImRaii.PushId(id);
        return DrawCheckComboField(summary, fieldWidth, options, selectedIds);
    }

    #endregion

    #region Nested Classes

    public readonly record struct PairCell(string Label, Action Draw);

    #endregion
}
