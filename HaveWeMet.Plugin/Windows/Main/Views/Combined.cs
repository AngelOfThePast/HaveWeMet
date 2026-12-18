using System;
using System.Numerics;
using Dalamud.Interface.Utility;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace HaveWeMet;

public class Combined : HaveWeMetView, IViewWithPanel
{
    #region Fields

    private readonly PlayerListComponent PlayerListComponent;
    private readonly PanelComponent PanelComponent;
    private readonly IMainPresenter Presenter;
    private const string HeaderTitle = "Have We Met?";
    private const float WindowPaddingY = 8f;
    private const float AnimationSeconds = 0.25f;
    private bool IsPendingSizeUpdate;
    private bool IsMinimized;
    private float CollapseProgress;
    private float HeaderBlockHeight;
    private Vector2 LastSize;

    #endregion

    #region Constructors

    public Combined(string name, PluginConfig config, PlayerComponent player_component, AddPlayerComponent add_player_component, IMainPresenter presenter, ImGuiWindowFlags flags = ImGuiWindowFlags.None)
        : base(name, config, flags | ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)
    {
        this.Presenter = presenter;
        this.PlayerListComponent = new PlayerListComponent(this.Presenter);
        this.PanelComponent = new PanelComponent(player_component, add_player_component, presenter.Settings);
    }

    #endregion

    #region Methods

    public override void Draw()
    {
        DrawGlassBackground();
        var sizeApplied = this.UpdateWindowSizes();
        var isAnimating = this.UpdateCollapseAnimation();
        var headerActed = this.DrawHeader();
        if (headerActed ||
            (this.IsMinimized &&
             !isAnimating))
        {
            return;
        }

        if (!sizeApplied &&
            !isAnimating)
        {
            this.CheckResize();
        }

        this.PlayerListComponent.Draw();
        PanelDivider.Draw(this.Config);
        this.PanelComponent.Draw();
    }

    public override void Initialize()
    {
        this.SetWindowFlags();
        this.IsPendingSizeUpdate = true;
        this.UpdateWindowSizes();
        this.ValidateWindowConfig();
    }

    public void RefreshWindowConfig()
    {
        this.Config.PanelType = PanelType.None;
        this.Presenter.ClosePlayer();
        this.SetWindowFlags();
    }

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

    private bool DrawHeader()
    {
        var action = WindowHeader.Draw(HeaderTitle, this.IsMinimized, out var rowBottom);
        this.HeaderBlockHeight = rowBottom + WindowPaddingY;
        switch (action)
        {
            case HeaderAction.ToggleMinimize:
                this.IsMinimized = !this.IsMinimized;
                break;
            case HeaderAction.Close:
                this.ResetCollapse();
                this.IsOpen = false;
                break;
        }

        return action is HeaderAction.ToggleMinimize or HeaderAction.Close;
    }

    private void CheckResize()
    {
        if (ImGui.GetWindowSize() != this.LastSize ||
            this.IsPendingSizeUpdate)
        {
            this.LastSize = ImGui.GetWindowSize();
            this.Config.MainWindowWidth = this.LastSize.X / ImGuiHelpers.GlobalScale;
            this.Config.MainWindowHeight = this.LastSize.Y / ImGuiHelpers.GlobalScale;
            ServiceContext.ConfigService.SaveConfig(this.Config);
        }
    }

    private void ResetCollapse()
    {
        this.IsMinimized = false;
        this.CollapseProgress = 0f;
        this.IsPendingSizeUpdate = true;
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
        this.ApplyAnimatedSize();
        return true;
    }

    private void ApplyAnimatedSize()
    {
        var scale = ImGuiHelpers.GlobalScale;
        var collapsedHeight = this.HeaderBlockHeight / scale;
        var height = collapsedHeight + ((this.Config.MainWindowHeight - collapsedHeight) * (1f - Ease(this.CollapseProgress)));
        var isExpanded = this.CollapseProgress <= 0f;
        var isCollapsed = this.CollapseProgress >= 1f;
        this.SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(PlayerListLayout.MinimumWindowWidth, isExpanded ? PlayerListLayout.MinimumWindowHeight : collapsedHeight),
            MaximumSize = new Vector2(PlayerListLayout.LargestWindowSize, isCollapsed ? collapsedHeight : PlayerListLayout.LargestWindowSize),
        };
        this.Size = new Vector2(ImGui.GetWindowWidth() / scale, height);
        this.SizeCondition = ImGuiCond.Always;
    }

    private static float Ease(float progress)
    {
        return progress < 0.5f ? 4f * progress * progress * progress : 1f - (MathF.Pow((-2f * progress) + 2f, 3f) / 2f);
    }

    private bool UpdateWindowSizes()
    {
        if (!this.IsPendingSizeUpdate)
        {
            this.SizeCondition = ImGuiCond.FirstUseEver;
            return false;
        }

        this.IsPendingSizeUpdate = false;
        if (this.IsMinimized ||
            this.CollapseProgress > 0f)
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

    private void ValidateWindowConfig()
    {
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
}
