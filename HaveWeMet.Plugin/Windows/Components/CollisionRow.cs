using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public readonly record struct RightPiece(float LeftReach, float RightReach, float AnchorShare, Action<float> DrawAt, bool PushesRowsBelow = false)
{
    #region Properties

    public float Width => this.LeftReach + this.RightReach;

    #endregion
}

public static class CollisionRow
{
    #region Fields

    private const float DefaultGap = 20f;

    #endregion

    #region Methods

    public static void Draw(Action draw_left, RightPiece right, float gap = DefaultGap)
    {
        ScrollCanvas.Block(() => DrawInBlock(draw_left, right, gap));
    }

    private static void DrawInBlock(Action draw_left, RightPiece right, float gap)
    {
        using (ImRaii.Group())
        {
            draw_left();
        }

        var minLeft = ScrollCanvas.LastItemRight() + (gap * ImGuiHelpers.GlobalScale);
        var leftBottom = ImGui.GetCursorPosY();
        ImGui.SameLine();
        using (ImRaii.Group())
        {
            ScrollCanvas.Require(minLeft + right.Width);
            var naturalLeft = Math.Max(minLeft, AnchoredLeft(right, ScrollCanvas.VisibleWidth()));
            right.DrawAt(ScrollCanvas.StickyLeft(naturalLeft, right.Width) + right.LeftReach);
        }

        ImGui.SetCursorPosY(right.PushesRowsBelow ? Math.Max(leftBottom, ImGui.GetCursorPosY()) : leftBottom);
    }

    private static float AnchoredLeft(RightPiece right, float visible_width)
    {
        return Math.Min((visible_width * right.AnchorShare) - right.LeftReach, visible_width - right.Width);
    }

    #endregion
}
