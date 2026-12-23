using System;
using System.Text;
using Dalamud.Bindings.ImGui;
using System.Numerics;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public static class WrappingTextBox
{
    #region Fields

    public const int MaxLength = 65535;
    private const char Space = ' ';
    private const byte NewLine = (byte)'\n';
    private const float WrapMarginLines = 1.5f;

    #endregion

    #region Properties

    private static float WrapWidth { get; set; }

    #endregion

    #region Drawing

    public static bool Draw(ref string typed_text, string hint, int min_lines)
    {
        var style = ImGui.GetStyle();
        WrapWidth = ImGui.GetContentRegionAvail().X - (style.FramePadding.X * 2) - style.ScrollbarSize - (ImGui.GetTextLineHeight() * WrapMarginLines);
        var lines = Math.Max((int)((ImGui.GetContentRegionAvail().Y - (style.FramePadding.Y * 2)) / ImGui.GetTextLineHeight()), min_lines);
        var look = Plugin.Glass.Look;
        var boxSize = new Vector2(ImGui.GetContentRegionAvail().X, (lines * ImGui.GetTextLineHeight()) + (style.FramePadding.Y * 2));
        var min = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(min, min + boxSize, look.Fill.ToAbgr(), look.RadiusMedium);
        bool isChanged;
        using (ImRaii.PushColor(ImGuiCol.FrameBg, 0u).Push(ImGuiCol.FrameBgHovered, 0u).Push(ImGuiCol.FrameBgActive, 0u))
        {
            isChanged = ImGui.InputTextMultiline("###WrappingText", ref typed_text, MaxLength, boxSize, ImGuiInputTextFlags.CallbackEdit, Wrap);
        }

        var border = ImGui.IsItemActive() ? look.Accent : look.Separator;
        drawList.AddRect(min, min + boxSize, border.ToAbgr(), look.RadiusMedium);
        if (typed_text.Length == 0 && !ImGui.IsItemActive())
        {
            drawList.AddText(min + style.FramePadding, ImGui.GetColorU32(ImGuiCol.TextDisabled), hint);
        }

        return isChanged;
    }

    private static unsafe int Wrap(scoped ref ImGuiInputTextCallbackData callback_data)
    {
        var bytes = new ReadOnlySpan<byte>(callback_data.Buf, callback_data.BufTextLen);
        var cursor = callback_data.CursorPos;
        var lineStart = bytes[..cursor].LastIndexOf(NewLine) + 1;
        var line = Encoding.UTF8.GetString(bytes[lineStart..cursor]);
        if (ImGui.CalcTextSize(line).X <= WrapWidth)
        {
            return 0;
        }

        var lastSpace = line.LastIndexOf(Space);
        if (lastSpace <= 0)
        {
            return 0;
        }

        callback_data.Buf[lineStart + Encoding.UTF8.GetByteCount(line.AsSpan(0, lastSpace))] = NewLine;
        callback_data.BufDirty = 1;
        return 0;
    }

    #endregion
}
