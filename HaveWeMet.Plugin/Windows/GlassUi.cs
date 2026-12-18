using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Glasswork;
using Glasswork.Dalamud;

namespace HaveWeMet;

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

    public float Scale => this.Host.Scale;

    public Look Look => this.Host.Look;

    #endregion

    #region Constructors

    public GlassUi(IDalamudPluginInterface plugin_interface, IPluginLog log)
    {
        this.Host = new GlassworkHost(plugin_interface, log);
    }

    #endregion

    #region Methods

    public void BeginFrame()
    {
        this.ApplyConfiguredTheme();
        this.Host.BeginFrame();
    }

    public void EndFrame() => this.Host.EndFrame();

    public void DrawWindowBackground()
    {
        var look = this.Host.Look;
        this.Host.DrawWindowBackground(WindowRadius, look.GlassAmount, look.IsLight);
        this.DrawFamilyTint(look);
    }

    public void Dispose() => this.Host.Dispose();

    private void DrawFamilyTint(Look look)
    {
        var tint = look.Background.WithAlpha(FamilyTintStrength).ToAbgr();
        var position = ImGui.GetWindowPos();
        var bottomRight = position + ImGui.GetWindowSize();
        ImGui.GetWindowDrawList().AddRectFilled(position, bottomRight, tint, WindowRadius * this.Scale);
    }

    private void ApplyConfiguredTheme()
    {
        var config = ServiceContext.ConfigService.GetConfig();
        var themeName = GlassThemes.NameOf(config.GlassFamily, config.GlassLight);
        if (themeName == this.AppliedTheme)
        {
            return;
        }

        this.AppliedTheme = themeName;
        this.Host.Look = WithReadableText(Look.TryFromName(themeName, out var look) ? look : this.Host.Look);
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
