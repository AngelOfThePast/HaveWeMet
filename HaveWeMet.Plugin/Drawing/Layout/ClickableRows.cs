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

    #endregion

    #region Properties

    private Dictionary<int, float> HoverAmounts { get; } = [];

    #endregion

    #region Drawing

    public bool Draw(int row_key, Vector2 row_min, float row_width, bool is_blocked, bool is_selected = false)
    {
        var rowMax = new Vector2(row_min.X + row_width, ImGui.GetCursorScreenPos().Y - ImGui.GetStyle().ItemSpacing.Y);
        var isHovered = !is_blocked &&
                        ImGui.IsWindowHovered() &&
                        ImGui.IsMouseHoveringRect(row_min, rowMax);
        var hoverAmount = this.Animate(row_key, isHovered ||
                                                is_selected);
        if (hoverAmount > 0f)
        {
            var grow = GrowPixels * ImGuiHelpers.GlobalScale * hoverAmount;
            var min = row_min - new Vector2(grow, grow);
            var max = rowMax + new Vector2(grow, grow);
            var accent = Plugin.Glass.Look.Accent;
            var rounding = Rounding * ImGuiHelpers.GlobalScale;
            var drawList = ImGui.GetWindowDrawList();
            drawList.AddRectFilled(min, max, accent.WithAlpha(FillAlpha * hoverAmount).ToAbgr(), rounding);
            drawList.AddRect(min, max, accent.WithAlpha(BorderAlpha * hoverAmount).ToAbgr(), rounding);
        }

        if (isHovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }

        return isHovered && (ImGui.IsMouseClicked(ImGuiMouseButton.Left) || ImGui.IsMouseClicked(ImGuiMouseButton.Right));
    }

    private float Animate(int row_key, bool is_hovered)
    {
        var hoverAmount = this.HoverAmounts.GetValueOrDefault(row_key);
        var target = is_hovered ? 1f : 0f;
        var step = ImGui.GetIO().DeltaTime * HoverSpeed;
        hoverAmount = hoverAmount < target ? Math.Min(target, hoverAmount + step) : Math.Max(target, hoverAmount - step);
        this.HoverAmounts[row_key] = hoverAmount;
        return hoverAmount;
    }

    #endregion
}
