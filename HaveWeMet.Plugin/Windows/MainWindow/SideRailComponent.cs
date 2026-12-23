using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;

namespace HaveWeMet;

public class SideRailComponent : ComponentBase
{
    #region Fields

    private const float DefaultButtonWidth = 34f;

    #endregion

    #region Properties

    private Action<MainListMode> OnModeSelected { get; }
    private Action OnSettingsSelected { get; }
    private float ButtonWidth { get; set; }

    private bool IsSettingsOpen => this.Config.PanelType == PanelType.Settings;

    #endregion

    #region Constructors

    public SideRailComponent(Action<MainListMode> on_mode_selected, Action on_settings_selected)
    {
        this.OnSettingsSelected = on_settings_selected;
        this.OnModeSelected = on_mode_selected;
    }

    #endregion

    #region Drawing

    public override void Draw()
    {
        using var rail = ImRaii.Child("###SideRail", new Vector2(PlayerListLayout.RailWidth * ImGuiHelpers.GlobalScale, 0), false);
        if (!rail.Success)
        {
            return;
        }

        this.DrawModeButton(MainListMode.Players, FontAwesomeIcon.Users, Language.Players);
        this.DrawModeButton(MainListMode.Encounters, FontAwesomeIcon.Trophy, Language.Encounters);
        this.DrawModeButton(MainListMode.Overworld, FontAwesomeIcon.Map, Language.Overworld);
        this.DrawModeButton(MainListMode.Characters, FontAwesomeIcon.IdBadge, Language.MyCharacters);

        this.CenterInRail();
        if (GlassControls.IconButton(FontAwesomeIcon.Cog, StyleFor(this.IsSettingsOpen), ButtonSize.Regular, Language.Settings))
        {
            this.OnSettingsSelected();
        }

        this.ButtonWidth = ImGui.GetItemRectSize().X;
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

    private static ButtonStyle StyleFor(bool is_active) => is_active ? ButtonStyle.Prominent : ButtonStyle.Default;

    #endregion

    #region Layout

    private void CenterInRail()
    {
        var scale = ImGuiHelpers.GlobalScale;
        var buttonWidth = this.ButtonWidth > 0f ? this.ButtonWidth : DefaultButtonWidth * scale;
        ImGui.SetCursorPosX(Math.Max(((PlayerListLayout.RailWidth * scale) - buttonWidth) / 2f, 0f));
    }

    #endregion
}
