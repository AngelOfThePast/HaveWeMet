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
    private const int GlassStyleVarCount = 2;
    private const int GlassStyleColorCount = 9;
    private const float RowSelectedAlpha = 0.28f;
    private const float RowHoveredAlpha = 0.18f;
    private const float RowActiveAlpha = 0.38f;

    #endregion

    #region Properties

    protected IPluginConfig Config { get; }

    protected ImGuiWindowFlags DefaultFlags { get; }

    private Vector2 CellPadding { get; } = new(4, 2);
    private Vector2 FramePadding { get; } = new(4, 3);
    private Vector2 ItemInnerSpacing { get; } = new(4, 4);
    private Vector2 ItemSpacing { get; } = new(8, 4);
    private Vector2 WindowPadding { get; } = new(8, 8);
    private ImRaii.StyleDisposable Style { get; set; } = null!;

    #endregion

    #region Constructors

    // ReSharper disable once UnusedParameter.Local
    protected WindowBase(string window_name, IPluginConfig config, ImGuiWindowFlags flags = ImGuiWindowFlags.None) : base(window_name, flags | ImGuiWindowFlags.NoBackground)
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
                      .Push(ImGuiStyleVar.ChildBorderSize, ChildBorderSize);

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

    protected static void DrawGlassBackground() => Plugin.Glass.DrawWindowBackground();

    public override void PostDraw()
    {
        ImGui.PopStyleColor(GlassStyleColorCount);
        ImGui.PopStyleVar(GlassStyleVarCount);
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
