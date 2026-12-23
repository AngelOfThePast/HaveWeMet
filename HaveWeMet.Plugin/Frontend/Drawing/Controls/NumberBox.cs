using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public class NumberBox
{
    #region Fields

    private const int MaxDigits = 4;

    #endregion

    #region Properties

    private float BoxWidth { get; }
    private Dictionary<string, string> TypedNumbers { get; } = [];

    #endregion

    #region Constructors

    public NumberBox(float box_width)
    {
        this.BoxWidth = box_width;
    }

    #endregion

    #region Drawing

    public bool Draw(string control_id, ref int edited_number, int lowest, int highest = int.MaxValue)
    {
        using var pushedId = ImRaii.PushId($"{control_id}_Number");
        var savedText = edited_number.ToString(CultureInfo.InvariantCulture);
        var typedText = ImGui.IsAnyItemActive() ? this.TypedNumbers.GetValueOrDefault(control_id, savedText) : savedText;
        ImGui.SetNextItemWidth(this.BoxWidth * ImGuiHelpers.GlobalScale);
        var isChanged = GlassControls.TextField(ref typedText, string.Empty, MaxDigits);
        typedText = new string(typedText.Where(char.IsAsciiDigit)
                                        .ToArray());
        this.TypedNumbers[control_id] = typedText;
        var typedNumber = int.TryParse(typedText, CultureInfo.InvariantCulture, out var typed) ? Math.Clamp(typed, lowest, highest) : lowest;
        if (!isChanged || typedNumber == edited_number)
        {
            return false;
        }

        edited_number = typedNumber;
        return true;
    }

    #endregion
}
