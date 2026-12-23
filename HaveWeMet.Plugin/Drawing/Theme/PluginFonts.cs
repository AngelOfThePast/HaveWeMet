using System;
using Dalamud.Interface;
using Dalamud.Interface.GameFonts;
using Dalamud.Interface.ManagedFontAtlas;

namespace HaveWeMet;

public sealed class PluginFonts : IDisposable
{
    #region Fields

    private const float HeadingSizeMultiplier = 2f;
    private const float LargePillSizeMultiplier = 1.7f;
    private const float RowTextSizeMultiplier = 1.2f;
    private const float InvocationsTitleSizeMultiplier = RowTextSizeMultiplier * 2f;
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

    public IFontHandle InvocationsTitle { get; }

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

    public PluginFonts(IUiBuilder ui_builder)
    {
        this.Heading = DefaultFontAt(ui_builder, HeadingSizeMultiplier);
        this.LargePill = DefaultFontAt(ui_builder, LargePillSizeMultiplier);
        this.RowText = DefaultFontAt(ui_builder, RowTextSizeMultiplier);
        this.InvocationsTitle = DefaultFontAt(ui_builder, InvocationsTitleSizeMultiplier);
        this.PlayerList = DefaultFontAt(ui_builder, PlayerListSizeMultiplier);
        this.Banner = ui_builder.FontAtlas.NewGameFontHandle(new GameFontStyle(GameFontFamilyAndSize.TrumpGothic68));
        this.BannerTitle = DefaultFontAt(ui_builder, BannerTitleSizeMultiplier);
        this.TieTitle = DefaultFontAt(ui_builder, TieTitleSizeMultiplier);
        this.DrawBanner = ui_builder.FontAtlas.NewGameFontHandle(ScaledGameFont(GameFontFamilyAndSize.TrumpGothic68, DrawBannerSizeMultiplier));
        this.BillText = ui_builder.FontAtlas.NewGameFontHandle(new GameFontStyle(GameFontFamilyAndSize.Jupiter20));
        this.PartyFinderBox = PartyFinderFonts.Create(ui_builder, 1f);
        this.PartyFinderPage = PartyFinderFonts.Create(ui_builder, PartyFinderPageSizeMultiplier);
    }

    #endregion

    #region Start and Stop

    public void Dispose()
    {
        this.Heading.Dispose();
        this.LargePill.Dispose();
        this.RowText.Dispose();
        this.InvocationsTitle.Dispose();
        this.PlayerList.Dispose();
        this.Banner.Dispose();
        this.BannerTitle.Dispose();
        this.TieTitle.Dispose();
        this.DrawBanner.Dispose();
        this.BillText.Dispose();
        this.PartyFinderBox.Dispose();
        this.PartyFinderPage.Dispose();
    }

    #endregion

    #region Loading

    private static IFontHandle DefaultFontAt(IUiBuilder ui_builder, float multiplier)
    {
        return ui_builder.FontAtlas.NewDelegateFontHandle(h => h.OnPreBuild(t => t.AddDalamudDefaultFont(UiBuilder.DefaultFontSizePx * multiplier)));
    }

    private static GameFontStyle ScaledGameFont(GameFontFamilyAndSize font, float multiplier)
    {
        var style = new GameFontStyle(font);
        style.SizePt *= multiplier;
        return style;
    }

    #endregion
}
