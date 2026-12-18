using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet;

public static partial class Helper
{
    #region Fields

    private const int FillWidth = -1;
    public const float FooterHeight = 44f;
    private const float FooterButtonPadding = 40f;
    private const float ComboChromeWidth = 84f;
    private const float RowLabelGap = 64f;
    private static readonly TextStyle ComboTextStyle = new(TextRole.Body, null);
    private const float StandaloneComboMaxShare = 0.9f;
    private const int DefaultComboWidth = 100;
    private const int SummaryNameCount = 2;
    private const string NothingCheckedText = "None";
    private const string CheckComboPopupId = "##CheckComboPopup";
    private const float CheckComboPopupGap = 4f;
    private const float ChevronHalfWidth = 4f;
    private const float ChevronInset = 16f;
    private const float SwatchInsetShare = 0.2f;
    private const float SwatchRounding = 4f;
    private static readonly Dictionary<string, float> MeasuredFooterWidths = [];

    #endregion

    #region Properties

    /// <summary>
    /// Color picker with popup.
    /// </summary>
    /// <param name="key">primary key.</param>
    /// <param name="colorId">color id.</param>
    /// <param name="color">current color.</param>
    /// <param name="includeLabel">indicator whether to include label.</param>
    /// <returns>indicator whether color changed.</returns>
    public static float ControlHeight => Plugin.Glass.Look.ControlHeight * Plugin.Glass.Scale;

    #endregion

    #region Methods

    /// <summary>
    /// An unformatted version for ImGui.TextColored
    /// </summary>
    /// <param name="color">color to be used</param>
    /// <param name="text">text to display</param>
    public static void TextColored(Vector4 color, string text)
    {
        using (ImRaii.PushColor(ImGuiCol.Text, color))
        {
            ImGui.TextUnformatted(text);
        }
    }

    /// <summary>
    /// An unformatted version for ImGui.TextWrapped
    /// </summary>
    /// <param name="text">text to display</param>
    public static void TextWrapped(string text)
    {
        using (ImRaii.TextWrapPos(0.0f))
        {
            ImGui.TextUnformatted(text);
        }
    }

    /// <summary>
    /// An unformatted version for ImGui.BulletText
    /// </summary>
    /// <param name="text">text to display</param>
    public static void BulletText(string text)
    {
        ImGui.Bullet();
        ImGui.SameLine();
        ImGui.TextUnformatted(text);
    }

    public static void CenterText(string text, float indent = 0.0f)
    {
        indent *= ImGuiHelpers.GlobalScale;
        ImGui.SameLine(((ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize(text).X) * 0.5f) + indent);
        ImGui.TextUnformatted(text);
    }

    /// <summary>
    /// Checkbox with better label and loopable key.
    /// </summary>
    /// <param name="key">localization key.</param>
    /// <param name="boolValue">local value reference.</param>
    /// <returns>Indicator if changed.</returns>
    public static bool Checkbox(string key, ref bool boolValue) =>
        ToggleRow(key, $"##{key}_Checkbox", ref boolValue);

    public static bool Checkbox(string key, string suffix, ref bool boolValue, bool useLabel = true, string? help = null)
    {
        var id = $"##{key}_{suffix}_Checkbox";
        return useLabel ? ToggleRow(key, id, ref boolValue, help) : GlassControls.Toggle(ref boolValue, id);
    }

    public static bool Toggle(string id, ref bool value) => GlassControls.Toggle(ref value, id);

    public static bool GlassSearch(string id, string hint, ref string text, int maxLength)
    {
        ImGui.PushID(id);
        var changed = GlassControls.TextField(ref text, hint, maxLength);
        ImGui.PopID();
        return changed;
    }

    public static float FooterButtonWidth(string label) =>
        MeasuredFooterWidths.TryGetValue(label, out var measured)
            ? measured
            : ImGui.CalcTextSize(label).X + (FooterButtonPadding * ImGuiHelpers.GlobalScale);

    public static bool FooterButton(string label, string tooltip, bool enabled = true, float rightInsetPixels = 0f)
    {
        ImGui.SetCursorPosX(ImGui.GetContentRegionMax().X - rightInsetPixels - FooterButtonWidth(label));
        return DrawFooterButton(label, tooltip, enabled);
    }

    public static bool FooterButtonLeft(string label, string tooltip, bool enabled = true)
    {
        ImGui.SetCursorPosX(ImGui.GetWindowContentRegionMin().X);
        return DrawFooterButton(label, tooltip, enabled);
    }

    public static bool FooterButtonAfter(string label, string tooltip, bool enabled = true)
    {
        ImGui.SameLine();
        return DrawFooterButton(label, tooltip, enabled);
    }

    private static bool DrawFooterButton(string label, string tooltip, bool enabled)
    {
        bool clicked;
        using (ImRaii.Disabled(!enabled))
        {
            clicked = GlassControls.Button(label);
        }

        var isHovered = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled);
        if (!isHovered)
        {
            MeasuredFooterWidths[label] = ImGui.GetItemRectSize().X;
        }

        Gw.TooltipFor(isHovered, tooltip);
        return clicked && enabled;
    }

    public static SettingRowScope BeginSettingRow(string title, string id, string? help = null)
    {
        var rowMin = ImGui.GetCursorScreenPos();
        var rowWidth = ImGui.GetContentRegionAvail().X;
        Gw.BeginRow(title, default, id);
        ImGui.BeginGroup();
        return new SettingRowScope(title, rowMin, rowWidth, help);
    }

    public static void CenterNextWindowOnScreen(float logicalWidth)
    {
        var viewport = ImGui.GetMainViewport();
        var center = viewport.Pos + (viewport.Size * 0.5f);
        ImGui.SetNextWindowPos(center, ImGuiCond.Appearing, new Vector2(0.5f, 0.5f));
        ImGui.SetNextWindowSize(new Vector2(logicalWidth * ImGuiHelpers.GlobalScale, 0f));
    }

    public static CardPopupScope BeginCardPopup(string popupId)
    {
        ImGui.PushStyleColor(ImGuiCol.PopupBg, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.Border, Vector4.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        var isOpen = ImGui.BeginPopup(popupId);
        if (isOpen)
        {
            Gw.BeginCard(0f, null);
        }

        return new CardPopupScope(isOpen);
    }

    private static bool ToggleRow(string title, string id, ref bool value, string? help = null)
    {
        var rowMin = ImGui.GetCursorScreenPos();
        var rowWidth = ImGui.GetContentRegionAvail().X;
        Gw.BeginRow(title, default, id);
        var changed = GlassControls.Toggle(ref value, id);
        Gw.EndRow();
        ShowRowHelp(title, rowMin, rowWidth, help);
        return changed;
    }

    public static void ShowRowHelp(string title, Vector2 rowMin, float rowWidth, string? explicitHelp = null)
    {
        var help = explicitHelp ?? SettingHelp.For(title);
        if (help == null)
        {
            return;
        }

        var rowMax = new Vector2(rowMin.X + rowWidth, ImGui.GetCursorScreenPos().Y);
        Gw.TooltipFor(ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(rowMin, rowMax), help);
    }

    public static string VisibleText(string label)
    {
        var hiddenPartStart = label.IndexOf("##", StringComparison.Ordinal);
        return hiddenPartStart < 0 ? label : label[..hiddenPartStart];
    }

    /// <summary>
    /// Return scaled width for combo boxes.
    /// </summary>
    /// <param name="max">max width.</param>
    /// <returns>width.</returns>
    public static float CalcScaledComboWidth(float max)
    {
        var maxWidth = max * ImGuiHelpers.GlobalScale;
        var relativeWidth = ImGui.GetWindowSize().X / 2;
        return relativeWidth < maxWidth ? relativeWidth : maxWidth;
    }

    /// <summary>
    /// Styled ComboBox with derived and localized options.
    /// </summary>
    /// <typeparam name="T">Enum for combobox list.</typeparam>
    /// <param name="key">primary key.</param>
    /// <param name="value">current selected index value.</param>
    /// <param name="comboWidth">width (default to fill).</param>
    /// <param name="padding">add scaled dummy to top for padding.</param>
    /// <param name="includeLabel">add label.</param>
    /// <returns>indicates if combo value is changed.</returns>
    public static bool Combo<T>(string key, ref T value, int comboWidth = 100, bool padding = true, bool includeLabel = true) where T : IConvertible
    {
        var labels = Enum.GetNames(typeof(T)).Select(Utils.GetLoc).ToArray();

        if (padding)
        {
            ImGuiHelpers.ScaledDummy(1f);
        }

        var label = includeLabel ? key : $"###{key}_Combo";
        var selected = Convert.ToInt32(value);
        if (!GlassCombo(label, ref selected, labels, comboWidth))
        {
            return false;
        }

        value = (T)(object)selected;
        return true;
    }

    /// <summary>
    /// Styled ComboBox with loopable key, showing labels as given.
    /// </summary>
    /// <param name="key">primary key.</param>
    /// <param name="suffix">suffix for key.</param>
    /// <param name="value">current selected index value.</param>
    /// <param name="options">labels to show.</param>
    /// <param name="comboWidth">width (default to fill).</param>
    /// <returns>indicates if combo box value was changed.</returns>
    public static bool Combo(string key, string suffix, ref int value, IEnumerable<string> options, int comboWidth = 100, string? help = null, bool padding = true)
    {
        if (padding)
        {
            ImGuiHelpers.ScaledDummy(1f);
        }

        return GlassCombo($"{key}###{suffix}_Combo", ref value, options.ToArray(), comboWidth, false, help);
    }

    /// <summary>
    /// Localized Action Prompt for Delete/Restore.
    /// </summary>
    /// <typeparam name="T">Item type for action to be performed upon (e.g. delete, restore).</typeparam>
    /// <param name="item">current item being evaluated.</param>
    /// <param name="messageKey">confirmation message key to display.</param>
    /// <param name="request">tuple with action state and instance of item under review.</param>
    public static void Confirm<T>(T item, string messageKey, ref Tuple<ActionRequest, T>? request)
    {
        if (request == null)
        {
            return;
        }

        dynamic newItem = item!;
        dynamic savedItem = request.Item2!;
        if (newItem.Id != savedItem.Id)
        {
            return;
        }

        ImGui.SameLine();
        TextColored(ImGuiColors.DalamudYellow, messageKey);
        ImGui.SameLine();
        if (GlassControls.Button(Language.Cancel))
        {
            request = new Tuple<ActionRequest, T>(ActionRequest.None, request.Item2);
        }

        ImGui.SameLine();
        if (GlassControls.Button(Language.OK))
        {
            request = new Tuple<ActionRequest, T>(ActionRequest.Confirmed, request.Item2);
        }

        ImGui.SetCursorPosY(ImGui.GetCursorPosY() - (5.0f * ImGuiHelpers.GlobalScale));
    }

    /// <summary>
    /// Localized Action Prompt for Delete/Restore.
    /// </summary>
    /// <typeparam name="T">Item type for action to be performed upon (e.g. delete, restore).</typeparam>
    /// <param name="item">current item being evaluated.</param>
    /// <param name="icon">icon char code.</param>
    /// <param name="messageKey">confirmation message key to display.</param>
    /// <param name="request">tuple with action state and instance of item under review.</param>
    public static void Confirm<T>(T item, FontAwesomeIcon icon, string messageKey, ref Tuple<ActionRequest, T>? request)
    {
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            ImGui.TextUnformatted(icon.ToIconString());
            if (ImGui.IsItemClicked())
            {
                request = new Tuple<ActionRequest, T>(ActionRequest.Pending, item);
            }
        }

        if (request != null)
        {
            dynamic newItem = item!;
            dynamic savedItem = request.Item2!;
            if (newItem.Id == savedItem.Id)
            {
                ImGui.SameLine();
                TextColored(ImGuiColors.DalamudYellow, messageKey);
                ImGui.SameLine();
                if (GlassControls.Button(Language.Cancel))
                {
                    request = new Tuple<ActionRequest, T>(ActionRequest.None, request.Item2);
                }

                ImGui.SameLine();
                if (GlassControls.Button(Language.OK))
                {
                    request = new Tuple<ActionRequest, T>(ActionRequest.Confirmed, request.Item2);
                }
            }
        }
    }

    /// <summary>
    /// Styled ComboBox, showing labels as given.
    /// </summary>
    /// <param name="key">primary key.</param>
    /// <param name="value">current selected index value.</param>
    /// <param name="options">labels to show.</param>
    /// <param name="comboWidth">width (default to fill).</param>
    /// <param name="padding">add scaled dummy to top for padding.</param>
    /// <param name="includeLabel">add label.</param>
    /// <returns>indicates if combo box value was changed.</returns>
    public static bool Combo(string key, ref int value, IEnumerable<string> options, int comboWidth = 100, bool padding = true, bool includeLabel = true, bool inline = false)
    {
        if (padding)
        {
            ImGuiHelpers.ScaledDummy(1f);
        }

        var label = includeLabel ? key : $"###{key}";
        return GlassCombo(label, ref value, options.ToArray(), comboWidth, inline);
    }

    /// <summary>
    /// Styled and localized ComboBox with suffix.
    /// </summary>
    /// <typeparam name="T">Enum for combobox list.</typeparam>
    /// <param name="key">primary key.</param>
    /// <param name="value">current selected index value.</param>
    /// <param name="suffix">suffix for key.</param>
    /// <returns>indicates if combo value is changed.</returns>
    public static bool Combo<T>(string key, ref T value, string suffix) where T : Enum
    {
        var labels = Enum.GetNames(typeof(T)).Select(Utils.GetLoc).ToArray();
        var selected = Convert.ToInt32(value);
        labels[selected] = $"{labels[selected]} {suffix}";
        if (!GlassCombo($"###{key}_Combo", ref selected, labels, FillWidth))
        {
            return false;
        }

        value = (T)(object)selected;
        return true;
    }

    public static bool PlainCombo(string id, ref int value, IEnumerable<string> labels) =>
        GlassCombo(id, ref value, labels.ToArray(), -1);

    private static bool GlassCombo(string label, ref int selected, string[] labels, int comboWidth, bool inline = false, string? help = null)
    {
        var visibleText = VisibleText(label);
        var asRow = visibleText.Length > 0 && !inline;
        var width = ResolveComboWidth(labels, comboWidth, asRow ? visibleText : null);

        ImGui.PushID(label);
        bool changed;
        if (asRow)
        {
            changed = DrawComboRow(visibleText, label, ref selected, labels, width, help);
        }
        else
        {
            ImGui.SetNextItemWidth(width);
            changed = GlassControls.ComboBox(ref selected, labels);
        }

        ImGui.PopID();
        if (inline)
        {
            DrawVisibleLabel(label);
        }

        return changed;
    }

    private static bool DrawComboRow(string title, string id, ref int selected, string[] labels, float width, string? help)
    {
        var rowMin = ImGui.GetCursorScreenPos();
        var rowWidth = ImGui.GetContentRegionAvail().X;
        Gw.BeginRow(title, default, id);
        ImGui.SetNextItemWidth(width);
        var changed = GlassControls.ComboBox(ref selected, labels);
        Gw.EndRow();
        ShowRowHelp(title, rowMin, rowWidth, help);
        return changed;
    }

    public static bool CheckCombo(string title, IReadOnlyList<CheckOption> options, ICollection<int> selectedIds, string? help = null, string emptyText = NothingCheckedText, Func<IDisposable?>? beforeField = null)
    {
        var rowMin = ImGui.GetCursorScreenPos();
        var rowWidth = ImGui.GetContentRegionAvail().X;
        var summary = CheckComboSummary(options, selectedIds, emptyText);
        var widthTexts = options.Select(option => option.Name).Append(summary).ToArray();

        var fieldWidth = ResolveComboWidth(widthTexts, DefaultComboWidth, title) + ComboRowExtraWidth(options.Any(option => TagIcon.Has(option.Icon.Type)), options.Count);

        ImGui.PushID(title);
        Gw.BeginRow(title, default, $"##{title}_CheckCombo");
        bool changed;
        using (beforeField?.Invoke())
        {
            changed = DrawCheckComboField(summary, fieldWidth, options, selectedIds);
        }

        Gw.EndRow();
        ImGui.PopID();

        ShowRowHelp(title, rowMin, rowWidth, help);
        return changed;
    }

    private static bool DrawCheckComboField(string summary, float fieldWidth, IReadOnlyList<CheckOption> options, ICollection<int> selectedIds)
    {
        if (GlassControls.Button($"{summary}##CheckComboField", fieldWidth / ImGuiHelpers.GlobalScale))
        {
            ImGui.OpenPopup(CheckComboPopupId);
        }

        var fieldMin = ImGui.GetItemRectMin();
        var fieldMax = ImGui.GetItemRectMax();
        DrawChevron(fieldMin, fieldMax);
        PlaceComboPopup(fieldMin, fieldMax);
        return DrawCheckComboPopup(options, selectedIds);
    }

    private static void DrawChevron(Vector2 fieldMin, Vector2 fieldMax)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var halfWidth = ChevronHalfWidth * scale;
        var centerX = fieldMax.X - (ChevronInset * scale);
        var centerY = (fieldMin.Y + fieldMax.Y) * 0.5f;
        var halfHeight = halfWidth * 0.5f;
        ImGui.GetWindowDrawList().AddTriangleFilled(
            new Vector2(centerX - halfWidth, centerY - halfHeight),
            new Vector2(centerX + halfWidth, centerY - halfHeight),
            new Vector2(centerX, centerY + halfHeight),
            ImGui.GetColorU32(ImGuiCol.Text));
    }

    private static void PlaceComboPopup(Vector2 fieldMin, Vector2 fieldMax)
    {
        var popupWidth = fieldMax.X - fieldMin.X;
        var windowRight = ImGui.GetWindowPos().X + ImGui.GetWindowSize().X;
        var popupLeft = Math.Min(fieldMin.X, windowRight - popupWidth);
        var popupTop = fieldMax.Y + (CheckComboPopupGap * ImGuiHelpers.GlobalScale);
        ImGui.SetNextWindowPos(new Vector2(popupLeft, popupTop));
        ImGui.SetNextWindowSize(new Vector2(popupWidth, 0f));
    }

    private static bool DrawCheckComboPopup(IReadOnlyList<CheckOption> options, ICollection<int> selectedIds)
    {
        using var popup = BeginCardPopup(CheckComboPopupId);
        if (!popup.Success)
        {
            return false;
        }

        using var rows = BeginComboRows(options.Count);
        var changed = false;
        foreach (var option in options)
        {
            var rowTop = ImGui.GetCursorPosY();
            changed |= DrawCheckOption(option, selectedIds);
            MeasuredComboRowHeight = ImGui.GetCursorPosY() - rowTop;
        }

        return changed;
    }

    private static bool DrawCheckOption(CheckOption option, ICollection<int> selectedIds)
    {
        var isChecked = selectedIds.Contains(option.Id);
        ImGui.PushID(option.Id);
        var toggled = TagIcon.Has(option.Icon.Type) ? DrawIconCheckbox(option, ref isChecked) : GlassControls.Checkbox(ref isChecked, option.Name);
        ImGui.PopID();
        if (!toggled)
        {
            return false;
        }

        if (isChecked)
        {
            selectedIds.Add(option.Id);
        }
        else
        {
            selectedIds.Remove(option.Id);
        }

        return true;
    }

    private static bool DrawIconCheckbox(CheckOption option, ref bool isChecked)
    {
        var toggled = GlassControls.Checkbox(ref isChecked, string.Empty);
        var rowHeight = ImGui.GetItemRectSize().Y;
        ImGui.SameLine();
        DrawOptionLabel(option.Icon, option.Name, rowHeight);
        if (!ImGui.IsItemClicked())
        {
            return toggled;
        }

        isChecked = !isChecked;
        return true;
    }

    private static string CheckComboSummary(IReadOnlyList<CheckOption> options, ICollection<int> selectedIds, string emptyText)
    {
        var selectedNames = options.Where(option => selectedIds.Contains(option.Id)).Select(option => option.Name).ToList();
        if (selectedNames.Count == 0)
        {
            return emptyText;
        }

        var shownNames = string.Join(", ", selectedNames.Take(SummaryNameCount));
        var hiddenCount = selectedNames.Count - SummaryNameCount;
        return hiddenCount > 0 ? $"{shownNames} +{hiddenCount}" : shownNames;
    }

    private static float ResolveComboWidth(string[] labels, int comboWidth, string? rowTitle)
    {
        if (comboWidth == FillWidth)
        {
            return FillWidth;
        }

        var look = Plugin.Glass.Look;
        var widest = 0f;
        foreach (var option in labels)
        {
            widest = Math.Max(widest, TextPaint.Measure(option, ComboTextStyle, in look, ImGuiHelpers.GlobalScale).X);
        }

        var wanted = Math.Max(CalcScaledComboWidth(comboWidth), widest + (ComboChromeWidth * ImGuiHelpers.GlobalScale));
        var cap = rowTitle != null
            ? RowFieldRoom(rowTitle)
            : ImGui.GetWindowWidth() * StandaloneComboMaxShare;
        return cap > 0f ? Math.Min(wanted, cap) : wanted;
    }

    private static float RowFieldRoom(string rowTitle) =>
        ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize(rowTitle).X - (RowLabelGap * ImGuiHelpers.GlobalScale);

    private static void DrawVisibleLabel(string label)
    {
        var visibleText = VisibleText(label);
        if (visibleText.Length == 0)
        {
            return;
        }

        ImGui.SameLine();
        ImGui.TextUnformatted(visibleText);
    }

    public static bool ColorSwatchButton(string id, Vector4 color)
    {
        var size = ControlHeight;
        var min = ImGui.GetCursorScreenPos();
        var clicked = GlassControls.SquareButton(id, size);
        var inset = size * SwatchInsetShare;
        ImGui.GetWindowDrawList().AddRectFilled(min + new Vector2(inset), min + new Vector2(size - inset), ImGui.GetColorU32(color), SwatchRounding * Plugin.Glass.Scale);
        return clicked;
    }

    public static bool SimpleUiColorPicker(string key, ref Vector4 color, bool includeLabel = true)
    {
        var id = $"###{key}";
        var originalColor = color;

        if (ColorSwatchButton($"{id}_UIColorButton", color))
        {
            ImGui.OpenPopup($"{id}_UIColorButton_Popup");
        }

        if (ImGui.BeginPopup($"{id}_UIColorButton_Popup"))
        {
            DrawUiColorChoices(id, ref color);
            ImGui.EndPopup();
        }

        if (includeLabel)
        {
            ImGui.SameLine();
            ImGui.TextUnformatted(key);
        }

        return color != originalColor;
    }

    public static bool UiColorPalettePopup(string popupId, ref Vector4 color)
    {
        using var popup = BeginCardPopup(popupId);
        if (!popup.Success)
        {
            return false;
        }

        var cardInset = ImGui.GetCursorScreenPos().X - ImGui.GetWindowPos().X;
        return DrawUiColorChoices(popupId, ref color, cardInset);
    }

    private static bool DrawUiColorChoices(string id, ref Vector4 color, float rightPadding = 0f)
    {
        var itemsPerRow = (int)Math.Sqrt(Sheets.UiColor.Count);
        var shownCount = 0;
        var shownColors = new List<Vector4>();
        var chosen = false;
        var sortedColors = Sheets.UiColor
                                 .OrderBy(pair => Utils.ColorToHue(Sheets.GetUiColorAsVector4(pair.Value.Id)))
                                 .ToList();

        foreach (var uiColorPair in sortedColors)
        {
            var buttonColor = Sheets.GetUiColorAsVector4(uiColorPair.Value.Id);
            if (shownColors.Any(existing => Utils.AreColorsSimilar(existing, buttonColor)))
            {
                continue;
            }

            if (ImGui.ColorButton($"{id}_UIColorButton_{uiColorPair.Value.Id}", buttonColor))
            {
                color = buttonColor;
                chosen = true;
                ImGui.CloseCurrentPopup();
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip($"UIColor #{uiColorPair.Value.Id}");
            }

            shownCount++;
            if (shownCount == itemsPerRow && rightPadding > 0f)
            {
                ImGui.SameLine(0f, 0f);
                ImGui.Dummy(new Vector2(rightPadding, 1f));
            }
            else if (shownCount % itemsPerRow != 0)
            {
                ImGui.SameLine();
            }

            shownColors.Add(buttonColor);
        }

        return chosen;
    }

    public static void DrawGameIcon(uint iconId, Vector2 min, float sizePixels, float cropShare = 0f, bool isMirrored = false)
    {
        var texture = Plugin.TextureProvider.GetFromGameIcon(new GameIconLookup(iconId)).GetWrapOrEmpty();
        var fitted = FitInSquare(texture.Size, sizePixels);
        var offset = (new Vector2(sizePixels, sizePixels) - fitted) / 2f;
        var (left, right) = isMirrored ? (1f - cropShare, cropShare) : (cropShare, 1f - cropShare);
        ImGui.GetWindowDrawList().AddImage(texture.Handle, min + offset, min + offset + fitted, new Vector2(left, cropShare), new Vector2(right, 1f - cropShare));
    }

    private static Vector2 FitInSquare(Vector2 textureSize, float side)
    {
        if (textureSize.X <= 0 || textureSize.Y <= 0)
        {
            return new Vector2(side, side);
        }

        var scale = side / Math.Max(textureSize.X, textureSize.Y);
        return textureSize * scale;
    }

    public static bool EnterPressedOnLastItem() =>
        ImGui.IsItemDeactivated() && (ImGui.IsKeyPressed(ImGuiKey.Enter) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter));

    public static bool CardMenuItem(string label, FontAwesomeIcon icon)
    {
        if (!Gw.Row(label, default, default, icon.ToIconString(), null, false, default))
        {
            return false;
        }

        ImGui.CloseCurrentPopup();
        return true;
    }

    #endregion

    #region Nested Classes

    public readonly struct SettingRowScope(string title, Vector2 rowMin, float rowWidth, string? help) : IDisposable
    {
        #region Methods

        public void Dispose()
        {
            ImGui.EndGroup();
            Gw.EndRow();
            ShowRowHelp(title, rowMin, rowWidth, help);
        }

        #endregion
    }

    public readonly struct CardPopupScope(bool isOpen) : IDisposable
    {
        #region Fields

        private const int PushedColorCount = 2;

        #endregion

        #region Properties

        public bool Success => isOpen;

        #endregion

        #region Methods

        public void Dispose()
        {
            if (isOpen)
            {
                Gw.EndCard();
                ImGui.EndPopup();
            }

            ImGui.PopStyleVar();
            ImGui.PopStyleColor(PushedColorCount);
        }

        #endregion
    }

    public readonly record struct CheckOption(int Id, string Name, TagIconChoice Icon = default);

    #endregion
}

/// <summary>
/// Filterable combo box.
/// </summary>
public class FilterComboBox
{
    #region Fields

    private readonly IReadOnlyList<string> Items;
    private readonly string FilterTextHint;
    private readonly string NoMatchFoundText;
    private List<string> FilteredItems;
    private string Filter;
    private string SelectedItem;
    private bool ComboOpened;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="FilterComboBox"/> class.
    /// </summary>
    /// <param name="items">Items to display.</param>
    /// <param name="filterTextHint">Filter text hint.</param>
    /// <param name="noMatchFoundText">No match found text.</param>
    public FilterComboBox(IReadOnlyList<string> items, string filterTextHint, string noMatchFoundText)
    {
        this.FilterTextHint = filterTextHint;
        this.NoMatchFoundText = noMatchFoundText;
        this.Items = items;
        this.FilteredItems = items.ToList();
        this.SelectedItem = string.Empty;
        this.Filter = string.Empty;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Draw the combo box.
    /// </summary>
    /// <param name="label">Label.</param>
    /// <param name="width">Width.</param>
    /// <param name="itemHeight">Item height.</param>
    /// <param name="flags">Flags.</param>
    /// <returns>Selected index.</returns>
    public int? Draw(string label, float width = 100f, float itemHeight = 30f, ImGuiComboFlags flags = ImGuiComboFlags.None)
    {

        var previewValue = !string.IsNullOrEmpty(this.SelectedItem) ? this.SelectedItem : string.Empty;
        int? selectedIndex = null;

        var localizedLabel = label;
        ImGui.SetNextItemWidth(width);
        using (var combo = ImRaii.Combo(localizedLabel, previewValue, flags | ImGuiComboFlags.HeightLargest))
        {
            if (combo.Success)
            {
                if (!this.ComboOpened)
                {
                    ImGui.SetKeyboardFocusHere();
                }

                this.ComboOpened = true;
                this.DrawFilter();
                ImGui.Separator();
                selectedIndex = this.DrawItems(itemHeight);
                if (selectedIndex.HasValue)
                {
                    this.SelectedItem = this.FilteredItems[selectedIndex.Value];
                    ImGui.CloseCurrentPopup();
                }
            }
            else if (this.ComboOpened)
            {
                this.ComboOpened = false;
                this.Filter = string.Empty;
                this.UpdateFilter();
            }
        }

        return selectedIndex.HasValue ? this.Items.ToList().FindIndex(item => item == this.SelectedItem) : null;
    }

    private void DrawFilter()
    {
        using (ImRaii.ItemWidth(ImGui.GetWindowContentRegionMax().X - ImGui.GetWindowContentRegionMin().X))
        {
            if (Helper.GlassSearch("###FilterText", this.FilterTextHint, ref this.Filter, 256))
            {
                this.UpdateFilter();
            }
        }
    }

    private int? DrawItems(float itemHeight)
    {
        using var pushedStyle = ImRaii.PushStyle(ImGuiStyleVar.ChildRounding, 0);

        var totalItemsHeight = this.FilteredItems.Count * itemHeight;
        var maxHeight = 10 * itemHeight;
        var minHeight = itemHeight * 1.2f;
        var childHeight = Math.Max(totalItemsHeight, minHeight);
        childHeight = Math.Min(childHeight, maxHeight);

        using var child = ImRaii.Child("##ItemList", ImGuiHelpers.ScaledVector2(0, childHeight), true, ImGuiWindowFlags.AlwaysVerticalScrollbar);
        if (!child.Success)
        {
            return null;
        }

        int? selectedIndex = null;
        if (this.FilteredItems.Count == 0)
        {
            ImGui.TextUnformatted(this.NoMatchFoundText);
        }
        else
        {
            using var clipper = new ListClipper(this.FilteredItems.Count);
            foreach (var i in clipper.Rows)
            {
                var value = this.FilteredItems[i];
                var isSelected = value == this.SelectedItem;
                if (ImGui.Selectable(value, isSelected))
                {
                    selectedIndex = i;
                }

                if (isSelected)
                {
                    ImGui.SetItemDefaultFocus();
                }
            }
        }

        return selectedIndex;
    }

    private void UpdateFilter()
    {
        this.FilteredItems = string.IsNullOrEmpty(this.Filter)
            ? this.Items.ToList()
            : this.Items.Where(item => item.Contains(this.Filter, StringComparison.CurrentCultureIgnoreCase)).ToList();

        if (!this.FilteredItems.Contains(this.SelectedItem))
        {
            this.SelectedItem = string.Empty;
        }
    }

    #endregion
}

/// <summary>
/// A wrapper around ImGui.ListClipper with `using` support
/// </summary>
public unsafe class ListClipper : IEnumerable<(int, int)>, IDisposable
{
    #region Fields

    private ImGuiListClipperPtr Clipper;
    private readonly int CurrentRows;
    private readonly int CurrentColumns;
    private readonly bool TwoDimensional;
    private readonly int ItemRemainder;

    #endregion

    #region Properties

    public int FirstRow { get; private set; } = -1;

    public int CurrentRow { get; private set; }

    public int DisplayStart => this.Clipper.DisplayStart;

    public int DisplayEnd => this.Clipper.DisplayEnd;

    public float ItemsHeight => this.Clipper.ItemsHeight;

    public IEnumerable<int> Rows
    {
        get
        {
            while (this.Clipper.Step()) // Supposedly this calls End()
            {
                if (this.Clipper.ItemsHeight > 0 && this.FirstRow < 0)
                {
                    this.FirstRow = (int)(ImGui.GetScrollY() / this.Clipper.ItemsHeight);
                }

                for (var i = this.Clipper.DisplayStart; i < this.Clipper.DisplayEnd; i++)
                {
                    this.CurrentRow = i;
                    yield return this.TwoDimensional ? i : i * this.CurrentColumns;
                }
            }
        }
    }

    public IEnumerable<int> Columns
    {
        get
        {
            var cols = (this.ItemRemainder == 0 || this.CurrentRows != this.DisplayEnd || this.CurrentRow != this.DisplayEnd - 1) ? this.CurrentColumns : this.ItemRemainder;
            for (var j = 0; j < cols; j++)
            {
                yield return j;
            }
        }
    }

    #endregion

    #region Constructors

    public ListClipper(int items, int cols = 1, bool twoD = false, float itemHeight = 0)
    {
        this.TwoDimensional = twoD;
        this.CurrentColumns = cols;
        this.CurrentRows = this.TwoDimensional ? items : (int)MathF.Ceiling((float)items / this.CurrentColumns);
        this.ItemRemainder = !this.TwoDimensional ? items % this.CurrentColumns : 0;
        this.Clipper = new ImGuiListClipperPtr(ImGuiNative.ImGuiListClipper());
        this.Clipper.Begin(this.CurrentRows, itemHeight);
    }

    #endregion

    #region Methods

    public bool Step() => this.Clipper.Step();

    public IEnumerator<(int, int)> GetEnumerator() => (from i in this.Rows from j in this.Columns select (i, j)).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => this.GetEnumerator();

    public void Dispose()
    {
        this.Clipper.Destroy(); // This also calls End() but I'm calling it anyway just in case
        GC.SuppressFinalize(this);
    }

    #endregion
}
