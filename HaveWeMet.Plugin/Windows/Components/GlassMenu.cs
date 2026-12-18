using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Glasswork.Backend;

namespace HaveWeMet;

public static class GlassMenu
{
    #region Fields

    private const float Width = 220f;

    #endregion

    #region Methods

    public static void OpenOnRightClick(string popup_id)
    {
        if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
        {
            ImGui.OpenPopup(popup_id);
        }
    }

    public static Helper.CardPopupScope Begin(string popup_id)
    {
        ImGui.SetNextWindowSize(new Vector2(Width * ImGuiHelpers.GlobalScale, 0f));
        return Helper.BeginCardPopup(popup_id);
    }

    public static bool Item(string label, FontAwesomeIcon icon)
    {
        return Helper.CardMenuItem(label, icon);
    }

    public static bool Submenu(string label, FontAwesomeIcon icon, string popup_id)
    {
        var clicked = Gw.Row(label, default, default, icon.ToIconString(), null, true, default);
        if (clicked)
        {
            ImGui.OpenPopup(popup_id);
        }

        return clicked;
    }

    public static bool CheckItem(string label, bool is_checked)
    {
        return Gw.Row(label, default, default, (is_checked ? FontAwesomeIcon.CheckSquare : FontAwesomeIcon.Square).ToIconString(), null, false, default);
    }

    #endregion
}
