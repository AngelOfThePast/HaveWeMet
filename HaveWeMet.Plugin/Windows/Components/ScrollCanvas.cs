using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet.Windows.Components;

public sealed class ScrollCanvas(string id)
{
    #region Fields

    private static readonly Stack<ScrollCanvas> Active = new();
    private float RequiredWidth;
    private float PendingWidth;
    private bool HadVerticalScrollbar;
    private float ViewCorrection;
    private float ScrollX;
    private float ViewWidth;
    private readonly List<float> BlockWidths = [];
    private int BlockIndex;
    private float BlockShift;
    private bool InBlock;

    #endregion

    #region Methods

    public static void Require(float right)
    {
        if (Active.TryPeek(out var canvas))
        {
            canvas.PendingWidth = Math.Max(canvas.PendingWidth, right);
        }
    }

    public static void RequireFrom(float left, float width) => Require(left + width);

    public static void RequireLastItem() => Require(LastItemRight());

    public static float LastItemRight() => ImGui.GetItemRectMax().X - ImGui.GetWindowPos().X + ImGui.GetScrollX() - CurrentBlockShift();

    private static float CurrentBlockShift() => Active.TryPeek(out var canvas) && canvas.InBlock ? canvas.BlockShift : 0f;

    public static float VisibleWidth() => Active.TryPeek(out var canvas) ? canvas.ViewWidth : ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X;

    public static float StickyLeft(float naturalLeft, float width)
    {
        if (!Active.TryPeek(out var canvas))
        {
            return naturalLeft;
        }

        if (canvas.InBlock)
        {
            return naturalLeft + canvas.BlockShift;
        }

        var overflow = Math.Max(0f, naturalLeft + width - canvas.ViewWidth);
        return naturalLeft + Math.Max(0f, canvas.ScrollX - overflow);
    }

    public static void Block(Action content)
    {
        if (!Active.TryPeek(out var canvas) || canvas.InBlock)
        {
            content();
            return;
        }

        canvas.DrawBlock(content);
    }

    private void DrawBlock(Action content)
    {
        var index = BlockIndex++;
        if (index == BlockWidths.Count)
        {
            BlockWidths.Add(0f);
        }

        var shift = StickyLeft(0f, BlockWidths[index]);
        var outerPending = PendingWidth;
        PendingWidth = 0f;
        BlockShift = shift;
        InBlock = true;
        if (shift > 0f)
        {
            ImGui.Indent(shift);
        }

        try
        {
            content();
        }
        finally
        {
            if (shift > 0f)
            {
                ImGui.Unindent(shift);
            }

            InBlock = false;
            BlockShift = 0f;
            BlockWidths[index] = PendingWidth;
            PendingWidth = Math.Max(outerPending, PendingWidth);
        }
    }

    public void Draw(Vector2 size, Action content)
    {
        var visibleWidth = (size.X > 0f ? size.X : ImGui.GetContentRegionAvail().X) - (HadVerticalScrollbar ? ImGui.GetStyle().ScrollbarSize : 0f) - ViewCorrection;
        var fits = RequiredWidth <= visibleWidth;
        var usedVerticalScrollbar = HadVerticalScrollbar;
        ImGui.SetNextWindowContentSize(new Vector2(Math.Max(visibleWidth, RequiredWidth), 0f));
        using var child = ImRaii.Child(id, size, false, fits ? ImGuiWindowFlags.None : ImGuiWindowFlags.HorizontalScrollbar);
        if (!child.Success)
        {
            return;
        }

        BlockIndex = 0;
        PendingWidth = 0f;
        ScrollX = ImGui.GetScrollX();
        ViewWidth = visibleWidth;
        Active.Push(this);
        try
        {
            content();
        }
        finally
        {
            Active.Pop();
        }

        RequiredWidth = PendingWidth;
        HadVerticalScrollbar = ImGui.GetScrollMaxY() > 0f;
        if (fits && usedVerticalScrollbar == HadVerticalScrollbar)
        {
            ViewCorrection = Math.Min(ViewCorrection + ImGui.GetScrollMaxX(), ImGui.GetStyle().ScrollbarSize);
        }
    }

    #endregion
}
