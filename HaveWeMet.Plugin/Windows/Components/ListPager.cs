using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet;

public class ListPager
{
    #region Fields

    private readonly string ListId;
    private const string FirstPageTooltip = "First page";
    private const string PreviousPageTooltip = "Previous page";
    private const string NextPageTooltip = "Next page";
    private const string LastPageTooltip = "Last page";
    private const float MaxPageListHeight = 300f;
    private const float PagerHeightGuess = 1.5f;
    private const long DescriptionLifetimeMs = 1000;
    private readonly string PageListId;
    private int PageIndex;
    private int? PendingScrollIndex;
    private float MeasuredPagerHeight;
    private float MeasuredPageRowHeight;
    private bool IsPageListOpening;
    private readonly Dictionary<int, string?> PageDescriptions = [];
    private long DescribedAt;
    private Func<int, string?>? DescribePage;

    #endregion

    #region Properties

    public bool HasPendingScroll => this.PendingScrollIndex != null;

    #endregion

    #region Constructors

    public ListPager(string list_id)
    {
        this.ListId = list_id;
        this.PageListId = $"{list_id}PageList";
    }

    #endregion

    #region Methods

    public void GoToFirstPage()
    {
        this.PageIndex = 0;
        this.PageDescriptions.Clear();
    }

    public bool IsOnPage(int item_index, int page_size)
    {
        return page_size <= 0 ||
               item_index / page_size == this.PageIndex;
    }

    public void GoToItem(int item_index, int page_size)
    {
        this.PageIndex = page_size <= 0 ? 0 : item_index / page_size;
        this.PendingScrollIndex = page_size <= 0 ? item_index : item_index % page_size;
    }

    public void DrawList(int item_count, int page_size, Action<int, int> draw_rows, Func<int, int, string?>? describe_rows = null)
    {
        this.DescribePage = describe_rows == null ? null : page => describe_rows(page * page_size, Math.Min((page + 1) * page_size, item_count));
        var pageCount = page_size <= 0 ? 1 : Math.Max((item_count + page_size - 1) / page_size, 1);
        this.PageIndex = Math.Clamp(this.PageIndex, 0, pageCount - 1);
        var isPaged = pageCount > 1;
        var pageStart = isPaged ? this.PageIndex * page_size : 0;
        var pageRows = isPaged ? Math.Min(page_size, item_count - pageStart) : item_count;
        var pagerHeight = isPaged ? this.PagerHeight() : 0f;

        using (var listChild = ImRaii.Child(this.ListId, new Vector2(PlayerListLayout.PanelWidth, -pagerHeight), true, ImGuiWindowFlags.HorizontalScrollbar))
        {
            if (listChild.Success)
            {
                draw_rows(pageStart, pageRows);
            }
        }

        if (isPaged)
        {
            this.DrawMeasuredPager(pageCount);
        }
    }

    public void ApplyPendingScroll(float row_height)
    {
        if (this.PendingScrollIndex is not { } rowIndex ||
            row_height <= 0)
        {
            return;
        }

        ImGui.SetScrollY(rowIndex * row_height);
        this.PendingScrollIndex = null;
    }

    private float PagerHeight()
    {
        return this.MeasuredPagerHeight > 0f ? this.MeasuredPagerHeight : ImGui.GetFrameHeightWithSpacing() * PagerHeightGuess;
    }

    private void DrawMeasuredPager(int page_count)
    {
        var top = ImGui.GetCursorPosY();
        this.DrawPager(page_count);
        this.MeasuredPagerHeight = ImGui.GetCursorPosY() - top;
    }

    private void GoToPage(int page_index)
    {
        this.PageIndex = page_index;
        this.PendingScrollIndex = 0;
    }

    private void DrawPager(int page_count)
    {
        var isFirst = this.PageIndex == 0;
        var isLast = this.PageIndex == page_count - 1;
        if (DrawPagerButton(FontAwesomeIcon.AngleDoubleLeft, FirstPageTooltip, isFirst))
        {
            this.GoToPage(0);
        }

        var barMin = ImGui.GetItemRectMin();

        var buttonWidth = ImGui.GetItemRectSize().X;
        ImGui.SameLine();
        if (DrawPagerButton(FontAwesomeIcon.AngleLeft, PreviousPageTooltip, isFirst))
        {
            this.GoToPage(this.PageIndex - 1);
        }

        ImGui.SameLine();
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var pickerWidth = ImGui.GetContentRegionAvail().X - (2 * (buttonWidth + spacing));
        this.DrawPagePicker(pickerWidth);

        ImGui.SameLine();
        if (DrawPagerButton(FontAwesomeIcon.AngleRight, NextPageTooltip, isLast))
        {
            this.GoToPage(this.PageIndex + 1);
        }

        ImGui.SameLine();
        if (DrawPagerButton(FontAwesomeIcon.AngleDoubleRight, LastPageTooltip, isLast))
        {
            this.GoToPage(page_count - 1);
        }

        this.DrawPageList(page_count, barMin, ImGui.GetItemRectMax());
    }

    private void DrawPagePicker(float width)
    {
        bool clicked;
        using (ImRaii.PushId(this.PageListId))
        {
            clicked = GlassControls.Button(this.PageLabel(this.PageIndex), width / ImGuiHelpers.GlobalScale);
        }

        if (!clicked)
        {
            return;
        }

        ImGui.OpenPopup(this.PageListId);
        this.IsPageListOpening = true;
    }

    private void DrawPageList(int page_count, Vector2 bar_min, Vector2 bar_max)
    {
        var width = bar_max.X - bar_min.X;
        ImGui.SetNextWindowPos(new Vector2(bar_min.X, bar_max.Y), ImGuiCond.Always, new Vector2(0f, 1f));
        ImGui.SetNextWindowSize(new Vector2(width, 0f));
        using var popup = Helper.BeginCardPopup(this.PageListId);
        if (!popup.Success)
        {
            return;
        }

        var rowHeight = this.MeasuredPageRowHeight > 0f ? this.MeasuredPageRowHeight : ImGui.GetFrameHeightWithSpacing();
        var listHeight = Math.Min(page_count * rowHeight, MaxPageListHeight * ImGuiHelpers.GlobalScale);
        using var list = ImRaii.Child($"{this.ListId}PageRows", new Vector2(-1f, listHeight), false);
        if (!list.Success)
        {
            return;
        }

        for (var page = 0; page < page_count; page++)
        {
            var rowTop = ImGui.GetCursorPosY();
            if (Gw.Row(this.PageLabel(page), default, default, null, null, false, default))
            {
                this.GoToPage(page);
                ImGui.CloseCurrentPopup();
            }

            this.MeasuredPageRowHeight = ImGui.GetCursorPosY() - rowTop;
            if (page == this.PageIndex &&
                this.IsPageListOpening)
            {
                ImGui.SetScrollHereY();
            }
        }

        this.IsPageListOpening = false;
    }

    private string PageLabel(int page_index)
    {
        return this.Description(page_index) is { } description ? $"{PageNumber(page_index)}  ({description})" : PageNumber(page_index);
    }

    private string? Description(int page_index)
    {
        if (this.DescribePage == null)
        {
            return null;
        }

        if (Environment.TickCount64 - this.DescribedAt > DescriptionLifetimeMs)
        {
            this.PageDescriptions.Clear();
            this.DescribedAt = Environment.TickCount64;
        }

        if (!this.PageDescriptions.TryGetValue(page_index, out var description))
        {
            this.PageDescriptions[page_index] = description = this.DescribePage(page_index);
        }

        return description;
    }

    private static string PageNumber(int page_index)
    {
        return (page_index + 1).ToString(CultureInfo.CurrentCulture);
    }

    private static bool DrawPagerButton(FontAwesomeIcon icon, string tooltip, bool is_disabled)
    {
        using var disabled = ImRaii.Disabled(is_disabled);
        return GlassControls.IconButton(icon, ButtonStyle.Default, ButtonSize.Regular, tooltip) &&
               !is_disabled;
    }

    #endregion
}
