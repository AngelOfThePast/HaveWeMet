using System;
using System.Numerics;
using Dalamud.Interface.Utility;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace HaveWeMet;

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
        this.Presenter = presenter;
        this.PlayerListComponent = new PlayerListComponent(presenter);
    }

    #endregion

    #region Methods

    public override void Draw()
    {
        DrawGlassBackground();
        this.UpdateWindowSizes();
        this.CheckResize();
        this.PlayerListComponent.Draw();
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

    public void HidePanel()
    {
        this.Config.PanelType = PanelType.None;
        this.IsPendingSizeUpdate = true;
    }

    public void ShowPanel(PanelType panel_type)
    {
        this.Config.PanelType = panel_type;
        this.OnOpenPanelView?.Invoke();
        this.IsOpen = true;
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

    private void CheckResize()
    {
        if (ImGui.GetWindowSize() != this.LastSize)
        {
            this.LastSize = ImGui.GetWindowSize();
            this.Config.MainWindowHeight = this.LastSize.Y / ImGuiHelpers.GlobalScale;
            ServiceContext.ConfigService.SaveConfig(this.Config);
        }
    }

    private void UpdateWindowSizes()
    {
        if (!this.IsPendingSizeUpdate)
        {
            this.SizeCondition = ImGuiCond.FirstUseEver;
            return;
        }

        this.IsPendingSizeUpdate = false;
        this.SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(PlayerListLayout.ListOnlyWindowWidth, PlayerListLayout.MinimumWindowHeight),
            MaximumSize = new Vector2(PlayerListLayout.ListOnlyWindowWidth, PlayerListLayout.LargestWindowSize),
        };
        this.Size = new Vector2(PlayerListLayout.ListOnlyWindowWidth, this.Config.MainWindowHeight);
        this.SizeCondition = ImGuiCond.Always;
    }

    private void ValidateWindowConfig()
    {
        if (!Enum.IsDefined(this.Config.PanelType))
        {
            this.Config.PanelType = PanelType.None;
        }

        if (this.Config.MainWindowHeight < PlayerListLayout.MinimumWindowHeight)
        {
            this.Config.MainWindowHeight = PlayerListLayout.MinimumWindowHeight;
        }
    }

    #endregion

    #region Nested Classes

    public delegate void OpenPanelViewDelegate();

    #endregion
}
