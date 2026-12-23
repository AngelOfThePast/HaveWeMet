using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public static class CenteredPopup
{
    #region Drawing

    public static ImRaii.PopupDisposable Begin(string popup_id, float popup_width)
    {
        var viewport = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(viewport.Pos + (viewport.Size / 2f), ImGuiCond.Appearing, new Vector2(0.5f, 0.5f));
        ImGui.SetNextWindowSize(new Vector2(popup_width * ImGuiHelpers.GlobalScale, 0f));
        return ImRaii.PopupModal(popup_id, ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize);
    }

    #endregion
}
