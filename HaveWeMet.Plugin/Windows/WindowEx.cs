using System.Numerics;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Dalamud.Bindings.ImGui;
using HaveWeMet.Models;

namespace HaveWeMet.Windows;

/// <inheritdoc />
public abstract class WindowEx : Window
{
    #region Fields

    /// <summary>
    /// Plugin Configuration.
    /// </summary>
    protected readonly IPluginConfig Config;
    /// <summary>
    /// Default window flags.
    /// </summary>
    protected readonly ImGuiWindowFlags DefaultFlags;
    private const float IndentSpacing = 21f;
    private const float ChildBorderSize = 1;
    private const int GlassStyleVarCount = 2;
    private const int GlassStyleColorCount = 9;
    private const float RowSelectedAlpha = 0.28f;
    private const float RowHoveredAlpha = 0.18f;
    private const float RowActiveAlpha = 0.38f;
    private readonly Vector2 CellPadding = new(4, 2);
    private readonly Vector2 FramePadding = new(4, 3);
    private readonly Vector2 ItemInnerSpacing = new(4, 4);
    private readonly Vector2 ItemSpacing = new(8, 4);
    private readonly Vector2 WindowPadding = new(8, 8);
    private ImRaii.StyleDisposable Style = null!;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="WindowEx" /> class.
    /// </summary>
    /// <param name="name">window name.</param>
    /// <param name="config">plugin configuration.</param>
    /// <param name="flags">window flags.</param>
    // ReSharper disable once UnusedParameter.Local
    protected WindowEx(string name, IPluginConfig config, ImGuiWindowFlags flags = ImGuiWindowFlags.None) : base(name, flags | ImGuiWindowFlags.NoBackground)
    {
        Config = config;
        DefaultFlags = flags | ImGuiWindowFlags.NoBackground;
        RespectCloseHotkey = false;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Function to invoke on pre-enable.
    /// </summary>
    public abstract void Initialize();

    /// <summary>
    /// Additional conditions for the window to be drawn, regardless of its open-state.
    /// Checks if logged in and logged in state toggle.
    /// </summary>
    /// <returns>
    /// True if the window should be drawn, false otherwise.
    /// </returns>
    public override bool DrawConditions()
    {
        return true;
    }

    /// <summary>
    /// Code to be executed before conditionals are applied and the window is drawn.
    /// Enforces default padding and spacing styles.
    /// </summary>
    public override void PreDraw()
    {
        Style = ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, WindowPadding)
                      .Push(ImGuiStyleVar.FramePadding, FramePadding)
                      .Push(ImGuiStyleVar.CellPadding, CellPadding)
                      .Push(ImGuiStyleVar.ItemSpacing, ItemSpacing)
                      .Push(ImGuiStyleVar.ItemInnerSpacing, ItemInnerSpacing)
                      .Push(ImGuiStyleVar.IndentSpacing, IndentSpacing)
                      .Push(ImGuiStyleVar.ChildBorderSize, ChildBorderSize);
        PushGlassStyle();
    }

    /// <summary>
    /// Code to be executed after the window is drawn.
    /// Enforces default padding and spacing styles.
    /// </summary>
    public override void PostDraw()
    {
        PopGlassStyle();
        Style.Dispose();
    }

    protected static void DrawGlassBackground() => Plugin.Glass.DrawWindowBackground();

    /// <summary>
    /// Updates dynamic window flags.
    /// </summary>
    private static void PushGlassStyle()
    {
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, GlassUi.WindowRadius * Plugin.Glass.Scale);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.PushStyleColor(ImGuiCol.TitleBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.TitleBgActive, 0u);
        ImGui.PushStyleColor(ImGuiCol.TitleBgCollapsed, 0u);
        ImGui.PushStyleColor(ImGuiCol.ResizeGrip, 0u);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripHovered, 0u);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripActive, 0u);
        var accent = Plugin.Glass.Look.Accent;
        ImGui.PushStyleColor(ImGuiCol.Header, accent.WithAlpha(RowSelectedAlpha).ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.HeaderHovered, accent.WithAlpha(RowHoveredAlpha).ToAbgr());
        ImGui.PushStyleColor(ImGuiCol.HeaderActive, accent.WithAlpha(RowActiveAlpha).ToAbgr());
    }

    private static void PopGlassStyle()
    {
        ImGui.PopStyleColor(GlassStyleColorCount);
        ImGui.PopStyleVar(GlassStyleVarCount);
    }

    protected void SetWindowFlags()
    {
        var flags = DefaultFlags;
        if (Config.IsWindowSizeLocked)
        {
            flags |= ImGuiWindowFlags.NoResize;
        }

        if (Config.IsWindowPositionLocked)
        {
            flags |= ImGuiWindowFlags.NoMove;
        }

        Flags = flags;
    }

    #endregion
}
