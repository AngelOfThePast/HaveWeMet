using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace HaveWeMet;

public class DragToReorder
{
    #region Fields

    private const float DropLineThickness = 2f;
    private const int NotDragging = -1;

    #endregion

    #region Properties

    private List<float> RowTops { get; } = [];
    private int DraggingIndex { get; set; } = NotDragging;

    public bool IsDragging => this.DraggingIndex != NotDragging;

    #endregion

    #region Drawing

    public void BeginList() => this.RowTops.Clear();

    public void AddRow() => this.RowTops.Add(ImGui.GetCursorScreenPos().Y);

    public void UseLastItemAsGrip(int index)
    {
        if (ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left))
        {
            this.DraggingIndex = index;
        }
    }

    public (int From, int To)? EndList(Vector2 list_end, float list_width)
    {
        if (!this.IsDragging)
        {
            return null;
        }

        var dropIndex = this.DropIndex(ImGui.GetMousePos().Y, list_end.Y);
        if (ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            var lineStart = new Vector2(list_end.X, this.EdgeBefore(dropIndex, list_end.Y));
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeNs);
            ImGui.GetForegroundDrawList().AddLine(lineStart, lineStart + new Vector2(list_width, 0f), Plugin.Glass.Look.Accent.ToAbgr(), DropLineThickness * ImGuiHelpers.GlobalScale);
            return null;
        }

        var from = this.DraggingIndex;
        var to = dropIndex > from ? dropIndex - 1 : dropIndex;
        this.DraggingIndex = NotDragging;
        return to == from || from >= this.RowTops.Count ? null : (from, to);
    }

    #endregion

    #region Layout

    private int DropIndex(float mouse_y, float list_bottom)
    {
        var dropIndex = 0;
        for (var index = 0; index < this.RowTops.Count; index++)
        {
            if (mouse_y > (this.RowTops[index] + this.EdgeBefore(index + 1, list_bottom)) / 2f)
            {
                dropIndex = index + 1;
            }
        }

        return dropIndex;
    }

    private float EdgeBefore(int index, float list_bottom)
    {
        return index < this.RowTops.Count ? this.RowTops[index] : list_bottom;
    }

    #endregion
}
