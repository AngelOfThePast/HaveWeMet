using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet.Windows.Components;

public readonly record struct RightPiece(float LeftReach, float RightReach, float AnchorShare, Action<float> DrawAt, bool PushesRowsBelow = false)
{
    #region Properties

    public float Width => LeftReach + RightReach;

    #endregion
}

public static class CollisionRow
{
    #region Fields

    private const float DefaultGap = 20f;

    #endregion

    #region Methods

    public static void Draw(Action drawLeft, RightPiece right, float gap = DefaultGap) =>
        ScrollCanvas.Block(() => DrawInBlock(drawLeft, right, gap));

    private static void DrawInBlock(Action drawLeft, RightPiece right, float gap)
    {
        using (ImRaii.Group())
        {
            drawLeft();
        }

        var minLeft = ScrollCanvas.LastItemRight() + (gap * ImGuiHelpers.GlobalScale);
        var leftBottom = ImGui.GetCursorPosY();
        ImGui.SameLine();
        using (ImRaii.Group())
        {
            DrawRight(right, minLeft);
        }

        ImGui.SetCursorPosY(right.PushesRowsBelow ? Math.Max(leftBottom, ImGui.GetCursorPosY()) : leftBottom);
    }

    private static void DrawRight(RightPiece right, float minLeft)
    {
        ScrollCanvas.Require(minLeft + right.Width);
        var naturalLeft = Math.Max(minLeft, AnchoredLeft(right, ScrollCanvas.VisibleWidth()));
        right.DrawAt(ScrollCanvas.StickyLeft(naturalLeft, right.Width) + right.LeftReach);
    }

    private static float AnchoredLeft(RightPiece right, float visibleWidth) =>
        Math.Min((visibleWidth * right.AnchorShare) - right.LeftReach, visibleWidth - right.Width);

    #endregion
}
