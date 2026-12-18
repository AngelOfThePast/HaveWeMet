using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;
using HaveWeMet.Models;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows.Main.Components;

public class SideRailComponent(Action<MainListMode> onModeSelected, Action onSettingsSelected) : ViewComponent
{
    #region Fields

    private const string PlayersTooltip = "Players";
    private const string EncountersTooltip = "Encounters";
    private const string OverworldTooltip = "Overworld";
    private const string CharactersTooltip = "My Characters";
    private const string SettingsTooltip = "Settings";
    private const float DefaultButtonWidth = 34f;
    private float ButtonWidth;

    #endregion

    #region Properties

    private bool IsSettingsOpen => Config.PanelType == PanelType.Settings;

    #endregion

    #region Methods

    public override void Draw()
    {
        using var rail = ImRaii.Child("###SideRail", new Vector2(PlayerListLayout.RailWidth * ImGuiHelpers.GlobalScale, 0), false);
        if (!rail.Success)
        {
            return;
        }

        DrawModeButton(MainListMode.Players, FontAwesomeIcon.Users, PlayersTooltip);
        DrawModeButton(MainListMode.Encounters, FontAwesomeIcon.Trophy, EncountersTooltip);
        DrawModeButton(MainListMode.Overworld, FontAwesomeIcon.Map, OverworldTooltip);
        DrawModeButton(MainListMode.Characters, FontAwesomeIcon.IdBadge, CharactersTooltip);
        DrawSettingsButton();
    }

    private void DrawModeButton(MainListMode mode, FontAwesomeIcon icon, string tooltip)
    {
        var isActive = !IsSettingsOpen && Config.MainListMode == mode;
        CenterInRail();
        if (GlassControls.IconButton(icon, StyleFor(isActive), ButtonSize.Regular, tooltip))
        {
            onModeSelected(mode);
        }

        ButtonWidth = ImGui.GetItemRectSize().X;
    }

    private void DrawSettingsButton()
    {
        CenterInRail();
        if (GlassControls.IconButton(FontAwesomeIcon.Cog, StyleFor(IsSettingsOpen), ButtonSize.Regular, SettingsTooltip))
        {
            onSettingsSelected();
        }

        ButtonWidth = ImGui.GetItemRectSize().X;
    }

    private void CenterInRail()
    {
        var scale = ImGuiHelpers.GlobalScale;
        var width = ButtonWidth > 0f ? ButtonWidth : DefaultButtonWidth * scale;
        var offset = Math.Max((PlayerListLayout.RailWidth * scale - width) / 2f, 0f);
        ImGui.SetCursorPosX(offset);
    }

    private static ButtonStyle StyleFor(bool isActive) => isActive ? ButtonStyle.Prominent : ButtonStyle.Default;

    #endregion
}
