using System;
using System.Globalization;
using System.Threading.Tasks;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using HaveWeMet.Domain;
using HaveWeMet.Windows.Main.Components;

namespace HaveWeMet.Windows.Components;

public sealed class PasserbyDeleteButton(string id, IFontHandle font, float sizeMultiplier)
{
    private const string Label = "Delete passerby data";
    private const string DeletingLabel = "Deleting passerby data...";
    private const string Question = "Delete all passerby data?";
    private const string NoteFormat = "This deletes {0:N0} zone visits and {1:N0} players you only passed in the overworld. Players with notes, custom tags, groups, settings, duties or hunts stay, and only lose their zone visits. Hunts and duties are kept. This can't be undone, so make a backup first if you might want them back.";
    private const string NothingToDelete = "No passersby to delete.";
    private const string TooltipFormat = "{0:N0} zone visits and {1:N0} players.";
    private const int DelaySeconds = 10;
    private const long RecountIntervalMs = 5000;
    private const float PaddingX = 14f;
    private const float PaddingY = 8f;
    private const float IconGap = 10f;
    private const float Rounding = 6f;
    private const float IconHeightShare = 0.9f;
    private const float DisabledAlpha = 0.45f;
    private static readonly Vector4 Background = new(0f, 0f, 0f, 1f);
    private static readonly Vector4 HoverBackground = new(0.18f, 0.18f, 0.18f, 1f);

    private readonly ConfirmPrompt Prompt = new($"##PasserbyDeletePrompt{id}");
    private PasserbyCounts Counts = new(0, 0);
    private long CountedAt = -RecountIntervalMs;
    private Task? Deleting;

    public void Draw()
    {
        Prompt.Draw();
        Recount();

        var isBusy = Deleting is { IsCompleted: false };
        var isEnabled = !isBusy && !Counts.IsEmpty;
        var clicked = DrawNukeButton(isBusy ? DeletingLabel : Label, isEnabled);

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(Counts.IsEmpty ? NothingToDelete : string.Format(CultureInfo.CurrentCulture, TooltipFormat, Counts.Visits, Counts.Players));

        if (clicked)
            Ask();
    }

    private bool DrawNukeButton(string label, bool isEnabled)
    {
        using var pushedFont = font.Push();
        var icon = FontAwesomeIcon.Radiation.ToIconString();
        var scale = ImGuiHelpers.GlobalScale * sizeMultiplier;
        var lineHeight = ImGui.GetTextLineHeight();
        var iconFontSize = lineHeight * IconHeightShare;
        var iconSize = IconSize(icon, iconFontSize);
        var labelSize = ImGui.CalcTextSize(label);
        var gap = IconGap * scale;
        var padding = new Vector2(PaddingX, PaddingY) * scale;
        var size = new Vector2(iconSize.X * 2 + gap * 2 + labelSize.X, lineHeight) + padding * 2;

        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0, (ImGui.GetContentRegionAvail().X - size.X) / 2));
        var min = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton($"###PasserbyDelete{id}", size) && isEnabled;
        var isHovered = isEnabled && ImGui.IsItemHovered();

        var drawList = ImGui.GetWindowDrawList();
        var background = isHovered ? HoverBackground : Background;
        drawList.AddRectFilled(min, min + size, ImGui.GetColorU32(Faded(background, isEnabled)), Rounding * scale);

        var textColor = ImGui.GetColorU32(Faded(ImGuiColors.DalamudYellow, isEnabled));
        var iconTop = min.Y + (size.Y - iconSize.Y) / 2;
        drawList.AddText(UiBuilder.IconFont, iconFontSize, new Vector2(min.X + padding.X, iconTop), textColor, icon);
        drawList.AddText(new Vector2(min.X + padding.X + iconSize.X + gap, min.Y + padding.Y), textColor, label);
        drawList.AddText(UiBuilder.IconFont, iconFontSize, new Vector2(min.X + size.X - padding.X - iconSize.X, iconTop), textColor, icon);
        return clicked;
    }

    private static Vector2 IconSize(string icon, float fontSize)
    {
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        return ImGui.CalcTextSize(icon) * (fontSize / UiBuilder.IconFont.FontSize);
    }

    private static Vector4 Faded(Vector4 color, bool isEnabled) => isEnabled ? color : color with { W = color.W * DisabledAlpha };

    private void Recount()
    {
        if (Deleting is { IsCompleted: false } || Environment.TickCount64 - CountedAt < RecountIntervalMs)
            return;

        CountedAt = Environment.TickCount64;
        Counts = Passersby.Count();
    }

    private void Ask() =>
        Prompt.AskWithNote(
            Question,
            string.Format(CultureInfo.CurrentCulture, NoteFormat, Counts.Visits, Counts.Players),
            new PromptChoice(Resource.Language.Delete, Delete, DelaySeconds),
            new PromptChoice(Resource.Language.Cancel, () => { }));

    private void Delete() =>
        Deleting = Task.Run(() =>
        {
            Passersby.DeleteAll();
            LoginSessions.Changed();
            CountedAt = -RecountIntervalMs;
        });
}
