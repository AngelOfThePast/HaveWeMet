using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;

namespace HaveWeMet;

public readonly struct CardPopup : IDisposable
{
    #region Fields

    private const int PushedColorCount = 2;

    #endregion

    #region Properties

    public bool Success { get; }

    #endregion

    #region Constructors

    private CardPopup(bool is_open)
    {
        this.Success = is_open;
    }

    #endregion

    #region Drawing

    public static CardPopup Begin(string popup_id)
    {
        ImGui.PushStyleColor(ImGuiCol.PopupBg, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.Border, Vector4.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        var isOpen = ImGui.BeginPopup(popup_id);
        if (isOpen)
        {
            Gw.BeginCard(0f, null);
        }

        return new CardPopup(isOpen);
    }

    public void Dispose()
    {
        if (this.Success)
        {
            Gw.EndCard();
            ImGui.EndPopup();
        }

        ImGui.PopStyleVar();
        ImGui.PopStyleColor(PushedColorCount);
    }

    #endregion
}
