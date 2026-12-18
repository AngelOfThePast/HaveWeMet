using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace HaveWeMet;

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

    public bool Draw(int row_key, Vector2 row_min, float row_width, bool is_blocked, bool is_selected = false)
    {
        var rowMax = new Vector2(row_min.X + row_width, ImGui.GetCursorScreenPos().Y - ImGui.GetStyle().ItemSpacing.Y);
        var isHovered = !is_blocked &&
                        ImGui.IsWindowHovered() &&
                        ImGui.IsMouseHoveringRect(row_min, rowMax);
        var amount = this.Animate(row_key, isHovered ||
                                           is_selected);
        if (amount > 0f)
        {
            DrawHighlight(row_min, rowMax, amount);
        }

        if (!isHovered)
        {
            return false;
        }

        ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        return ImGui.IsMouseClicked(ImGuiMouseButton.Left) ||
               ImGui.IsMouseClicked(ImGuiMouseButton.Right);
    }

    private float Animate(int row_key, bool is_hovered)
    {
        var current = this.HoverAmounts.GetValueOrDefault(row_key);
        var target = is_hovered ? 1f : 0f;
        var step = ImGui.GetIO().DeltaTime * HoverSpeed;
        current = current < target ? Math.Min(target, current + step) : Math.Max(target, current - step);
        this.HoverAmounts[row_key] = current;
        return current;
    }

    private static void DrawHighlight(Vector2 row_min, Vector2 row_max, float amount)
    {
        var grow = GrowPixels * ImGuiHelpers.GlobalScale * amount;
        var min = row_min - new Vector2(grow, grow);
        var max = row_max + new Vector2(grow, grow);
        var accent = Plugin.Glass.Look.Accent;
        var rounding = Rounding * ImGuiHelpers.GlobalScale;
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(min, max, accent.WithAlpha(FillAlpha * amount).ToAbgr(), rounding);
        drawList.AddRect(min, max, accent.WithAlpha(BorderAlpha * amount).ToAbgr(), rounding);
    }

    #endregion
}
