using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using HaveWeMet.Domain;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Main.Components;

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
        var size = new Vector2(grabWidth, ImGui.GetContentRegionAvail().Y);
        var hasRoom = size.X > 0f && size.Y > 0f;
        if (!hasRoom)
        {
            return;
        }

        ImGui.InvisibleButton("###PanelDivider", size);

        var isActive = ImGui.IsItemActive();
        var isHovered = ImGui.IsItemHovered();
        if (isActive || isHovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeEw);
        }

        DrawLine(min, size, isActive, isHovered);

        if (isActive)
        {
            Resize(config, ImGui.GetIO().MouseDelta.X / scale, maxGrowth);
        }

        if (ImGui.IsItemDeactivated())
        {
            ServiceContext.ConfigService.SaveConfig(config);
        }

        ImGui.SameLine(0, 0);
    }

    private static void Resize(PluginConfig config, float delta, float maxGrowth)
    {
        if (delta == 0f)
        {
            return;
        }

        var largest = Math.Max(PlayerListLayout.MinimumPanelWidth, config.LeftPanelWidth + maxGrowth);
        config.LeftPanelWidth = Math.Clamp(config.LeftPanelWidth + delta, PlayerListLayout.MinimumPanelWidth, largest);
    }

    private static void DrawLine(Vector2 min, Vector2 size, bool isActive, bool isHovered)
    {
        if (!isActive && !isHovered)
        {
            return;
        }

        var colorId = isActive ? ImGuiCol.SeparatorActive : ImGuiCol.SeparatorHovered;
        var x = min.X + (size.X / 2f);
        ImGui.GetWindowDrawList().AddLine(new Vector2(x, min.Y), new Vector2(x, min.Y + size.Y), ImGui.GetColorU32(colorId), LineThickness * ImGuiHelpers.GlobalScale);
    }

    #endregion
}
