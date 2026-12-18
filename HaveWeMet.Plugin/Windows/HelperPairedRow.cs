using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet;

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

    private static void DrawCell(string id, PairCell cell, Vector2 cell_min, float cell_width, float row_height)
    {
        var key = ImGui.GetID($"{id}_{cell.Label}");
        var controlWidth = MeasuredPairWidths.GetValueOrDefault(key);
        var controlTop = cell_min.Y + ((row_height - ControlHeight) / 2f);
        ImGui.SetCursorScreenPos(new Vector2(cell_min.X + cell_width - controlWidth, controlTop));
        using (ImRaii.Group())
        {
            cell.Draw();
        }

        MeasuredPairWidths[key] = ImGui.GetItemRectSize().X;
        DrawPairLabel(cell.Label, cell_min.X, cell_min.Y + (row_height / 2f));
    }

    private static void DrawPairLabel(string label, float x, float center_y)
    {
        var look = Plugin.Glass.Look;
        var scale = Plugin.Glass.Scale;
        var lineHeight = TextPaint.LineHeight(PairLabelStyle, in look, scale);
        TextPaint.Draw(ImGui.GetWindowDrawList(), new Vector2(x, center_y - (lineHeight / 2f)), label, PairLabelStyle, look.Label, in look, scale);
    }

    private static void DrawPairDivider(float x, float top, float bottom)
    {
        var inset = PairDividerInset * Plugin.Glass.Scale;
        ImGui.GetWindowDrawList().AddLine(new Vector2(x, top + inset), new Vector2(x, bottom - inset), Plugin.Glass.Look.Separator.ToAbgr());
    }

    public static bool CheckComboField(string id, IReadOnlyList<CheckOption> options, ICollection<int> selected_ids, string empty_text = NothingCheckedText)
    {
        var summary = CheckComboSummary(options, selected_ids, empty_text);
        var widthTexts = options.Select(o => o.Name)
                                .Append(summary)
                                .ToArray();
        var fieldWidth = ResolveComboWidth(widthTexts, DefaultComboWidth, null) + ComboRowExtraWidth(options.Any(o => TagIcon.Has(o.Icon.Type)), options.Count);

        using var idScope = ImRaii.PushId(id);
        return DrawCheckComboField(summary, fieldWidth, options, selected_ids);
    }

    #endregion

    #region Nested Classes

    public readonly record struct PairCell(string Label, Action Draw);

    #endregion
}
