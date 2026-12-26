using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public static class ColorPicker
{
    #region Fields

    private const float SwatchInsetShare = 0.2f;
    private const float SwatchRounding = 4f;

    #endregion

    #region Properties

    private static List<(uint ColorId, Vector4 Color)> Choices { get; } = FindDistinctColors();

    #endregion

    #region Drawing

    public static bool DrawButton(string control_id, ref Vector4 color)
    {
        var popupId = $"###{control_id}_ColorPopup";
        if (DrawSwatch($"###{control_id}_ColorButton", color))
        {
            ImGui.OpenPopup(popupId);
        }

        using var popup = ImRaii.Popup(popupId);
        return popup.Success && DrawChoices(popupId, ref color);
    }

    private static bool DrawSwatch(string control_id, Vector4 color)
    {
        var swatchSize = GlassControls.Height;
        var min = ImGui.GetCursorScreenPos();
        var isClicked = GlassControls.SquareButton(control_id, swatchSize);
        var inset = new Vector2(swatchSize * SwatchInsetShare);
        ImGui.GetWindowDrawList().AddRectFilled(min + inset, min + new Vector2(swatchSize) - inset, ImGui.GetColorU32(color), SwatchRounding * Plugin.Glass.Scale);
        return isClicked;
    }

    public static bool DrawPopup(string popup_id, ref Vector4 color)
    {
        using var popup = CardPopup.Begin(popup_id);
        return popup.Success && DrawChoices(popup_id, ref color, ImGui.GetCursorScreenPos().X - ImGui.GetWindowPos().X);
    }

    private static bool DrawChoices(string control_id, ref Vector4 color, float right_padding = 0f)
    {
        var colorsPerLine = (int)Math.Sqrt(Sheets.TextColorLookup.Count);
        var isChosen = false;
        for (var index = 0; index < Choices.Count; index++)
        {
            var (colorId, choiceColor) = Choices[index];
            if (ImGui.ColorButton($"{control_id}_{colorId}", choiceColor))
            {
                color = choiceColor;
                isChosen = true;
                ImGui.CloseCurrentPopup();
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(string.Format(Language.GameColorNumber, colorId));
            }

            var isLastOnLine = (index + 1) % colorsPerLine == 0;
            if (!isLastOnLine)
            {
                ImGui.SameLine();
            }
            else if (index + 1 == colorsPerLine && right_padding > 0f)
            {
                ImGui.SameLine(0f, 0f);
                ImGui.Dummy(new Vector2(right_padding, 1f));
            }
        }

        return isChosen;
    }

    #endregion

    #region Loading

    private static List<(uint ColorId, Vector4 Color)> FindDistinctColors()
    {
        var distinctColors = new List<(uint ColorId, Vector4 Color)>();
        var colorsByHue = Sheets.TextColorLookup.Select(c => (ColorId: c.Value.Id, Color: Sheets.GetUiColorAsVector4(c.Value.Id)))
                                                .OrderBy(c => ColorMath.Hue(c.Color));
        foreach (var choice in colorsByHue)
        {
            if (!distinctColors.Any(d => ColorMath.AreSimilar(d.Color, choice.Color)))
            {
                distinctColors.Add(choice);
            }
        }

        return distinctColors;
    }

    #endregion
}
