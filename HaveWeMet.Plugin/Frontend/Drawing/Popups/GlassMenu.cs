using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Glasswork.Backend;

namespace HaveWeMet;

public static class GlassMenu
{
    #region Fields

    private const float MenuWidth = 220f;

    #endregion

    #region Drawing

    public static void OpenOnRightClick(string popup_id)
    {
        if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
        {
            ImGui.OpenPopup(popup_id);
        }
    }

    public static CardPopup Begin(string popup_id)
    {
        ImGui.SetNextWindowSize(new Vector2(MenuWidth * ImGuiHelpers.GlobalScale, 0f));
        return CardPopup.Begin(popup_id);
    }

    public static bool Item(string label, FontAwesomeIcon icon)
    {
        var isClicked = Gw.Row(label, default, default, icon.ToIconString(), null, false, default);
        if (isClicked)
        {
            ImGui.CloseCurrentPopup();
        }

        return isClicked;
    }

    public static bool Submenu(string label, FontAwesomeIcon icon, string popup_id)
    {
        var isClicked = Gw.Row(label, default, default, icon.ToIconString(), null, true, default);
        if (isClicked)
        {
            ImGui.OpenPopup(popup_id);
        }

        return isClicked;
    }

    public static bool CheckItem(string label, bool is_checked)
    {
        var icon = is_checked ? FontAwesomeIcon.CheckSquare : FontAwesomeIcon.Square;
        return Gw.Row(label, default, default, icon.ToIconString(), null, false, default);
    }

    #endregion
}
