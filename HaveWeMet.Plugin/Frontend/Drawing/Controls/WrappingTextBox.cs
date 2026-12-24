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
    private const char NewLine = '\n';
    private const float WrapMarginLines = 1.5f;

    #endregion

    #region Properties

    private static float WrapWidth { get; set; }
    private static float LastWrapWidth { get; set; }
    private static string LastText { get; set; } = string.Empty;
    private static string LastWrappedText { get; set; } = string.Empty;

    #endregion

    #region Drawing

    public static bool Draw(ref string typed_text, string hint, int min_lines)
    {
        var style = ImGui.GetStyle();
        WrapWidth = ImGui.GetContentRegionAvail().X - (style.FramePadding.X * 2) - style.ScrollbarSize - (ImGui.GetTextLineHeight() * WrapMarginLines);
        var lines = Math.Max((int)((ImGui.GetContentRegionAvail().Y - (style.FramePadding.Y * 2)) / ImGui.GetTextLineHeight()), min_lines);
        typed_text = Wrapped(typed_text);
        var look = Plugin.Glass.Look;
        var boxSize = new Vector2(ImGui.GetContentRegionAvail().X, (lines * ImGui.GetTextLineHeight()) + (style.FramePadding.Y * 2));
        var min = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(min, min + boxSize, look.Fill.ToAbgr(), look.RadiusMedium);
        bool isChanged;
        using (ImRaii.PushColor(ImGuiCol.FrameBg, 0u).Push(ImGuiCol.FrameBgHovered, 0u).Push(ImGuiCol.FrameBgActive, 0u))
        {
            isChanged = ImGui.InputTextMultiline("###WrappingText", ref typed_text, MaxLength, boxSize, ImGuiInputTextFlags.CallbackEdit, WrapWhileTyping);
        }

        var border = ImGui.IsItemActive() ? look.Accent : look.Separator;
        drawList.AddRect(min, min + boxSize, border.ToAbgr(), look.RadiusMedium);
        if (typed_text.Length == 0 && !ImGui.IsItemActive())
        {
            drawList.AddText(min + style.FramePadding, ImGui.GetColorU32(ImGuiCol.TextDisabled), hint);
        }

        return isChanged;
    }

    private static unsafe int WrapWhileTyping(scoped ref ImGuiInputTextCallbackData callback_data)
    {
        var bytes = new Span<byte>(callback_data.Buf, callback_data.BufTextLen);
        var text = Encoding.UTF8.GetString(bytes);
        var wrappedText = Wrapped(text);
        if (wrappedText != text && Encoding.UTF8.GetByteCount(wrappedText) == bytes.Length)
        {
            Encoding.UTF8.GetBytes(wrappedText, bytes);
            callback_data.BufDirty = 1;
        }

        return 0;
    }

    #endregion

    #region Layout

    private static string Wrapped(string text)
    {
        if (text != LastText || WrapWidth != LastWrapWidth)
        {
            LastWrappedText = BreakLongLines(text);
            LastText = text;
            LastWrapWidth = WrapWidth;
        }

        return LastWrappedText;
    }

    // Only ever turns a space into a line break, so the text keeps its length and the cursor stays where it was.
    private static string BreakLongLines(string text)
    {
        var characters = text.ToCharArray();
        var lineStart = 0;
        var lastSpace = -1;
        for (var index = 0; index <= characters.Length; index++)
        {
            var isEnd = index == characters.Length || characters[index] == NewLine;
            if (!isEnd && characters[index] != Space)
            {
                continue;
            }

            if (lastSpace > lineStart && ImGui.CalcTextSize(text[lineStart..index]).X > WrapWidth)
            {
                characters[lastSpace] = NewLine;
                lineStart = lastSpace + 1;
            }

            lastSpace = index;
            if (isEnd)
            {
                lineStart = index + 1;
            }
        }

        return new string(characters);
    }

    #endregion
}
