using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;
using Lumina.Excel.Sheets;

namespace HaveWeMet.Windows.Components;

public static class EmoteLabel
{
    #region Fields

    private const string UnknownFormat = "Emote {0}";
    private const string HiddenMessageTooltip = "Emote message hidden";
    private const uint HiddenMessageIconId = 1042;

    #endregion

    #region Methods

    public static float Width(uint emoteId, bool isMessageHidden) =>
        (IconId(emoteId) == 0 ? DefaultTagLabel.TextWidth(Name(emoteId)) : DefaultTagLabel.RowHeight) + (isMessageHidden ? DefaultTagLabel.RowHeight + ImGui.GetStyle().ItemSpacing.X : 0f);

    public static void Draw(uint emoteId, bool isFromYou, bool isMessageHidden)
    {
        if (IconId(emoteId) is var iconId and not 0)
        {
            DrawIcon(iconId, Command(emoteId), !isFromYou);
        }
        else
        {
            DefaultTagLabel.Text(Name(emoteId));
        }

        if (!isMessageHidden)
        {
            return;
        }

        ImGui.SameLine();
        DrawIcon(HiddenMessageIconId, HiddenMessageTooltip);
    }

    public static string Name(uint emoteId) =>
        Row(emoteId)?.Name.ExtractText() is { Length: > 0 } name ? name : string.Format(UnknownFormat, emoteId);

    private static string Command(uint emoteId) =>
        Row(emoteId)?.TextCommand.ValueNullable?.Command.ExtractText() is { Length: > 0 } command ? command : Name(emoteId);

    private static void DrawIcon(uint iconId, string tooltip, bool isMirrored = false)
    {
        var size = DefaultTagLabel.RowHeight;
        Helper.DrawGameIcon(iconId, ImGui.GetCursorScreenPos(), size, isMirrored: isMirrored);
        ImGui.Dummy(new Vector2(size, size));
        Gw.TooltipFor(ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(ImGui.GetItemRectMin(), ImGui.GetItemRectMax()), tooltip);
    }

    private static uint IconId(uint emoteId) => Row(emoteId)?.Icon ?? 0;

    private static Emote? Row(uint emoteId) => Plugin.DataManager.GetExcelSheet<Emote>().GetRowOrDefault(emoteId);

    #endregion
}
