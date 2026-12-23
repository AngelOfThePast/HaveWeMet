using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public class ScrollingList<T>
{
    #region Properties

    private string ListId { get; }
    private ScrollingListRow<T> Row { get; }

    public ListPager Pager { get; }

    #endregion

    #region Constructors

    public ScrollingList(string list_id, ScrollingListRow<T> row)
    {
        this.ListId = list_id;
        this.Row = row;
        this.Pager = new ListPager(list_id);
    }

    #endregion

    #region Drawing

    public void Draw(IReadOnlyList<T> items, int page_size = 0, string empty_text = "", Func<int, int, string?>? describe_rows = null)
    {
        this.Draw(items.Count, (start, end) => items.Take(start..end).ToList(), page_size, empty_text, describe_rows);
    }

    public void Draw(int item_count, Func<int, int, IReadOnlyList<T>> items_between, int page_size, string empty_text = "", Func<int, int, string?>? describe_rows = null)
    {
        this.Pager.DrawList(item_count, page_size, (pageStart, rowCount) => this.DrawRows(items_between, pageStart, rowCount, empty_text), describe_rows);
    }

    private void DrawRows(Func<int, int, IReadOnlyList<T>> items_between, int page_start, int row_count, string empty_text)
    {
        if (row_count == 0)
        {
            ImGui.TextUnformatted(empty_text);
            return;
        }

        using var clipper = new ListClipper(row_count);
        while (clipper.Step())
        {
            this.Pager.ApplyPendingScroll(clipper.ItemsHeight);
            var items = items_between(page_start + clipper.DisplayStart, page_start + clipper.DisplayEnd);
            if (items.Count == 0)
            {
                ImGui.TextUnformatted(string.Empty);
            }

            for (var i = 0; i < items.Count; i++)
            {
                if (i > 0)
                {
                    this.Row.DrawBetween?.Invoke(items[i - 1], items[i]);
                }

                this.DrawRow(items[i]);
            }
        }
    }

    private void DrawRow(T item)
    {
        var rowId = $"{this.ListId}_{this.Row.Key(item)}";
        var rowStart = ImGui.GetCursorScreenPos();
        if (ImGui.Selectable(rowId, this.Row.IsSelected(item), ImGuiSelectableFlags.None, new Vector2(RowWidth(), this.Row.Height(item))))
        {
            this.Row.OnClicked(item);
        }

        var menuId = $"{rowId}_Menu";
        if (this.Row.DrawMenu != null)
        {
            GlassMenu.OpenOnRightClick(menuId);
        }

        var nextRowStart = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(rowStart);
        this.Row.Draw(item);
        ImGui.SetCursorScreenPos(nextRowStart);
        this.DrawMenu(menuId, item);
    }

    private void DrawMenu(string menu_id, T item)
    {
        if (this.Row.DrawMenu == null)
        {
            return;
        }

        using var popup = GlassMenu.Begin(menu_id);
        if (popup.Success)
        {
            this.Row.DrawMenu(item);
        }
    }

    #endregion

    #region Layout

    private static float RowWidth()
    {
        var style = ImGui.GetStyle();
        var verticalScrollbarWidth = ImGui.GetScrollMaxY() > 0f ? style.ScrollbarSize : 0f;
        return ImGui.GetWindowWidth() - (style.WindowPadding.X * 2f) - verticalScrollbarWidth + ImGui.GetScrollX();
    }

    #endregion
}

public sealed record ScrollingListRow<T>(Func<T, string> Key, Func<T, bool> IsSelected, Func<T, float> Height, Action<T> Draw, Action<T> OnClicked, Action<T>? DrawMenu = null, Action<T, T>? DrawBetween = null);
