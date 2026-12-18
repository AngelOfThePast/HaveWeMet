using Dalamud.Bindings.ImGui;

namespace HaveWeMet.Windows.Components;

public static class ScrollingRow
{
    #region Methods

    public static float Width()
    {
        var style = ImGui.GetStyle();
        var verticalScrollbarWidth = ImGui.GetScrollMaxY() > 0f ? style.ScrollbarSize : 0f;
        return ImGui.GetWindowWidth() - (style.WindowPadding.X * 2f) - verticalScrollbarWidth + ImGui.GetScrollX();
    }

    #endregion
}
