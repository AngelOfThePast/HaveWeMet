using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;

namespace HaveWeMet.Windows.Components;

public static class WarningBox
{
    private const float Padding = 12f;
    private const float Rounding = 8f;
    private static readonly Vector4 Background = new(0f, 0f, 0f, 1f);

    public static void Draw(string title, string text)
    {
        var padding = Padding * ImGuiHelpers.GlobalScale;
        var width = ImGui.GetContentRegionAvail().X;
        var min = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        drawList.ChannelsSplit(2);
        drawList.ChannelsSetCurrent(1);

        var top = min.Y + padding;
        using (Plugin.Fonts.BannerTitle.Push())
            top = DrawCentered(drawList, [title], min.X, width, top);

        using (Plugin.Fonts.PlayerList.Push())
            top = DrawCentered(drawList, Wrap(text, width - padding * 2), min.X, width, top);

        var height = top - min.Y + padding;
        drawList.ChannelsSetCurrent(0);
        drawList.AddRectFilled(min, min + new Vector2(width, height), ImGui.GetColorU32(Background), Rounding * ImGuiHelpers.GlobalScale);
        drawList.ChannelsMerge();
        ImGui.Dummy(new Vector2(width, height));
    }

    private static float DrawCentered(ImDrawListPtr drawList, List<string> lines, float left, float width, float top)
    {
        var textColor = ImGui.GetColorU32(ImGuiColors.DalamudYellow);
        var lineHeight = ImGui.GetTextLineHeightWithSpacing();
        foreach (var line in lines)
        {
            var lineWidth = ImGui.CalcTextSize(line).X;
            drawList.AddText(new Vector2(left + (width - lineWidth) / 2, top), textColor, line);
            top += lineHeight;
        }

        return top;
    }

    private static List<string> Wrap(string text, float maxWidth)
    {
        var lines = new List<string>();
        var line = string.Empty;
        foreach (var word in text.Split(' '))
        {
            var candidate = line.Length == 0 ? word : $"{line} {word}";
            if (line.Length > 0 && ImGui.CalcTextSize(candidate).X > maxWidth)
            {
                lines.Add(line);
                line = word;
                continue;
            }

            line = candidate;
        }

        if (line.Length > 0)
            lines.Add(line);
        return lines;
    }
}
