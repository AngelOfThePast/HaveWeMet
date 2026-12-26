using System.Linq;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;

namespace HaveWeMet;

public static class PlayerNameplateService
{
    #region Answers

    public static PlayerNameplate GetPlayerNameplate(Player player)
    {
        var slots = MarkRuleMatcher.MarksHere(player).Select(m => m.Slot)
                                                     .ToList();
        var nameplate = new PlayerNameplate();
        if (slots.Any(s => s.Shape != NameplateMarkShape.None))
        {
            var beforeName = new SeString();
            foreach (var slot in slots.Take(MarkRule.SlotsPerSide).Where(s => s.Shape != NameplateMarkShape.None))
            {
                AppendMark(beforeName, slot);
                beforeName.Append(" ");
            }

            var afterName = new SeString();
            foreach (var slot in slots.Skip(MarkRule.SlotsPerSide).Where(s => s.Shape != NameplateMarkShape.None))
            {
                afterName.Append(" ");
                AppendMark(afterName, slot);
            }

            nameplate.NameTextWrap = (beforeName, afterName);
        }

        return nameplate;
    }

    public static string GlyphOf(NameplateMarkShape shape)
    {
        return shape switch
        {
            NameplateMarkShape.Hexagon => SeIconChar.Hexagon.ToIconString(),
            NameplateMarkShape.Crystal => SeIconChar.Hydaelyn.ToIconString(),
            NameplateMarkShape.Star => SeIconChar.BoxedStar.ToIconString(),
            NameplateMarkShape.Link => SeIconChar.LinkMarker.ToIconString(),
            _ => string.Empty,
        };
    }

    private static void AppendMark(SeString nameplate_text, MarkSlot slot)
    {
        if (slot.ColorId != 0)
        {
            nameplate_text.Append(new UIForegroundPayload((ushort)slot.ColorId));
        }

        nameplate_text.Append(GlyphOf(slot.Shape));
        if (slot.ColorId != 0)
        {
            nameplate_text.Append(UIForegroundPayload.UIForegroundOff);
        }
    }

    #endregion
}
