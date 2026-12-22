using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;

namespace HaveWeMet;

public class PlayerNameplateService
{
    #region Methods

    public static PlayerNameplate GetPlayerNameplate(Player player)
    {
        var nameplate = new PlayerNameplate();
        var marks = MarkRuleMatcher.MarksHere(player);
        var start = new SeString();
        var end = new SeString();
        var hasMark = false;
        for (var index = 0; index < MarkRule.SlotCount; index++)
        {
            var slot = marks[index].Slot;
            if (slot.Shape == NameplateMarkShape.None)
            {
                continue;
            }

            hasMark = true;
            if (index < MarkRule.SlotsPerSide)
            {
                AppendMark(start, slot);
                start.Append(" ");
                continue;
            }

            end.Append(" ");
            AppendMark(end, slot);
        }

        if (hasMark)
        {
            nameplate.NameTextWrap = (start, end);
        }

        return nameplate;
    }

    public static string GlyphOf(NameplateMarkShape shape)
    {
        switch (shape)
        {
            case NameplateMarkShape.Hexagon:
            {
                return SeIconChar.Hexagon.ToIconString();
            }
            case NameplateMarkShape.Crystal:
            {
                return SeIconChar.Hyadelyn.ToIconString();
            }
            case NameplateMarkShape.Star:
            {
                return SeIconChar.BoxedStar.ToIconString();
            }
            case NameplateMarkShape.Link:
            {
                return SeIconChar.LinkMarker.ToIconString();
            }
            default:
            {
                return string.Empty;
            }
        }
    }

    private static void AppendMark(SeString nameplate_text, MarkSlot slot)
    {
        if (slot.ColorId == 0)
        {
            nameplate_text.Append(GlyphOf(slot.Shape));
            return;
        }

        nameplate_text.Append(new UIForegroundPayload((ushort)slot.ColorId));
        nameplate_text.Append(GlyphOf(slot.Shape));
        nameplate_text.Append(UIForegroundPayload.UIForegroundOff);
    }

    #endregion
}
