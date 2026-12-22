using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class EmoteLabel
{
    #region Fields

    private const string UnknownFormat = "Emote {0}";
    private const string HiddenMessageTooltip = "Emote message hidden";
    private const uint HiddenMessageIconId = 1042;

    #endregion

    #region Methods

    public static float Width(uint emote_id, bool is_message_hidden)
    {
        return (IconId(emote_id) == 0 ? DefaultTagLabel.TextWidth(Name(emote_id)) : DefaultTagLabel.RowHeight) + (is_message_hidden ? DefaultTagLabel.RowHeight + ImGui.GetStyle().ItemSpacing.X : 0f);
    }

    public static void Draw(uint emote_id, bool is_from_you, bool is_message_hidden)
    {
        if (IconId(emote_id) is var iconId and not 0)
        {
            DrawIcon(iconId, Command(emote_id), !is_from_you);
        }
        else
        {
            DefaultTagLabel.Text(Name(emote_id));
        }

        if (!is_message_hidden)
        {
            return;
        }

        ImGui.SameLine();
        DrawIcon(HiddenMessageIconId, HiddenMessageTooltip);
    }

    public static string Name(uint emote_id)
    {
        return SheetEmote(emote_id)?.Name.ExtractText() is { Length: > 0 } emoteName ? emoteName : string.Format(UnknownFormat, emote_id);
    }

    private static string Command(uint emote_id)
    {
        return SheetEmote(emote_id)?.TextCommand.ValueNullable?.Command.ExtractText() is { Length: > 0 } command ? command : Name(emote_id);
    }

    private static void DrawIcon(uint icon_id, string tooltip, bool is_mirrored = false)
    {
        var iconSize = DefaultTagLabel.RowHeight;
        Helper.DrawGameIcon(icon_id, ImGui.GetCursorScreenPos(), iconSize, is_mirrored: is_mirrored);
        ImGui.Dummy(new Vector2(iconSize, iconSize));
        Gw.TooltipFor(ImGui.IsWindowHovered() &&
                      ImGui.IsMouseHoveringRect(ImGui.GetItemRectMin(), ImGui.GetItemRectMax()), tooltip);
    }

    private static uint IconId(uint emote_id)
    {
        return SheetEmote(emote_id)?.Icon ?? 0;
    }

    private static Emote? SheetEmote(uint emote_id)
    {
        return Plugin.DataManager.GetExcelSheet<Emote>().GetRowOrDefault(emote_id);
    }

    #endregion
}
