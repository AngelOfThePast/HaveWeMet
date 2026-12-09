using System;
using Dalamud.Interface;
using Dalamud.Interface.GameFonts;
using Dalamud.Interface.ManagedFontAtlas;

namespace HaveWeMet.Windows;

public sealed class PluginFonts : IDisposable
{
    private const float HeadingSizeMultiplier = 2f;
    private const float RowTextSizeMultiplier = 1.2f;
    private const float PlayerListSizeMultiplier = 1.5f;
    private const float BannerTitleSizeMultiplier = 3f;
    private const float TieTitleSizeMultiplier = 6f;

    public IFontHandle Heading { get; }
    public IFontHandle RowText { get; }
    public IFontHandle PlayerList { get; }
    public IFontHandle Banner { get; }
    public IFontHandle BannerTitle { get; }
    public IFontHandle TieTitle { get; }

    public PluginFonts(IUiBuilder uiBuilder)
    {
        Heading = DefaultFontAt(uiBuilder, HeadingSizeMultiplier);
        RowText = DefaultFontAt(uiBuilder, RowTextSizeMultiplier);
        PlayerList = DefaultFontAt(uiBuilder, PlayerListSizeMultiplier);
        Banner = uiBuilder.FontAtlas.NewGameFontHandle(new GameFontStyle(GameFontFamilyAndSize.TrumpGothic68));
        BannerTitle = DefaultFontAt(uiBuilder, BannerTitleSizeMultiplier);
        TieTitle = DefaultFontAt(uiBuilder, TieTitleSizeMultiplier);
    }

    private static IFontHandle DefaultFontAt(IUiBuilder uiBuilder, float multiplier) =>
        uiBuilder.FontAtlas.NewDelegateFontHandle(handle =>
            handle.OnPreBuild(toolkit => toolkit.AddDalamudDefaultFont(UiBuilder.DefaultFontSizePx * multiplier)));

    public void Dispose()
    {
        Heading.Dispose();
        RowText.Dispose();
        PlayerList.Dispose();
        Banner.Dispose();
        BannerTitle.Dispose();
        TieTitle.Dispose();
    }
}
