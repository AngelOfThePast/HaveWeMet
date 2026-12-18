using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace HaveWeMet.Windows.Components;

public class ClickableRows
{
    #region Fields

    private const float GrowPixels = 3f;
    private const float HoverSpeed = 14f;
    private const float FillAlpha = 0.18f;
    private const float BorderAlpha = 0.6f;
    private const float Rounding = 8f;
    private readonly Dictionary<int, float> HoverAmounts = [];

    #endregion

    #region Methods

    public bool Draw(int rowKey, Vector2 rowMin, float rowWidth, bool isBlocked, bool isSelected = false)
    {
        var rowMax = new Vector2(rowMin.X + rowWidth, ImGui.GetCursorScreenPos().Y - ImGui.GetStyle().ItemSpacing.Y);
        var isHovered = !isBlocked && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(rowMin, rowMax);
        var amount = Animate(rowKey, isHovered || isSelected);
        if (amount > 0f)
        {
            DrawHighlight(rowMin, rowMax, amount);
        }

        if (!isHovered)
        {
            return false;
        }

        ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        return ImGui.IsMouseClicked(ImGuiMouseButton.Left) || ImGui.IsMouseClicked(ImGuiMouseButton.Right);
    }

    private float Animate(int rowKey, bool isHovered)
    {
        var current = HoverAmounts.GetValueOrDefault(rowKey);
        var target = isHovered ? 1f : 0f;
        var step = ImGui.GetIO().DeltaTime * HoverSpeed;
        current = current < target ? Math.Min(target, current + step) : Math.Max(target, current - step);
        HoverAmounts[rowKey] = current;
        return current;
    }

    private static void DrawHighlight(Vector2 rowMin, Vector2 rowMax, float amount)
    {
        var grow = GrowPixels * ImGuiHelpers.GlobalScale * amount;
        var min = rowMin - new Vector2(grow, grow);
        var max = rowMax + new Vector2(grow, grow);
        var accent = Plugin.Glass.Look.Accent;
        var rounding = Rounding * ImGuiHelpers.GlobalScale;
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(min, max, accent.WithAlpha(FillAlpha * amount).ToAbgr(), rounding);
        drawList.AddRect(min, max, accent.WithAlpha(BorderAlpha * amount).ToAbgr(), rounding);
    }

    #endregion
}
