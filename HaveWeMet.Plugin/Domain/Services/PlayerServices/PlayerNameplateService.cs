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
        var shape = PlayerConfigService.GetNameplateMark(player);
        if (shape == NameplateMarkShape.None)
        {
            return nameplate;
        }

        var mark = new SeString();
        var useColor = PlayerConfigService.GetNameplateUseColor(player);
        if (useColor)
        {
            mark.Append(new UIForegroundPayload((ushort)PlayerConfigService.GetNameplateColor(player)));
        }

        mark.Append(GlyphOf(shape));
        if (useColor)
        {
            mark.Append(UIForegroundPayload.UIForegroundOff);
        }

        var placement = PlayerConfigService.GetNameplateMarkPlacement(player);
        var start = new SeString();
        var end = new SeString();
        if (placement != NameplateMarkPlacement.End)
        {
            start.Append(mark).Append(" ");
        }

        if (placement != NameplateMarkPlacement.Start)
        {
            end.Append(" ").Append(mark);
        }

        nameplate.NameTextWrap = (start, end);
        return nameplate;
    }

    private static string GlyphOf(NameplateMarkShape shape)
    {
        switch (shape)
        {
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
                return SeIconChar.Hexagon.ToIconString();
            }
        }
    }

    #endregion
}
