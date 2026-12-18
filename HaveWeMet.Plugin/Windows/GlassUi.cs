using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Glasswork;
using Glasswork.Dalamud;
using HaveWeMet.Domain;

namespace HaveWeMet.Windows;

public class GlassUi : IDisposable
{
    #region Fields

    public const float WindowRadius = 16f;
    private const float FamilyTintStrength = 0.35f;
    private const float MinimumTextSize = 15f;
    private readonly GlassworkHost Host;
    private string AppliedTheme = string.Empty;

    #endregion

    #region Properties

    public float Scale => Host.Scale;

    public Look Look => Host.Look;

    #endregion

    #region Constructors

    public GlassUi(IDalamudPluginInterface pluginInterface, IPluginLog log)
    {
        Host = new GlassworkHost(pluginInterface, log);
    }

    #endregion

    #region Methods

    public void BeginFrame()
    {
        ApplyConfiguredTheme();
        Host.BeginFrame();
    }

    public void EndFrame() => Host.EndFrame();

    public void DrawWindowBackground()
    {
        var look = Host.Look;
        Host.DrawWindowBackground(WindowRadius, look.GlassAmount, look.IsLight);
        DrawFamilyTint(look);
    }

    public void Dispose() => Host.Dispose();

    private void DrawFamilyTint(Look look)
    {
        var tint = look.Background.WithAlpha(FamilyTintStrength).ToAbgr();
        var position = ImGui.GetWindowPos();
        var bottomRight = position + ImGui.GetWindowSize();
        ImGui.GetWindowDrawList().AddRectFilled(position, bottomRight, tint, WindowRadius * Scale);
    }

    private void ApplyConfiguredTheme()
    {
        var config = ServiceContext.ConfigService.GetConfig();
        var themeName = GlassThemes.NameOf(config.GlassFamily, config.GlassLight);
        if (themeName == AppliedTheme)
        {
            return;
        }

        AppliedTheme = themeName;
        Host.Look = WithReadableText(Look.TryFromName(themeName, out var look) ? look : Host.Look);
    }

    private static Look WithReadableText(Look look)
    {
        var type = look.Type.Clone();
        foreach (var role in Enum.GetValues<TextRole>())
        {
            type.Set(role, MathF.Max(type.Size(role), MinimumTextSize), FontWeight.Regular);
        }

        look.Type = type;
        return look;
    }

    #endregion
}
