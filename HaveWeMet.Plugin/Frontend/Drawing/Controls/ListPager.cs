using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;

namespace HaveWeMet;

public class ListPager
{
    #region Fields

    private const float MaxPageListHeight = 300f;
    private const float PagerHeightGuess = 1.5f;
    private const long DescriptionLifetimeMs = 1000;

    #endregion

    #region Properties

    private string ListId { get; }
    private string PageListId { get; }
    private int PageIndex { get; set; }
    private int? PendingScrollIndex { get; set; }
    private float MeasuredPagerHeight { get; set; }
    private float MeasuredPageRowHeight { get; set; }
    private bool IsPageListOpening { get; set; }
    private Dictionary<int, string?> PageDescriptions { get; } = [];
    private long DescribedAt { get; set; }
    private Func<int, string?>? DescribePage { get; set; }

    public bool HasPendingScroll => this.PendingScrollIndex != null;

    #endregion

    #region Constructors

    public ListPager(string list_id)
    {
        this.ListId = list_id;
        this.PageListId = $"{list_id}PageList";
    }

    #endregion

    #region Drawing

    public void DrawList(int item_count, int page_size, Action<int, int> draw_rows, Func<int, int, string?>? describe_rows = null)
    {
        this.DescribePage = describe_rows == null ? null : page => describe_rows(page * page_size, Math.Min((page + 1) * page_size, item_count));
        var pageCount = page_size <= 0 ? 1 : Math.Max((item_count + page_size - 1) / page_size, 1);
        this.PageIndex = Math.Clamp(this.PageIndex, 0, pageCount - 1);
        var isPaged = pageCount > 1;
        var pageStart = isPaged ? this.PageIndex * page_size : 0;
        var pageRows = isPaged ? Math.Min(page_size, item_count - pageStart) : item_count;
        var knownPagerHeight = this.MeasuredPagerHeight > 0f ? this.MeasuredPagerHeight : ImGui.GetFrameHeightWithSpacing() * PagerHeightGuess;
        var pagerHeight = isPaged ? knownPagerHeight : 0f;

        using (var listChild = ImRaii.Child(this.ListId, new Vector2(PlayerListLayout.PanelWidth, -pagerHeight), true, ImGuiWindowFlags.HorizontalScrollbar))
        {
            if (listChild.Success)
            {
                draw_rows(pageStart, pageRows);
            }
        }

        if (isPaged)
        {
            var top = ImGui.GetCursorPosY();
            this.DrawPager(pageCount);
            this.MeasuredPagerHeight = ImGui.GetCursorPosY() - top;
        }
    }

    private void DrawPager(int page_count)
    {
        var isFirst = this.PageIndex == 0;
        var isLast = this.PageIndex == page_count - 1;
        if (IsPagerButtonClicked(FontAwesomeIcon.AngleDoubleLeft, Language.FirstPage, isFirst))
        {
            this.GoToPage(0);
        }

        var barMin = ImGui.GetItemRectMin();
        var buttonWidth = ImGui.GetItemRectSize().X;
        ImGui.SameLine();
        if (IsPagerButtonClicked(FontAwesomeIcon.AngleLeft, Language.PreviousPage, isFirst))
        {
            this.GoToPage(this.PageIndex - 1);
        }

        ImGui.SameLine();
        this.DrawPagePicker(ImGui.GetContentRegionAvail().X - (2 * (buttonWidth + ImGui.GetStyle().ItemSpacing.X)));

        ImGui.SameLine();
        if (IsPagerButtonClicked(FontAwesomeIcon.AngleRight, Language.NextPage, isLast))
        {
            this.GoToPage(this.PageIndex + 1);
        }

        ImGui.SameLine();
        if (IsPagerButtonClicked(FontAwesomeIcon.AngleDoubleRight, Language.LastPage, isLast))
        {
            this.GoToPage(page_count - 1);
        }

        this.DrawPageList(page_count, barMin.X, ImGui.GetItemRectMax());
    }

    private void DrawPagePicker(float picker_width)
    {
        bool isClicked;
        using (ImRaii.PushId(this.PageListId))
        {
            isClicked = GlassControls.Button(this.PageLabel(this.PageIndex), picker_width / ImGuiHelpers.GlobalScale);
        }

        if (isClicked)
        {
            ImGui.OpenPopup(this.PageListId);
            this.IsPageListOpening = true;
        }
    }

    private void DrawPageList(int page_count, float bar_left, Vector2 bar_max)
    {
        ImGui.SetNextWindowPos(new Vector2(bar_left, bar_max.Y), ImGuiCond.Always, new Vector2(0f, 1f));
        ImGui.SetNextWindowSize(new Vector2(bar_max.X - bar_left, 0f));
        using var popup = CardPopup.Begin(this.PageListId);
        if (popup.Success)
        {
            this.DrawPageRows(page_count);
        }
    }

    private void DrawPageRows(int page_count)
    {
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
            if (page == this.PageIndex && this.IsPageListOpening)
            {
                ImGui.SetScrollHereY();
            }
        }

        this.IsPageListOpening = false;
    }

    private string PageLabel(int page_index)
    {
        var pageNumber = (page_index + 1).ToString(CultureInfo.CurrentCulture);
        var description = this.Description(page_index);
        return description == null ? pageNumber : $"{pageNumber}  ({description})";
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

    private void GoToPage(int page_index)
    {
        this.PageIndex = page_index;
        this.PendingScrollIndex = 0;
    }

    private static bool IsPagerButtonClicked(FontAwesomeIcon icon, string tooltip, bool is_disabled)
    {
        using var disabled = ImRaii.Disabled(is_disabled);
        return GlassControls.IconButton(icon, ButtonStyle.Default, ButtonSize.Regular, tooltip) && !is_disabled;
    }

    #endregion

    #region Actions

    public void GoToFirstPage()
    {
        this.PageIndex = 0;
        this.PageDescriptions.Clear();
    }

    public void GoToItem(int item_index, int page_size)
    {
        this.PageIndex = page_size <= 0 ? 0 : item_index / page_size;
        this.PendingScrollIndex = page_size <= 0 ? item_index : item_index % page_size;
    }

    public void ShowItem(int item_index, int page_size)
    {
        var isOnPage = page_size <= 0 || item_index / page_size == this.PageIndex;
        if (item_index >= 0 && !isOnPage)
        {
            this.GoToItem(item_index, page_size);
        }
    }

    public void ApplyPendingScroll(float row_height)
    {
        if (this.PendingScrollIndex != null && row_height > 0)
        {
            ImGui.SetScrollY(this.PendingScrollIndex.Value * row_height);
            this.PendingScrollIndex = null;
        }
    }

    #endregion
}
