using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;

namespace HaveWeMet;

public static class RatingMark
{
    #region Properties

    private static Vector4 FavoriteColor { get; } = new(0.95f, 0.45f, 0.65f, 1f);
    private static Vector4 HatedColor { get; } = new(0.85f, 0.25f, 0.25f, 1f);

    #endregion

    #region Drawing

    public static void DrawBefore(EncounterRating rating)
    {
        if (rating == EncounterRating.None)
        {
            return;
        }

        var top = ImGui.GetCursorPosY();
        ImGui.SetCursorPosY(top + ((DefaultTagLabel.RowHeight - IconHeight()) / 2f));
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            ImGui.TextColored(ColorOf(rating), IconOf(rating).ToIconString());
        }

        Gw.TooltipFor(ImGui.IsItemHovered(), rating == EncounterRating.Favorite ? Language.FavoriteTooltip : Language.HatedTooltip);
        ImGui.SameLine();
        ImGui.SetCursorPosY(top);
    }

    public static bool DrawCycleRow(ref EncounterRating rating)
    {
        using var rowScope = SettingRow.Begin(Language.RateRun, "###RatingCycleRow", Language.RateRunHelp);
        var iconPosition = ImGui.GetCursorScreenPos();
        if (rating != EncounterRating.None)
        {
            ImGui.SetCursorScreenPos(iconPosition + new Vector2(IconWidth(rating) + ImGui.GetStyle().ItemSpacing.X, 0f));
        }

        var isClicked = GlassControls.Button($"{TextOf(rating)}###RatingCycle");
        if (rating != EncounterRating.None)
        {
            using (ImRaii.PushFont(UiBuilder.IconFont))
            {
                var position = new Vector2(iconPosition.X, ImGui.GetItemRectMin().Y + ((ImGui.GetItemRectSize().Y - ImGui.GetTextLineHeight()) / 2f));
                ImGui.GetWindowDrawList().AddText(position, ImGui.ColorConvertFloat4ToU32(ColorOf(rating)), IconOf(rating).ToIconString());
            }
        }

        if (isClicked)
        {
            rating = Next(rating);
        }

        return isClicked;
    }

    private static string TextOf(EncounterRating rating)
    {
        return rating switch
        {
            EncounterRating.Favorite => Language.Favorite,
            EncounterRating.Hated => Language.Hated,
            _ => Language.NotRated,
        };
    }

    private static FontAwesomeIcon IconOf(EncounterRating rating)
    {
        return rating == EncounterRating.Favorite ? FontAwesomeIcon.Heart : FontAwesomeIcon.Angry;
    }

    private static Vector4 ColorOf(EncounterRating rating)
    {
        return rating == EncounterRating.Favorite ? FavoriteColor : HatedColor;
    }

    #endregion

    #region Layout

    private static float IconWidth(EncounterRating rating)
    {
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            return ImGui.CalcTextSize(IconOf(rating).ToIconString()).X;
        }
    }

    private static float IconHeight()
    {
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            return ImGui.GetTextLineHeight();
        }
    }

    #endregion

    #region Actions

    private static EncounterRating Next(EncounterRating rating)
    {
        return rating switch
        {
            EncounterRating.None => EncounterRating.Favorite,
            EncounterRating.Favorite => EncounterRating.Hated,
            _ => EncounterRating.None,
        };
    }

    #endregion
}
