using System;
using System.Numerics;
using Dalamud.Interface.Utility;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Windows.Main.Components;
using HaveWeMet.Windows.Main.Presenters;
using HaveWeMet.Windows.Views;

namespace HaveWeMet.Windows.Main.Views;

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

    public Combined(string name, PluginConfig config, PlayerComponent playerComponent, AddPlayerComponent addPlayerComponent, IMainPresenter presenter, ImGuiWindowFlags flags = ImGuiWindowFlags.None)
        : base(name, config, flags | ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)
    {
        Presenter = presenter;
        PlayerListComponent = new PlayerListComponent(Presenter);
        PanelComponent = new PanelComponent(playerComponent, addPlayerComponent, presenter.Settings);
    }

    #endregion

    #region Methods

    public override void Draw()
    {
        DrawGlassBackground();
        var sizeApplied = UpdateWindowSizes();
        var isAnimating = UpdateCollapseAnimation();
        var headerActed = DrawHeader();
        if (headerActed || (IsMinimized && !isAnimating))
        {
            return;
        }

        if (!sizeApplied && !isAnimating)
        {
            CheckResize();
        }

        PlayerListComponent.Draw();
        PanelDivider.Draw(Config);
        PanelComponent.Draw();
    }

    public override void Initialize()
    {
        SetWindowFlags();
        IsPendingSizeUpdate = true;
        UpdateWindowSizes();
        ValidateWindowConfig();
    }

    public void RefreshWindowConfig()
    {
        Config.PanelType = PanelType.None;
        Presenter.ClosePlayer();
        SetWindowFlags();
    }

    public void ShowPanel(PanelType panelType)
    {
        Config.PanelType = panelType;
        IsOpen = true;
        IsMinimized = false;
        IsPendingSizeUpdate = true;
    }

    public void HidePanel()
    {
        Config.PanelType = PanelType.None;
        IsPendingSizeUpdate = true;
    }

    public void TogglePanel(PanelType panelType)
    {
        if (Config.PanelType == panelType)
        {
            HidePanel();
        }
        else
        {
            ShowPanel(panelType);
        }
    }

    private bool DrawHeader()
    {
        var action = WindowHeader.Draw(HeaderTitle, IsMinimized, out var rowBottom);
        HeaderBlockHeight = rowBottom + WindowPaddingY;
        switch (action)
        {
            case HeaderAction.ToggleMinimize:
                IsMinimized = !IsMinimized;
                break;
            case HeaderAction.Close:
                ResetCollapse();
                IsOpen = false;
                break;
        }

        return action is HeaderAction.ToggleMinimize or HeaderAction.Close;
    }

    private void CheckResize()
    {
        if (ImGui.GetWindowSize() != LastSize || IsPendingSizeUpdate)
        {
            LastSize = ImGui.GetWindowSize();
            Config.MainWindowWidth = LastSize.X / ImGuiHelpers.GlobalScale;
            Config.MainWindowHeight = LastSize.Y / ImGuiHelpers.GlobalScale;
            ServiceContext.ConfigService.SaveConfig(Config);
        }
    }

    private void ResetCollapse()
    {
        IsMinimized = false;
        CollapseProgress = 0f;
        IsPendingSizeUpdate = true;
    }

    private bool UpdateCollapseAnimation()
    {
        var target = IsMinimized ? 1f : 0f;
        if (CollapseProgress == target)
        {
            return false;
        }

        var step = ImGui.GetIO().DeltaTime / AnimationSeconds;
        CollapseProgress = target > CollapseProgress ? Math.Min(CollapseProgress + step, target) : Math.Max(CollapseProgress - step, target);
        ApplyAnimatedSize();
        return true;
    }

    private void ApplyAnimatedSize()
    {
        var scale = ImGuiHelpers.GlobalScale;
        var collapsedHeight = HeaderBlockHeight / scale;
        var height = collapsedHeight + ((Config.MainWindowHeight - collapsedHeight) * (1f - Ease(CollapseProgress)));
        var isExpanded = CollapseProgress <= 0f;
        var isCollapsed = CollapseProgress >= 1f;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(PlayerListLayout.MinimumWindowWidth, isExpanded ? PlayerListLayout.MinimumWindowHeight : collapsedHeight),
            MaximumSize = new Vector2(PlayerListLayout.LargestWindowSize, isCollapsed ? collapsedHeight : PlayerListLayout.LargestWindowSize),
        };
        Size = new Vector2(ImGui.GetWindowWidth() / scale, height);
        SizeCondition = ImGuiCond.Always;
    }

    private static float Ease(float progress) =>
        progress < 0.5f ? 4f * progress * progress * progress : 1f - (MathF.Pow((-2f * progress) + 2f, 3f) / 2f);

    private bool UpdateWindowSizes()
    {
        if (!IsPendingSizeUpdate)
        {
            SizeCondition = ImGuiCond.FirstUseEver;
            return false;
        }

        IsPendingSizeUpdate = false;
        if (IsMinimized || CollapseProgress > 0f)
        {
            return false;
        }

        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(PlayerListLayout.MinimumWindowWidth, PlayerListLayout.MinimumWindowHeight),
            MaximumSize = new Vector2(PlayerListLayout.LargestWindowSize, PlayerListLayout.LargestWindowSize),
        };
        Size = new Vector2(Config.MainWindowWidth, Config.MainWindowHeight);
        SizeCondition = ImGuiCond.Always;
        return true;
    }

    private void ValidateWindowConfig()
    {
        if (!Enum.IsDefined(Config.PanelType))
        {
            Config.PanelType = PanelType.None;
        }

        if (Config.MainWindowWidth < PlayerListLayout.MinimumWindowWidth)
        {
            Config.MainWindowWidth = PlayerListLayout.MinimumWindowWidth;
        }

        if (Config.MainWindowHeight < PlayerListLayout.MinimumWindowHeight)
        {
            Config.MainWindowHeight = PlayerListLayout.MinimumWindowHeight;
        }
    }

    #endregion
}
