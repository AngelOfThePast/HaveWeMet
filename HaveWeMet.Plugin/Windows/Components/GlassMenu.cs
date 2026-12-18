using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Glasswork.Backend;

namespace HaveWeMet.Windows.Components;

public static class GlassMenu
{
    #region Fields

    private const float Width = 220f;

    #endregion

    #region Methods

    public static void OpenOnRightClick(string popupId)
    {
        if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
        {
            ImGui.OpenPopup(popupId);
        }
    }

    public static Helper.CardPopupScope Begin(string popupId)
    {
        ImGui.SetNextWindowSize(new Vector2(Width * ImGuiHelpers.GlobalScale, 0f));
        return Helper.BeginCardPopup(popupId);
    }

    public static bool Item(string label, FontAwesomeIcon icon) => Helper.CardMenuItem(label, icon);

    public static bool Submenu(string label, FontAwesomeIcon icon, string popupId)
    {
        var clicked = Gw.Row(label, default, default, icon.ToIconString(), null, true, default);
        if (clicked)
        {
            ImGui.OpenPopup(popupId);
        }

        return clicked;
    }

    public static bool CheckItem(string label, bool isChecked) =>
        Gw.Row(label, default, default, (isChecked ? FontAwesomeIcon.CheckSquare : FontAwesomeIcon.Square).ToIconString(), null, false, default);

    #endregion
}
