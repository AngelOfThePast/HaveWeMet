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

    #region Methods

    public static PartyFinderFonts Create(IUiBuilder uiBuilder, float multiplier) => new(
        GameFont(uiBuilder, GameFontFamilyAndSize.Jupiter23, multiplier),
        GameFont(uiBuilder, GameFontFamilyAndSize.Axis18, multiplier),
        GameFont(uiBuilder, GameFontFamilyAndSize.Axis14, multiplier * TagsSizeMultiplier),
        GameFont(uiBuilder, GameFontFamilyAndSize.MiedingerMid14, multiplier));

    private static IFontHandle GameFont(IUiBuilder uiBuilder, GameFontFamilyAndSize font, float multiplier)
    {
        var style = new GameFontStyle(font);
        style.SizePt *= multiplier;
        return uiBuilder.FontAtlas.NewGameFontHandle(style);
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
