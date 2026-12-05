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
    private const float DefaultButtonWidth = 34f;
    private const float ButtonGap = 8f;
    private const float TitleSpacing = 10f;
    private const float IconSize = 30f;
    private const float BottomSpacing = 4f;
    private const float SeparatorAlpha = 0.6f;
    private const string MinimizeTooltip = "Minimize";
    private const string ExpandTooltip = "Expand";
    private const string CloseTooltip = "Close";

    private static float MeasuredTitleHeight;
    private static float MeasuredButtonHeight;
    private static float MeasuredButtonWidth;

    public static HeaderAction Draw(string title, FontAwesomeIcon icon, bool isMinimized, out float rowBottom)
    {
        var iconSize = IconSize * ImGuiHelpers.GlobalScale;
        var rowTop = ImGui.GetCursorPosY();
        var rowHeight = Math.Max(iconSize, Math.Max(MeasuredTitleHeight, MeasuredButtonHeight));

        DrawTitle(title, icon, rowTop, rowHeight);
        var action = DrawButtons(isMinimized, rowTop, rowHeight);
        rowBottom = ImGui.GetCursorPosY();

        if (!isMinimized)
            DrawSeparator();

        return action;
    }

    private static void DrawTitle(string title, FontAwesomeIcon icon, float rowTop, float rowHeight)
    {
        var iconSize = IconSize * ImGuiHelpers.GlobalScale;
        ImGui.SetCursorPosY(rowTop + ((rowHeight - iconSize) / 2f));
        DrawIcon(icon, iconSize);

        ImGui.SameLine(0f, TitleSpacing * ImGuiHelpers.GlobalScale);
        ImGui.SetCursorPosY(rowTop + ((rowHeight - MeasuredTitleHeight) / 2f));
        Gw.Text(title, TextRole.LargeTitle);
        MeasuredTitleHeight = ImGui.GetItemRectSize().Y;
    }

    private static void DrawIcon(FontAwesomeIcon icon, float size)
    {
        var position = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(size, size));
        var color = Plugin.Glass.Look.Accent.ToAbgr();
        ImGui.GetWindowDrawList().AddText(UiBuilder.IconFont, size, position, color, icon.ToIconString());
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
        if (Gw.IconButton(chevron.ToIconString(), ButtonStyle.Default, ButtonSize.Regular, tooltip))
            action = HeaderAction.ToggleMinimize;

        ImGui.SetCursorPos(new Vector2(closeX, buttonY));
        if (Gw.IconButton(FontAwesomeIcon.Times.ToIconString(), ButtonStyle.Default, ButtonSize.Regular, CloseTooltip))
            action = HeaderAction.Close;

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
}
