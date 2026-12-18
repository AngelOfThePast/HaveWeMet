using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;

namespace HaveWeMet;

public class SideRailComponent : ViewComponent
{
    #region Fields

    private readonly Action<MainListMode> OnModeSelected;
    private readonly Action OnSettingsSelected;
    private const string PlayersTooltip = "Players";
    private const string EncountersTooltip = "Encounters";
    private const string OverworldTooltip = "Overworld";
    private const string CharactersTooltip = "My Characters";
    private const string SettingsTooltip = "Settings";
    private const float DefaultButtonWidth = 34f;
    private float ButtonWidth;

    #endregion

    #region Properties

    private bool IsSettingsOpen => this.Config.PanelType == PanelType.Settings;

    #endregion

    #region Constructors

    public SideRailComponent(Action<MainListMode> on_mode_selected, Action on_settings_selected)
    {
        this.OnSettingsSelected = on_settings_selected;
        this.OnModeSelected = on_mode_selected;
    }

    #endregion

    #region Methods

    public override void Draw()
    {
        using var rail = ImRaii.Child("###SideRail", new Vector2(PlayerListLayout.RailWidth * ImGuiHelpers.GlobalScale, 0), false);
        if (!rail.Success)
        {
            return;
        }

        this.DrawModeButton(MainListMode.Players, FontAwesomeIcon.Users, PlayersTooltip);
        this.DrawModeButton(MainListMode.Encounters, FontAwesomeIcon.Trophy, EncountersTooltip);
        this.DrawModeButton(MainListMode.Overworld, FontAwesomeIcon.Map, OverworldTooltip);
        this.DrawModeButton(MainListMode.Characters, FontAwesomeIcon.IdBadge, CharactersTooltip);
        this.DrawSettingsButton();
    }

    private void DrawModeButton(MainListMode mode, FontAwesomeIcon icon, string tooltip)
    {
        var isActive = !this.IsSettingsOpen &&
                       this.Config.MainListMode == mode;
        this.CenterInRail();
        if (GlassControls.IconButton(icon, StyleFor(isActive), ButtonSize.Regular, tooltip))
        {
            this.OnModeSelected(mode);
        }

        this.ButtonWidth = ImGui.GetItemRectSize().X;
    }

    private void DrawSettingsButton()
    {
        this.CenterInRail();
        if (GlassControls.IconButton(FontAwesomeIcon.Cog, StyleFor(this.IsSettingsOpen), ButtonSize.Regular, SettingsTooltip))
        {
            this.OnSettingsSelected();
        }

        this.ButtonWidth = ImGui.GetItemRectSize().X;
    }

    private void CenterInRail()
    {
        var scale = ImGuiHelpers.GlobalScale;
        var width = this.ButtonWidth > 0f ? this.ButtonWidth : DefaultButtonWidth * scale;
        var offset = Math.Max((PlayerListLayout.RailWidth * scale - width) / 2f, 0f);
        ImGui.SetCursorPosX(offset);
    }

    private static ButtonStyle StyleFor(bool is_active)
    {
        return is_active ? ButtonStyle.Prominent : ButtonStyle.Default;
    }

    #endregion
}
