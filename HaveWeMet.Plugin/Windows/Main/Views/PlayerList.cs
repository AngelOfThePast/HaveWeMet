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

public class PlayerList : HaveWeMetView, IViewWithPanel
{
    #region Fields

    private readonly IMainPresenter Presenter;
    private readonly PlayerListComponent PlayerListComponent;
    private bool IsPendingSizeUpdate;
    private Vector2 LastSize;
    public event OpenPanelViewDelegate? OnOpenPanelView;

    #endregion

    #region Constructors

    public PlayerList(string name, PluginConfig config, IMainPresenter presenter, ImGuiWindowFlags flags = ImGuiWindowFlags.None) : base(name, config, flags)
    {
        Presenter = presenter;
        PlayerListComponent = new PlayerListComponent(presenter);
    }

    #endregion

    #region Methods

    public override void Draw()
    {
        DrawGlassBackground();
        UpdateWindowSizes();
        CheckResize();
        PlayerListComponent.Draw();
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

    public void HidePanel()
    {
        Config.PanelType = PanelType.None;
        IsPendingSizeUpdate = true;
    }

    public void ShowPanel(PanelType panelType)
    {
        Config.PanelType = panelType;
        OnOpenPanelView?.Invoke();
        IsOpen = true;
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

    private void CheckResize()
    {
        if (ImGui.GetWindowSize() != LastSize)
        {
            LastSize = ImGui.GetWindowSize();
            Config.MainWindowHeight = LastSize.Y / ImGuiHelpers.GlobalScale;
            ServiceContext.ConfigService.SaveConfig(Config);
        }
    }

    private void UpdateWindowSizes()
    {
        if (!IsPendingSizeUpdate)
        {
            SizeCondition = ImGuiCond.FirstUseEver;
            return;
        }

        IsPendingSizeUpdate = false;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(PlayerListLayout.ListOnlyWindowWidth, PlayerListLayout.MinimumWindowHeight),
            MaximumSize = new Vector2(PlayerListLayout.ListOnlyWindowWidth, PlayerListLayout.LargestWindowSize),
        };
        Size = new Vector2(PlayerListLayout.ListOnlyWindowWidth, Config.MainWindowHeight);
        SizeCondition = ImGuiCond.Always;
    }

    private void ValidateWindowConfig()
    {
        if (!Enum.IsDefined(Config.PanelType))
        {
            Config.PanelType = PanelType.None;
        }

        if (Config.MainWindowHeight < PlayerListLayout.MinimumWindowHeight)
        {
            Config.MainWindowHeight = PlayerListLayout.MinimumWindowHeight;
        }
    }

    #endregion

    #region Nested Classes

    public delegate void OpenPanelViewDelegate();

    #endregion
}
