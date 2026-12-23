using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet;

public static class WindowHeader
{
    #region Fields

    private const float DefaultButtonWidth = 34f;
    private const float ButtonGap = 8f;
    private const float TitleSpacing = 10f;
    private const float IconMargin = 4f;
    private const float IconRounding = 7f;
    private const string IconResource = "HaveWeMet.Frontend.Resources.Icons.WindowHeaderIcon.png";
    private const float BottomSpacing = 4f;
    private const float SeparatorAlpha = 0.6f;

    #endregion

    #region Properties

    private static float MeasuredTitleHeight { get; set; }
    private static float MeasuredButtonHeight { get; set; }
    private static float MeasuredButtonWidth { get; set; }
    private static float MeasuredRowBottom { get; set; }

    #endregion

    #region Drawing

    public static HeaderAction Draw(string title, bool is_minimized, out float row_bottom)
    {
        var rowTop = ImGui.GetCursorPosY();
        var rowHeight = Math.Max(MeasuredTitleHeight, MeasuredButtonHeight);

        var scale = ImGuiHelpers.GlobalScale;
        var margin = IconMargin * scale;
        var iconSize = Math.Max(0f, MeasuredRowBottom - (margin * 2f));

        var windowMin = ImGui.GetWindowPos();
        var min = windowMin + new Vector2(margin, margin);
        var max = min + new Vector2(iconSize, iconSize);
        var texture = Plugin.TextureProvider.GetFromManifestResource(typeof(WindowHeader).Assembly, IconResource).GetWrapOrEmpty();
        var drawList = ImGui.GetWindowDrawList();

        drawList.PushClipRect(windowMin, windowMin + ImGui.GetWindowSize());
        drawList.AddImageRounded(texture.Handle, min, max, Vector2.Zero, Vector2.One, uint.MaxValue, IconRounding * scale);
        drawList.PopClipRect();

        var titleX = margin + iconSize + (TitleSpacing * scale);
        ImGui.SetCursorPos(new Vector2(titleX, rowTop + ((rowHeight - MeasuredTitleHeight) / 2f)));
        Gw.Text(title, TextRole.LargeTitle);
        MeasuredTitleHeight = ImGui.GetItemRectSize().Y;

        var action = DrawButtons(is_minimized, rowTop, rowHeight);
        row_bottom = ImGui.GetCursorPosY();
        MeasuredRowBottom = row_bottom;

        if (!is_minimized)
        {
            var start = ImGui.GetCursorScreenPos();
            var end = new Vector2(start.X + ImGui.GetContentRegionAvail().X, start.Y);
            var color = Plugin.Glass.Look.Separator.WithAlpha(SeparatorAlpha).ToAbgr();
            drawList.AddLine(start, end, color, 1f);
            ImGuiHelpers.ScaledDummy(BottomSpacing);
        }

        return action;
    }

    private static HeaderAction DrawButtons(bool is_minimized, float row_top, float row_height)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var buttonWidth = MeasuredButtonWidth > 0f ? MeasuredButtonWidth : DefaultButtonWidth * scale;
        var buttonY = row_top + ((row_height - MeasuredButtonHeight) / 2f);
        var closeX = ImGui.GetContentRegionMax().X - buttonWidth;
        var minimizeX = closeX - (ButtonGap * scale) - buttonWidth;
        var action = HeaderAction.None;

        ImGui.SetCursorPos(new Vector2(minimizeX, buttonY));
        var chevron = is_minimized ? FontAwesomeIcon.ChevronDown : FontAwesomeIcon.ChevronUp;
        if (GlassControls.IconButton(chevron, ButtonStyle.Default, ButtonSize.Regular, is_minimized ? Language.Expand : Language.Minimize))
        {
            action = HeaderAction.ToggleMinimize;
        }

        ImGui.SetCursorPos(new Vector2(closeX, buttonY));
        if (GlassControls.IconButton(FontAwesomeIcon.Times, ButtonStyle.Default, ButtonSize.Regular, Language.Close))
        {
            action = HeaderAction.Close;
        }

        var buttonSize = ImGui.GetItemRectSize();
        MeasuredButtonWidth = buttonSize.X;
        MeasuredButtonHeight = buttonSize.Y;
        return action;
    }

    #endregion
}

public enum HeaderAction
{
    None,
    ToggleMinimize,
    Close,
}
