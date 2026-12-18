using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet.Windows;

public enum HeaderAction
{
    None,
    ToggleMinimize,
    Close,
}

public static class WindowHeader
{
    #region Fields

    private const float DefaultButtonWidth = 34f;
    private const float ButtonGap = 8f;
    private const float TitleSpacing = 10f;
    private const float IconMargin = 4f;
    private const float IconRounding = 7f;
    private const string IconResource = "HaveWeMet.Resource.HeaderIcon.png";
    private const float BottomSpacing = 4f;
    private const float SeparatorAlpha = 0.6f;
    private const string MinimizeTooltip = "Minimize";
    private const string ExpandTooltip = "Expand";
    private const string CloseTooltip = "Close";
    private static float MeasuredTitleHeight;
    private static float MeasuredButtonHeight;
    private static float MeasuredButtonWidth;
    private static float MeasuredRowBottom;

    #endregion

    #region Methods

    public static HeaderAction Draw(string title, bool isMinimized, out float rowBottom)
    {
        var rowTop = ImGui.GetCursorPosY();
        var rowHeight = Math.Max(MeasuredTitleHeight, MeasuredButtonHeight);

        DrawTitle(title, rowTop, rowHeight);
        var action = DrawButtons(isMinimized, rowTop, rowHeight);
        rowBottom = ImGui.GetCursorPosY();
        MeasuredRowBottom = rowBottom;

        if (!isMinimized)
        {
            DrawSeparator();
        }

        return action;
    }

    private static void DrawTitle(string title, float rowTop, float rowHeight)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var margin = IconMargin * scale;
        var iconSize = Math.Max(0f, MeasuredRowBottom - (margin * 2f));
        DrawIcon(margin, iconSize);

        var titleX = margin + iconSize + (TitleSpacing * scale);
        ImGui.SetCursorPos(new Vector2(titleX, rowTop + ((rowHeight - MeasuredTitleHeight) / 2f)));
        Gw.Text(title, TextRole.LargeTitle);
        MeasuredTitleHeight = ImGui.GetItemRectSize().Y;
    }

    private static void DrawIcon(float margin, float size)
    {
        var windowMin = ImGui.GetWindowPos();
        var min = windowMin + new Vector2(margin, margin);
        var max = min + new Vector2(size, size);
        var texture = Plugin.TextureProvider.GetFromManifestResource(typeof(WindowHeader).Assembly, IconResource).GetWrapOrEmpty();
        var rounding = IconRounding * ImGuiHelpers.GlobalScale;
        var drawList = ImGui.GetWindowDrawList();

        drawList.PushClipRect(windowMin, windowMin + ImGui.GetWindowSize());
        drawList.AddImageRounded(texture.Handle, min, max, Vector2.Zero, Vector2.One, uint.MaxValue, rounding);
        drawList.PopClipRect();
    }

    private static HeaderAction DrawButtons(bool isMinimized, float rowTop, float rowHeight)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var buttonWidth = MeasuredButtonWidth > 0f ? MeasuredButtonWidth : DefaultButtonWidth * scale;
        var buttonY = rowTop + ((rowHeight - MeasuredButtonHeight) / 2f);
        var closeX = ImGui.GetContentRegionMax().X - buttonWidth;
        var minimizeX = closeX - (ButtonGap * scale) - buttonWidth;
        var action = HeaderAction.None;

        ImGui.SetCursorPos(new Vector2(minimizeX, buttonY));
        var chevron = isMinimized ? FontAwesomeIcon.ChevronDown : FontAwesomeIcon.ChevronUp;
        var tooltip = isMinimized ? ExpandTooltip : MinimizeTooltip;
        if (GlassControls.IconButton(chevron, ButtonStyle.Default, ButtonSize.Regular, tooltip))
        {
            action = HeaderAction.ToggleMinimize;
        }

        ImGui.SetCursorPos(new Vector2(closeX, buttonY));
        if (GlassControls.IconButton(FontAwesomeIcon.Times, ButtonStyle.Default, ButtonSize.Regular, CloseTooltip))
        {
            action = HeaderAction.Close;
        }

        var size = ImGui.GetItemRectSize();
        MeasuredButtonWidth = size.X;
        MeasuredButtonHeight = size.Y;
        return action;
    }

    private static void DrawSeparator()
    {
        var start = ImGui.GetCursorScreenPos();
        var end = new Vector2(start.X + ImGui.GetContentRegionAvail().X, start.Y);
        var color = Plugin.Glass.Look.Separator.WithAlpha(SeparatorAlpha).ToAbgr();
        ImGui.GetWindowDrawList().AddLine(start, end, color, 1f);
        ImGuiHelpers.ScaledDummy(BottomSpacing);
    }

    #endregion
}
