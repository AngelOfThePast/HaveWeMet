using System;
using Dalamud.Interface;
using Dalamud.Interface.GameFonts;
using Dalamud.Interface.ManagedFontAtlas;

namespace HaveWeMet.Windows;

public sealed class PluginFonts : IDisposable
{
    #region Fields

    private const float HeadingSizeMultiplier = 2f;
    private const float LargePillSizeMultiplier = 1.7f;
    private const float RowTextSizeMultiplier = 1.2f;
    private const float PlayerListSizeMultiplier = 1.5f;
    private const float BannerTitleSizeMultiplier = 3f;
    private const float TieTitleSizeMultiplier = 6f;
    private const float DrawBannerSizeMultiplier = 1.5f;
    public const float PartyFinderPageSizeMultiplier = 1.4f;

    #endregion

    #region Properties

    public IFontHandle Heading { get; }

    public IFontHandle LargePill { get; }

    public IFontHandle RowText { get; }

    public IFontHandle PlayerList { get; }

    public IFontHandle Banner { get; }

    public IFontHandle BannerTitle { get; }

    public IFontHandle TieTitle { get; }

    public IFontHandle DrawBanner { get; }

    public IFontHandle BillText { get; }

    public PartyFinderFonts PartyFinderBox { get; }

    public PartyFinderFonts PartyFinderPage { get; }

    #endregion

    #region Constructors

    public PluginFonts(IUiBuilder uiBuilder)
    {
        Heading = DefaultFontAt(uiBuilder, HeadingSizeMultiplier);
        LargePill = DefaultFontAt(uiBuilder, LargePillSizeMultiplier);
        RowText = DefaultFontAt(uiBuilder, RowTextSizeMultiplier);
        PlayerList = DefaultFontAt(uiBuilder, PlayerListSizeMultiplier);
        Banner = uiBuilder.FontAtlas.NewGameFontHandle(new GameFontStyle(GameFontFamilyAndSize.TrumpGothic68));
        BannerTitle = DefaultFontAt(uiBuilder, BannerTitleSizeMultiplier);
        TieTitle = DefaultFontAt(uiBuilder, TieTitleSizeMultiplier);
        DrawBanner = uiBuilder.FontAtlas.NewGameFontHandle(ScaledGameFont(GameFontFamilyAndSize.TrumpGothic68, DrawBannerSizeMultiplier));
        BillText = uiBuilder.FontAtlas.NewGameFontHandle(new GameFontStyle(GameFontFamilyAndSize.Jupiter20));
        PartyFinderBox = PartyFinderFonts.Create(uiBuilder, 1f);
        PartyFinderPage = PartyFinderFonts.Create(uiBuilder, PartyFinderPageSizeMultiplier);
    }

    #endregion

    #region Methods

    private static IFontHandle DefaultFontAt(IUiBuilder uiBuilder, float multiplier) =>
        uiBuilder.FontAtlas.NewDelegateFontHandle(handle =>
            handle.OnPreBuild(toolkit => toolkit.AddDalamudDefaultFont(UiBuilder.DefaultFontSizePx * multiplier)));

    public void Dispose()
    {
        Heading.Dispose();
        LargePill.Dispose();
        RowText.Dispose();
        PlayerList.Dispose();
        Banner.Dispose();
        BannerTitle.Dispose();
        TieTitle.Dispose();
        DrawBanner.Dispose();
        BillText.Dispose();
        PartyFinderBox.Dispose();
        PartyFinderPage.Dispose();
    }

    private static GameFontStyle ScaledGameFont(GameFontFamilyAndSize font, float multiplier)
    {
        var style = new GameFontStyle(font);
        style.SizePt *= multiplier;
        return style;
    }

    #endregion
}
