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
using HaveWeMet.Windows.Main;

namespace HaveWeMet.Windows.Components;

public class ListPager(string listId)
{
    #region Fields

    private const string FirstPageTooltip = "First page";
    private const string PreviousPageTooltip = "Previous page";
    private const string NextPageTooltip = "Next page";
    private const string LastPageTooltip = "Last page";
    private const float MaxPageListHeight = 300f;
    private const float PagerHeightGuess = 1.5f;
    private const long DescriptionLifetimeMs = 1000;
    private readonly string PageListId = $"{listId}PageList";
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

    public bool HasPendingScroll => PendingScrollIndex != null;

    #endregion

    #region Methods

    public void GoToFirstPage()
    {
        PageIndex = 0;
        PageDescriptions.Clear();
    }

    public bool IsOnPage(int itemIndex, int pageSize) =>
        pageSize <= 0 || itemIndex / pageSize == PageIndex;

    public void GoToItem(int itemIndex, int pageSize)
    {
        PageIndex = pageSize <= 0 ? 0 : itemIndex / pageSize;
        PendingScrollIndex = pageSize <= 0 ? itemIndex : itemIndex % pageSize;
    }

    public void DrawList(int itemCount, int pageSize, Action<int, int> drawRows, Func<int, int, string?>? describeRows = null)
    {
        DescribePage = describeRows == null ? null : page => describeRows(page * pageSize, Math.Min((page + 1) * pageSize, itemCount));
        var pageCount = pageSize <= 0 ? 1 : Math.Max((itemCount + pageSize - 1) / pageSize, 1);
        PageIndex = Math.Clamp(PageIndex, 0, pageCount - 1);
        var isPaged = pageCount > 1;
        var pageStart = isPaged ? PageIndex * pageSize : 0;
        var pageRows = isPaged ? Math.Min(pageSize, itemCount - pageStart) : itemCount;
        var pagerHeight = isPaged ? PagerHeight() : 0f;

        using (var listChild = ImRaii.Child(listId, new Vector2(PlayerListLayout.PanelWidth, -pagerHeight), true, ImGuiWindowFlags.HorizontalScrollbar))
        {
            if (listChild.Success)
            {
                drawRows(pageStart, pageRows);
            }
        }

        if (isPaged)
        {
            DrawMeasuredPager(pageCount);
        }
    }

    public void ApplyPendingScroll(float rowHeight)
    {
        if (PendingScrollIndex is not { } rowIndex || rowHeight <= 0)
        {
            return;
        }

        ImGui.SetScrollY(rowIndex * rowHeight);
        PendingScrollIndex = null;
    }

    private float PagerHeight() =>
        MeasuredPagerHeight > 0f ? MeasuredPagerHeight : ImGui.GetFrameHeightWithSpacing() * PagerHeightGuess;

    private void DrawMeasuredPager(int pageCount)
    {
        var top = ImGui.GetCursorPosY();
        DrawPager(pageCount);
        MeasuredPagerHeight = ImGui.GetCursorPosY() - top;
    }

    private void GoToPage(int pageIndex)
    {
        PageIndex = pageIndex;
        PendingScrollIndex = 0;
    }

    private void DrawPager(int pageCount)
    {
        var isFirst = PageIndex == 0;
        var isLast = PageIndex == pageCount - 1;
        if (DrawPagerButton(FontAwesomeIcon.AngleDoubleLeft, FirstPageTooltip, isFirst))
        {
            GoToPage(0);
        }

        var barMin = ImGui.GetItemRectMin();

        var buttonWidth = ImGui.GetItemRectSize().X;
        ImGui.SameLine();
        if (DrawPagerButton(FontAwesomeIcon.AngleLeft, PreviousPageTooltip, isFirst))
        {
            GoToPage(PageIndex - 1);
        }

        ImGui.SameLine();
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var pickerWidth = ImGui.GetContentRegionAvail().X - (2 * (buttonWidth + spacing));
        DrawPagePicker(pickerWidth);

        ImGui.SameLine();
        if (DrawPagerButton(FontAwesomeIcon.AngleRight, NextPageTooltip, isLast))
        {
            GoToPage(PageIndex + 1);
        }

        ImGui.SameLine();
        if (DrawPagerButton(FontAwesomeIcon.AngleDoubleRight, LastPageTooltip, isLast))
        {
            GoToPage(pageCount - 1);
        }

        DrawPageList(pageCount, barMin, ImGui.GetItemRectMax());
    }

    private void DrawPagePicker(float width)
    {
        bool clicked;
        using (ImRaii.PushId(PageListId))
        {
            clicked = GlassControls.Button(PageLabel(PageIndex), width / ImGuiHelpers.GlobalScale);
        }

        if (!clicked)
        {
            return;
        }

        ImGui.OpenPopup(PageListId);
        IsPageListOpening = true;
    }

    private void DrawPageList(int pageCount, Vector2 barMin, Vector2 barMax)
    {
        var width = barMax.X - barMin.X;
        ImGui.SetNextWindowPos(new Vector2(barMin.X, barMax.Y), ImGuiCond.Always, new Vector2(0f, 1f));
        ImGui.SetNextWindowSize(new Vector2(width, 0f));
        using var popup = Helper.BeginCardPopup(PageListId);
        if (!popup.Success)
        {
            return;
        }

        var rowHeight = MeasuredPageRowHeight > 0f ? MeasuredPageRowHeight : ImGui.GetFrameHeightWithSpacing();
        var listHeight = Math.Min(pageCount * rowHeight, MaxPageListHeight * ImGuiHelpers.GlobalScale);
        using var list = ImRaii.Child($"{listId}PageRows", new Vector2(-1f, listHeight), false);
        if (!list.Success)
        {
            return;
        }

        for (var page = 0; page < pageCount; page++)
        {
            var rowTop = ImGui.GetCursorPosY();
            if (Gw.Row(PageLabel(page), default, default, null, null, false, default))
            {
                GoToPage(page);
                ImGui.CloseCurrentPopup();
            }

            MeasuredPageRowHeight = ImGui.GetCursorPosY() - rowTop;
            if (page == PageIndex && IsPageListOpening)
            {
                ImGui.SetScrollHereY();
            }
        }

        IsPageListOpening = false;
    }

    private string PageLabel(int pageIndex) =>
        Description(pageIndex) is { } description ? $"{PageNumber(pageIndex)}  ({description})" : PageNumber(pageIndex);

    private string? Description(int pageIndex)
    {
        if (DescribePage == null)
        {
            return null;
        }

        if (Environment.TickCount64 - DescribedAt > DescriptionLifetimeMs)
        {
            PageDescriptions.Clear();
            DescribedAt = Environment.TickCount64;
        }

        if (!PageDescriptions.TryGetValue(pageIndex, out var description))
        {
            PageDescriptions[pageIndex] = description = DescribePage(pageIndex);
        }

        return description;
    }

    private static string PageNumber(int pageIndex) => (pageIndex + 1).ToString(CultureInfo.CurrentCulture);

    private static bool DrawPagerButton(FontAwesomeIcon icon, string tooltip, bool isDisabled)
    {
        using var disabled = ImRaii.Disabled(isDisabled);
        return GlassControls.IconButton(icon, ButtonStyle.Default, ButtonSize.Regular, tooltip) && !isDisabled;
    }

    #endregion
}
