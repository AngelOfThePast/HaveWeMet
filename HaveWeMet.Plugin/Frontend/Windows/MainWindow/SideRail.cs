using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;

namespace HaveWeMet;

public class SideRail : ScreenBase
{
    #region Fields

    private const float DefaultButtonWidth = 34f;

    #endregion

    #region Properties

    private ListPane ListPane { get; }
    private float ButtonWidth { get; set; }

    #endregion

    #region Constructors

    public SideRail(ListPane list_pane)
    {
        this.ListPane = list_pane;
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

        this.DrawListButton(this.ListPane.PlayerList, FontAwesomeIcon.Users, Language.Players);
        this.DrawListButton(this.ListPane.EncounterList, FontAwesomeIcon.Trophy, Language.Encounters);
        this.DrawListButton(this.ListPane.OverworldList, FontAwesomeIcon.Map, Language.Overworld);
        this.DrawListButton(this.ListPane.CharacterList, FontAwesomeIcon.IdBadge, Language.MyCharacters);
        if (this.IsButtonClicked(this.ListPane.SettingsList, FontAwesomeIcon.Cog, Language.Settings))
        {
            this.ListPane.ShowSettings();
        }
    }

    private void DrawListButton(ListPageBase opened_page, FontAwesomeIcon icon, string tooltip)
    {
        if (this.IsButtonClicked(opened_page, icon, tooltip))
        {
            this.ListPane.Show(opened_page);
        }
    }

    private bool IsButtonClicked(ScreenBase opened_page, FontAwesomeIcon icon, string tooltip)
    {
        this.CenterInRail();
        var isClicked = GlassControls.IconButton(icon, this.ListPane.ShownPage == opened_page ? ButtonStyle.Prominent : ButtonStyle.Default, ButtonSize.Regular, tooltip);
        this.ButtonWidth = ImGui.GetItemRectSize().X;
        return isClicked;
    }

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
