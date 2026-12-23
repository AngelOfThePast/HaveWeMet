using System;
using System.Numerics;
using Dalamud.Interface.Utility;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace HaveWeMet;

public class CombinedWindow : MainWindowBase
{
    #region Fields

    private const string HeaderTitle = "Have We Met?";
    private const float WindowPaddingY = 8f;
    private const float AnimationSeconds = 0.25f;

    #endregion

    #region Properties

    private PlayerListComponent LeftPanel { get; }
    private PanelComponent RightPanel { get; }
    private IMainPresenter Presenter { get; }
    private bool IsPendingSizeUpdate { get; set; }
    private bool IsMinimized { get; set; }
    private float CollapseProgress { get; set; }
    private float HeaderBlockHeight { get; set; }
    private Vector2 LastSize { get; set; }

    #endregion

    #region Constructors

    public CombinedWindow(string window_name, PluginConfig config, PanelComponent right_panel, IMainPresenter presenter, ImGuiWindowFlags flags = ImGuiWindowFlags.None) : base(window_name, config, flags | ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)
    {
        this.Presenter = presenter;
        this.LeftPanel = new PlayerListComponent(this.Presenter);
        this.RightPanel = right_panel;
    }

    #endregion

    #region Start and Stop

    public override void Initialize()
    {
        this.SetWindowFlags();
        this.IsPendingSizeUpdate = true;
        this.UpdateWindowSizes();

        if (!Enum.IsDefined(this.Config.PanelType))
        {
            this.Config.PanelType = PanelType.None;
        }

        if (this.Config.MainWindowWidth < PlayerListLayout.MinimumWindowWidth)
        {
            this.Config.MainWindowWidth = PlayerListLayout.MinimumWindowWidth;
        }

        if (this.Config.MainWindowHeight < PlayerListLayout.MinimumWindowHeight)
        {
            this.Config.MainWindowHeight = PlayerListLayout.MinimumWindowHeight;
        }
    }

    #endregion

    #region Drawing

    public override void Draw()
    {
        DrawGlassBackground();
        var isSizeApplied = this.UpdateWindowSizes();
        var isAnimating = this.UpdateCollapseAnimation();

        var action = WindowHeader.Draw(HeaderTitle, this.IsMinimized, out var rowBottom);
        this.HeaderBlockHeight = rowBottom + WindowPaddingY;
        if (action == HeaderAction.ToggleMinimize)
        {
            this.IsMinimized = !this.IsMinimized;
        }
        else if (action == HeaderAction.Close)
        {
            this.ResetCollapse();
            this.IsOpen = false;
        }
        else if (!this.IsMinimized || isAnimating)
        {
            if (!isSizeApplied && !isAnimating && (ImGui.GetWindowSize() != this.LastSize || this.IsPendingSizeUpdate))
            {
                this.LastSize = ImGui.GetWindowSize();
                this.Config.MainWindowWidth = this.LastSize.X / ImGuiHelpers.GlobalScale;
                this.Config.MainWindowHeight = this.LastSize.Y / ImGuiHelpers.GlobalScale;
                ServiceContext.ConfigService.SaveConfig(this.Config);
            }

            this.LeftPanel.Draw();
            PanelDivider.Draw(this.Config);
            this.RightPanel.Draw();
        }
    }

    #endregion

    #region Layout

    private bool UpdateWindowSizes()
    {
        if (!this.IsPendingSizeUpdate)
        {
            this.SizeCondition = ImGuiCond.FirstUseEver;
            return false;
        }

        this.IsPendingSizeUpdate = false;
        if (this.IsMinimized || this.CollapseProgress > 0f)
        {
            return false;
        }

        this.SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(PlayerListLayout.MinimumWindowWidth, PlayerListLayout.MinimumWindowHeight),
            MaximumSize = new Vector2(PlayerListLayout.LargestWindowSize, PlayerListLayout.LargestWindowSize),
        };
        this.Size = new Vector2(this.Config.MainWindowWidth, this.Config.MainWindowHeight);
        this.SizeCondition = ImGuiCond.Always;
        return true;
    }

    private bool UpdateCollapseAnimation()
    {
        var target = this.IsMinimized ? 1f : 0f;
        if (this.CollapseProgress == target)
        {
            return false;
        }

        var step = ImGui.GetIO().DeltaTime / AnimationSeconds;
        this.CollapseProgress = target > this.CollapseProgress ? Math.Min(this.CollapseProgress + step, target) : Math.Max(this.CollapseProgress - step, target);

        var scale = ImGuiHelpers.GlobalScale;
        var collapsedHeight = this.HeaderBlockHeight / scale;
        var height = collapsedHeight + ((this.Config.MainWindowHeight - collapsedHeight) * (1f - Ease(this.CollapseProgress)));
        this.SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(PlayerListLayout.MinimumWindowWidth, this.CollapseProgress <= 0f ? PlayerListLayout.MinimumWindowHeight : collapsedHeight),
            MaximumSize = new Vector2(PlayerListLayout.LargestWindowSize, this.CollapseProgress >= 1f ? collapsedHeight : PlayerListLayout.LargestWindowSize),
        };
        this.Size = new Vector2(ImGui.GetWindowWidth() / scale, height);
        this.SizeCondition = ImGuiCond.Always;

        return true;
    }

    private static float Ease(float progress)
    {
        return progress < 0.5f ? 4f * progress * progress * progress : 1f - (MathF.Pow((-2f * progress) + 2f, 3f) / 2f);
    }

    private void ResetCollapse()
    {
        this.IsMinimized = false;
        this.CollapseProgress = 0f;
        this.IsPendingSizeUpdate = true;
    }

    #endregion

    #region Actions

    public void ShowPanel(PanelType panel_type)
    {
        this.Config.PanelType = panel_type;
        this.IsOpen = true;
        this.IsMinimized = false;
        this.IsPendingSizeUpdate = true;
    }

    public void HidePanel()
    {
        this.Config.PanelType = PanelType.None;
        this.IsPendingSizeUpdate = true;
    }

    public void TogglePanel(PanelType panel_type)
    {
        if (this.Config.PanelType == panel_type)
        {
            this.HidePanel();
        }
        else
        {
            this.ShowPanel(panel_type);
        }
    }

    public void RefreshWindowConfig()
    {
        this.Config.PanelType = PanelType.None;
        this.Presenter.ClosePlayer();
        this.SetWindowFlags();
    }

    #endregion
}
