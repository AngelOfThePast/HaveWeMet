using System;
using Dalamud.Interface;
using Dalamud.Interface.GameFonts;
using Dalamud.Interface.ManagedFontAtlas;

namespace HaveWeMet;

public sealed record PartyFinderFonts(IFontHandle Name, IFontHandle Text, IFontHandle Tags, IFontHandle Languages) : IDisposable
{
    #region Fields

    private const float TagsSizeMultiplier = 1.04f;

    #endregion

    #region Start and Stop

    public static PartyFinderFonts Create(IUiBuilder ui_builder, float multiplier)
    {
        return new(
            GameFont(ui_builder, GameFontFamilyAndSize.Jupiter23, multiplier),
            GameFont(ui_builder, GameFontFamilyAndSize.Axis18, multiplier),
            GameFont(ui_builder, GameFontFamilyAndSize.Axis14, multiplier * TagsSizeMultiplier),
            GameFont(ui_builder, GameFontFamilyAndSize.MiedingerMid14, multiplier));
    }

    private static IFontHandle GameFont(IUiBuilder ui_builder, GameFontFamilyAndSize font, float multiplier)
    {
        var style = new GameFontStyle(font);
        style.SizePt *= multiplier;
        return ui_builder.FontAtlas.NewGameFontHandle(style);
    }

    public void Dispose()
    {
        this.Name.Dispose();
        this.Text.Dispose();
        this.Tags.Dispose();
        this.Languages.Dispose();
    }

    #endregion
}
