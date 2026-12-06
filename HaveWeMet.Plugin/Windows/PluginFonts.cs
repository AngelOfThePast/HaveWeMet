using System;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;

namespace HaveWeMet.Windows;

public sealed class PluginFonts : IDisposable
{
    private const float HeadingSizeMultiplier = 2f;
    private const float RowTextSizeMultiplier = 1.2f;

    public IFontHandle Heading { get; }
    public IFontHandle RowText { get; }

    public PluginFonts(IUiBuilder uiBuilder)
    {
        Heading = DefaultFontAt(uiBuilder, HeadingSizeMultiplier);
        RowText = DefaultFontAt(uiBuilder, RowTextSizeMultiplier);
    }

    private static IFontHandle DefaultFontAt(IUiBuilder uiBuilder, float multiplier) =>
        uiBuilder.FontAtlas.NewDelegateFontHandle(handle =>
            handle.OnPreBuild(toolkit => toolkit.AddDalamudDefaultFont(UiBuilder.DefaultFontSizePx * multiplier)));

    public void Dispose()
    {
        Heading.Dispose();
        RowText.Dispose();
    }
}
