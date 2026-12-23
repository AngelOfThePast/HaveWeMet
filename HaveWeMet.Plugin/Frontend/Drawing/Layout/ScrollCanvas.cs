using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public sealed class ScrollCanvas
{
    #region Properties

    private string ControlId { get; }
    private static Stack<ScrollCanvas> Active { get; } = new();
    private float RequiredWidth { get; set; }
    private float PendingWidth { get; set; }
    private bool HadVerticalScrollbar { get; set; }
    private float ViewCorrection { get; set; }
    private float ScrollX { get; set; }
    private float ViewWidth { get; set; }
    private List<float> BlockWidths { get; } = [];
    private int BlockIndex { get; set; }
    private float BlockShift { get; set; }
    private float WidthBeforeBlock { get; set; }
    private bool IsInBlock { get; set; }
    private bool FitsInView { get; set; }

    #endregion

    #region Constructors

    public ScrollCanvas(string control_id)
    {
        this.ControlId = control_id;
    }

    #endregion

    #region Drawing

    public static CanvasBlock BeginBlock()
    {
        if (!Active.TryPeek(out var canvas) || canvas.IsInBlock)
        {
            return default;
        }

        canvas.StartBlock();
        return new CanvasBlock(canvas);
    }

    private void StartBlock()
    {
        if (this.BlockIndex == this.BlockWidths.Count)
        {
            this.BlockWidths.Add(0f);
        }

        this.BlockShift = StickyLeft(0f, this.BlockWidths[this.BlockIndex]);
        this.WidthBeforeBlock = this.PendingWidth;
        this.PendingWidth = 0f;
        this.IsInBlock = true;
        if (this.BlockShift > 0f)
        {
            ImGui.Indent(this.BlockShift);
        }
    }

    public void EndBlock()
    {
        if (this.BlockShift > 0f)
        {
            ImGui.Unindent(this.BlockShift);
        }

        this.IsInBlock = false;
        this.BlockShift = 0f;
        this.BlockWidths[this.BlockIndex] = this.PendingWidth;
        this.BlockIndex++;
        this.PendingWidth = Math.Max(this.WidthBeforeBlock, this.PendingWidth);
    }

    public OpenCanvas Begin(Vector2 canvas_size)
    {
        var canvasWidth = canvas_size.X > 0f ? canvas_size.X : ImGui.GetContentRegionAvail().X;
        var scrollbarWidth = this.HadVerticalScrollbar ? ImGui.GetStyle().ScrollbarSize : 0f;
        var visibleWidth = canvasWidth - scrollbarWidth - this.ViewCorrection;
        this.FitsInView = this.RequiredWidth <= visibleWidth;
        ImGui.SetNextWindowContentSize(new Vector2(Math.Max(visibleWidth, this.RequiredWidth), 0f));
        var isVisible = ImGui.BeginChild(this.ControlId, canvas_size, false, this.FitsInView ? ImGuiWindowFlags.None : ImGuiWindowFlags.HorizontalScrollbar);
        if (isVisible)
        {
            this.BlockIndex = 0;
            this.PendingWidth = 0f;
            this.ScrollX = ImGui.GetScrollX();
            this.ViewWidth = visibleWidth;
            Active.Push(this);
        }

        return new OpenCanvas(this, isVisible);
    }

    public void End(bool was_visible)
    {
        if (was_visible)
        {
            Active.Pop();
            this.MeasureContent();
        }

        ImGui.EndChild();
    }

    private void MeasureContent()
    {
        var usedVerticalScrollbar = this.HadVerticalScrollbar;
        this.RequiredWidth = this.PendingWidth;
        this.HadVerticalScrollbar = ImGui.GetScrollMaxY() > 0f;
        if (this.FitsInView && usedVerticalScrollbar == this.HadVerticalScrollbar)
        {
            this.ViewCorrection = Math.Min(this.ViewCorrection + ImGui.GetScrollMaxX(), ImGui.GetStyle().ScrollbarSize);
        }
    }

    #endregion

    #region Layout

    public static void RequireFrom(float left, float needed_width)
    {
        Require(left + needed_width);
    }

    public static void RequireLastItem() => Require(LastItemRight());

    public static void Require(float right)
    {
        if (Active.TryPeek(out var canvas))
        {
            canvas.PendingWidth = Math.Max(canvas.PendingWidth, right);
        }
    }

    public static float LastItemRight()
    {
        return ImGui.GetItemRectMax().X - ImGui.GetWindowPos().X + ImGui.GetScrollX() - CurrentBlockShift();
    }

    private static float CurrentBlockShift()
    {
        return Active.TryPeek(out var canvas) && canvas.IsInBlock ? canvas.BlockShift : 0f;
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

        if (canvas.IsInBlock)
        {
            return natural_left + canvas.BlockShift;
        }

        var overflow = Math.Max(0f, natural_left + sticky_width - canvas.ViewWidth);
        return natural_left + Math.Max(0f, canvas.ScrollX - overflow);
    }

    #endregion
}

public readonly record struct OpenCanvas(ScrollCanvas Canvas, bool IsVisible) : IDisposable
{
    #region Drawing

    public void Dispose() => this.Canvas.End(this.IsVisible);

    #endregion
}

public readonly record struct CanvasBlock(ScrollCanvas? Canvas) : IDisposable
{
    #region Drawing

    public void Dispose() => this.Canvas?.EndBlock();

    #endregion
}
