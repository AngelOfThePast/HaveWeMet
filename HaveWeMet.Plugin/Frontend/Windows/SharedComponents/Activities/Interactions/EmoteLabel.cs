using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class EmoteLabel
{
    #region Fields

    private const uint HiddenMessageIconId = 1042;

    #endregion

    #region Drawing

    public static void Draw(uint emote_id, bool is_from_you, bool is_message_hidden)
    {
        var iconId = IconId(emote_id);
        if (iconId == 0)
        {
            RowText.Draw(Name(emote_id));
        }
        else
        {
            DrawIcon(iconId, Command(emote_id), !is_from_you);
        }

        if (is_message_hidden)
        {
            ImGui.SameLine();
            DrawIcon(HiddenMessageIconId, Language.EmoteMessageHidden);
        }
    }

    private static void DrawIcon(uint icon_id, string tooltip, bool is_mirrored = false)
    {
        var iconSize = RowText.Height;
        GameIcon.Draw(icon_id, ImGui.GetCursorScreenPos(), iconSize, is_mirrored: is_mirrored);
        ImGui.Dummy(new Vector2(iconSize, iconSize));
        Gw.TooltipFor(ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(ImGui.GetItemRectMin(), ImGui.GetItemRectMax()), tooltip);
    }

    private static string Command(uint emote_id)
    {
        var command = SheetEmote(emote_id)?.TextCommand.ValueNullable?.Command.ExtractText();
        return string.IsNullOrEmpty(command) ? Name(emote_id) : command;
    }

    #endregion

    #region Layout

    public static float Width(uint emote_id, bool is_message_hidden)
    {
        var emoteWidth = IconId(emote_id) == 0 ? RowText.Width(Name(emote_id)) : RowText.Height;
        var hiddenIconWidth = is_message_hidden ? RowText.Height + ImGui.GetStyle().ItemSpacing.X : 0f;
        return emoteWidth + hiddenIconWidth;
    }

    #endregion

    #region Answers

    public static string Name(uint emote_id)
    {
        var emoteName = SheetEmote(emote_id)?.Name.ExtractText();
        return string.IsNullOrEmpty(emoteName) ? string.Format(Language.UnknownEmote, emote_id) : emoteName;
    }

    #endregion

    #region Helpers

    private static uint IconId(uint emote_id) => SheetEmote(emote_id)?.Icon ?? 0;

    private static Emote? SheetEmote(uint emote_id) => Plugin.DataManager.GetExcelSheet<Emote>().GetRowOrDefault(emote_id);

    #endregion
}
