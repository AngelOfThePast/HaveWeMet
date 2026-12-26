using System.Numerics;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public abstract class WindowBase : Window
{
    #region Fields

    private const float IndentSpacing = 21f;
    private const float ChildBorderSize = 1;
    private const float RowSelectedAlpha = 0.28f;
    private const float RowHoveredAlpha = 0.18f;
    private const float RowActiveAlpha = 0.38f;

    #endregion

    #region Properties

    protected PluginConfig Config { get; }

    private ImGuiWindowFlags DefaultFlags { get; }

    private Vector2 CellPadding { get; } = new(4, 2);
    private Vector2 FramePadding { get; } = new(4, 3);
    private Vector2 ItemInnerSpacing { get; } = new(4, 4);
    private Vector2 ItemSpacing { get; } = new(8, 4);
    private Vector2 WindowPadding { get; } = new(8, 8);
    private ImRaii.StyleDisposable Style { get; set; } = null!;
    private ImRaii.ColorDisposable Colors { get; set; } = null!;

    #endregion

    #region Constructors

    // ReSharper disable once UnusedParameter.Local
    protected WindowBase(string window_name, PluginConfig config, ImGuiWindowFlags flags = ImGuiWindowFlags.None) : base(window_name, flags | ImGuiWindowFlags.NoBackground)
    {
        this.Config = config;
        this.DefaultFlags = flags | ImGuiWindowFlags.NoBackground;
        this.RespectCloseHotkey = false;
    }

    #endregion

    #region Start and Stop

    public abstract void Initialize();

    #endregion

    #region Drawing

    public override bool DrawConditions() => true;

    public override void PreDraw()
    {
        this.Style = ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, this.WindowPadding)
                           .Push(ImGuiStyleVar.FramePadding, this.FramePadding)
                           .Push(ImGuiStyleVar.CellPadding, this.CellPadding)
                           .Push(ImGuiStyleVar.ItemSpacing, this.ItemSpacing)
                           .Push(ImGuiStyleVar.ItemInnerSpacing, this.ItemInnerSpacing)
                           .Push(ImGuiStyleVar.IndentSpacing, IndentSpacing)
                           .Push(ImGuiStyleVar.ChildBorderSize, ChildBorderSize)
                           .Push(ImGuiStyleVar.WindowRounding, GlassUi.WindowRadius * Plugin.Glass.Scale)
                           .Push(ImGuiStyleVar.WindowBorderSize, 0f);
        var accent = Plugin.Glass.Look.Accent;
        this.Colors = ImRaii.PushColor(ImGuiCol.TitleBg, 0u)
                            .Push(ImGuiCol.TitleBgActive, 0u)
                            .Push(ImGuiCol.TitleBgCollapsed, 0u)
                            .Push(ImGuiCol.ResizeGrip, 0u)
                            .Push(ImGuiCol.ResizeGripHovered, 0u)
                            .Push(ImGuiCol.ResizeGripActive, 0u)
                            .Push(ImGuiCol.Header, accent.WithAlpha(RowSelectedAlpha).ToAbgr())
                            .Push(ImGuiCol.HeaderHovered, accent.WithAlpha(RowHoveredAlpha).ToAbgr())
                            .Push(ImGuiCol.HeaderActive, accent.WithAlpha(RowActiveAlpha).ToAbgr());
    }

    protected static void DrawGlassBackground() => Plugin.Glass.DrawWindowBackground();

    public override void PostDraw()
    {
        this.Colors.Dispose();
        this.Style.Dispose();
    }

    #endregion

    #region Layout

    protected void SetWindowFlags()
    {
        var flags = this.DefaultFlags;
        if (this.Config.IsWindowSizeLocked)
        {
            flags |= ImGuiWindowFlags.NoResize;
        }

        if (this.Config.IsWindowPositionLocked)
        {
            flags |= ImGuiWindowFlags.NoMove;
        }

        this.Flags = flags;
    }

    #endregion
}
