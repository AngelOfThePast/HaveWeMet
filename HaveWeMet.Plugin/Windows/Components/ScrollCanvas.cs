using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public sealed class ScrollCanvas
{
    #region Fields

    private readonly string Id;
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

    #region Constructors

    public ScrollCanvas(string control_id)
    {
        this.Id = control_id;
    }

    #endregion

    #region Methods

    public static void Require(float right)
    {
        if (Active.TryPeek(out var canvas))
        {
            canvas.PendingWidth = Math.Max(canvas.PendingWidth, right);
        }
    }

    public static void RequireFrom(float left, float needed_width)
    {
        Require(left + needed_width);
    }

    public static void RequireLastItem()
    {
        Require(LastItemRight());
    }

    public static float LastItemRight()
    {
        return ImGui.GetItemRectMax().X - ImGui.GetWindowPos().X + ImGui.GetScrollX() - CurrentBlockShift();
    }

    private static float CurrentBlockShift()
    {
        return Active.TryPeek(out var canvas) &&
               canvas.InBlock ? canvas.BlockShift : 0f;
    }

    public static float VisibleWidth()
    {
        return Active.TryPeek(out var canvas) ? canvas.ViewWidth : ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X;
    }

    public static float StickyLeft(float natural_left, float sticky_width)
    {
        if (!Active.TryPeek(out var canvas))
        {
            return natural_left;
        }

        if (canvas.InBlock)
        {
            return natural_left + canvas.BlockShift;
        }

        var overflow = Math.Max(0f, natural_left + sticky_width - canvas.ViewWidth);
        return natural_left + Math.Max(0f, canvas.ScrollX - overflow);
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
        var index = this.BlockIndex++;
        if (index == this.BlockWidths.Count)
        {
            this.BlockWidths.Add(0f);
        }

        var shift = StickyLeft(0f, this.BlockWidths[index]);
        var outerPending = this.PendingWidth;
        this.PendingWidth = 0f;
        this.BlockShift = shift;
        this.InBlock = true;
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

            this.InBlock = false;
            this.BlockShift = 0f;
            this.BlockWidths[index] = this.PendingWidth;
            this.PendingWidth = Math.Max(outerPending, this.PendingWidth);
        }
    }

    public void Draw(Vector2 canvas_size, Action content)
    {
        var visibleWidth = (canvas_size.X > 0f ? canvas_size.X : ImGui.GetContentRegionAvail().X) - (this.HadVerticalScrollbar ? ImGui.GetStyle().ScrollbarSize : 0f) - this.ViewCorrection;
        var fits = this.RequiredWidth <= visibleWidth;
        var usedVerticalScrollbar = this.HadVerticalScrollbar;
        ImGui.SetNextWindowContentSize(new Vector2(Math.Max(visibleWidth, this.RequiredWidth), 0f));
        using var child = ImRaii.Child(this.Id, canvas_size, false, fits ? ImGuiWindowFlags.None : ImGuiWindowFlags.HorizontalScrollbar);
        if (!child.Success)
        {
            return;
        }

        this.BlockIndex = 0;
        this.PendingWidth = 0f;
        this.ScrollX = ImGui.GetScrollX();
        this.ViewWidth = visibleWidth;
        Active.Push(this);
        try
        {
            content();
        }
        finally
        {
            Active.Pop();
        }

        this.RequiredWidth = this.PendingWidth;
        this.HadVerticalScrollbar = ImGui.GetScrollMaxY() > 0f;
        if (fits && usedVerticalScrollbar == this.HadVerticalScrollbar)
        {
            this.ViewCorrection = Math.Min(this.ViewCorrection + ImGui.GetScrollMaxX(), ImGui.GetStyle().ScrollbarSize);
        }
    }

    #endregion
}
