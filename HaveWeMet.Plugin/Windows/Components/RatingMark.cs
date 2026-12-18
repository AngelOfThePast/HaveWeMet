using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet;

public static class RatingMark
{
    #region Fields

    private const string CycleLabel = "Favorite or hate this run";
    private const string CycleHelp = "Click to cycle between neither, favorite and hated.";
    private const string NeitherText = "Neither favorited nor hated";
    private const string FavoriteText = "Favorite";
    private const string HatedText = "Hated";
    private const string FavoriteTooltip = "This is one of your favorite runs.";
    private const string HatedTooltip = "You hated this run.";
    private static readonly Vector4 FavoriteColor = new(0.95f, 0.45f, 0.65f, 1f);
    private static readonly Vector4 HatedColor = new(0.85f, 0.25f, 0.25f, 1f);

    #endregion

    #region Methods

    public static void DrawBefore(EncounterRating rating)
    {
        if (rating == EncounterRating.None)
        {
            return;
        }

        var top = ImGui.GetCursorPosY();
        ImGui.SetCursorPosY(top + ((DefaultTagLabel.RowHeight - IconHeight()) / 2f));
        DrawIcon(rating);
        Gw.TooltipFor(ImGui.IsItemHovered(), TooltipOf(rating));
        ImGui.SameLine();
        ImGui.SetCursorPosY(top);
    }

    public static bool DrawCycleRow(ref EncounterRating rating)
    {
        using var row = Helper.BeginSettingRow(CycleLabel, "###RatingCycleRow", CycleHelp);
        var iconPos = ImGui.GetCursorScreenPos();
        if (rating != EncounterRating.None)
        {
            ImGui.SetCursorScreenPos(iconPos + new Vector2(IconWidth(rating) + ImGui.GetStyle().ItemSpacing.X, 0f));
        }

        var clicked = GlassControls.Button($"{TextOf(rating)}###RatingCycle");
        if (rating != EncounterRating.None)
        {
            DrawIconCenteredOn(rating, iconPos.X, ImGui.GetItemRectMin().Y, ImGui.GetItemRectSize().Y);
        }

        if (!clicked)
        {
            return false;
        }

        rating = Next(rating);
        return true;
    }

    private static void DrawIcon(EncounterRating rating)
    {
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            ImGui.TextColored(ColorOf(rating), IconOf(rating).ToIconString());
        }
    }

    private static void DrawIconCenteredOn(EncounterRating rating, float left, float top, float height)
    {
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            var position = new Vector2(left, top + ((height - ImGui.GetTextLineHeight()) / 2f));
            ImGui.GetWindowDrawList().AddText(position, ImGui.ColorConvertFloat4ToU32(ColorOf(rating)), IconOf(rating).ToIconString());
        }
    }

    private static float IconWidth(EncounterRating rating)
    {
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            return ImGui.CalcTextSize(IconOf(rating).ToIconString()).X;
        }
    }

    private static FontAwesomeIcon IconOf(EncounterRating rating)
    {
        return rating == EncounterRating.Favorite ? FontAwesomeIcon.Heart : FontAwesomeIcon.Angry;
    }

    private static Vector4 ColorOf(EncounterRating rating)
    {
        return rating == EncounterRating.Favorite ? FavoriteColor : HatedColor;
    }

    private static float IconHeight()
    {
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            return ImGui.GetTextLineHeight();
        }
    }

    private static EncounterRating Next(EncounterRating rating)
    {
        return rating switch
        {
            EncounterRating.None => EncounterRating.Favorite,
            EncounterRating.Favorite => EncounterRating.Hated,
            _ => EncounterRating.None,
        };
    }

    private static string TextOf(EncounterRating rating)
    {
        return rating switch
        {
            EncounterRating.Favorite => FavoriteText,
            EncounterRating.Hated => HatedText,
            _ => NeitherText,
        };
    }

    private static string TooltipOf(EncounterRating rating)
    {
        return rating == EncounterRating.Favorite ? FavoriteTooltip : HatedTooltip;
    }

    #endregion
}
