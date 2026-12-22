using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace HaveWeMet;

public static class PanelDivider
{
    #region Fields

    private const float LineThickness = 1f;

    #endregion

    #region Methods

    public static void Draw(PluginConfig config)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var grabWidth = ImGui.GetStyle().ItemSpacing.X;

        ImGui.SameLine(0, 0);
        var maxGrowth = (ImGui.GetContentRegionAvail().X - grabWidth - (PlayerListLayout.MinimumRightPanelWidth * scale)) / scale;
        var min = ImGui.GetCursorScreenPos();
        var grabSize = new Vector2(grabWidth, ImGui.GetContentRegionAvail().Y);
        var hasRoom = grabSize.X > 0f &&
                      grabSize.Y > 0f;
        if (!hasRoom)
        {
            return;
        }

        ImGui.InvisibleButton("###PanelDivider", grabSize);

        var isActive = ImGui.IsItemActive();
        var isHovered = ImGui.IsItemHovered();
        if (isActive || isHovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeEw);
        }

        if (isActive || isHovered)
        {
            var colorId = isActive ? ImGuiCol.SeparatorActive : ImGuiCol.SeparatorHovered;
            var x = min.X + (grabSize.X / 2f);
            ImGui.GetWindowDrawList().AddLine(new Vector2(x, min.Y), new Vector2(x, min.Y + grabSize.Y), ImGui.GetColorU32(colorId), LineThickness * ImGuiHelpers.GlobalScale);
        }

        if (isActive)
        {
            var delta = ImGui.GetIO().MouseDelta.X / scale;
            if (delta != 0f)
            {
                var largest = Math.Max(PlayerListLayout.MinimumPanelWidth, config.LeftPanelWidth + maxGrowth);
                config.LeftPanelWidth = Math.Clamp(config.LeftPanelWidth + delta, PlayerListLayout.MinimumPanelWidth, largest);
            }
        }

        if (ImGui.IsItemDeactivated())
        {
            ServiceContext.ConfigService.SaveConfig(config);
        }

        ImGui.SameLine(0, 0);
    }

    #endregion
}
