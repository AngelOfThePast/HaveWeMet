using System;
using System.Numerics;
using Dalamud.Interface.Utility;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public class PanelView : HaveWeMetView
{
    #region Fields

    private readonly IMainPresenter Presenter;
    private readonly PanelComponent PanelComponent;

    #endregion

    #region Constructors

    public PanelView(string name, PluginConfig config, PlayerComponent player_component, AddPlayerComponent add_player_component, IMainPresenter presenter, ImGuiWindowFlags flags = ImGuiWindowFlags.None) : base(name, config, flags)
    {
        this.Size = new Vector2(730f, 380f);
        this.Presenter = presenter;
        this.PanelComponent = new PanelComponent(player_component, add_player_component, presenter.Settings);
    }

    #endregion

    #region Methods

    public override bool DrawConditions()
    {
        if (!base.DrawConditions())
        {
            return false;
        }

        if (this.Config.PanelType == PanelType.None)
        {
            return false;
        }

        return true;
    }

    public override void Draw()
    {
        DrawGlassBackground();
        this.Size = ImGui.GetWindowSize() / ImGuiHelpers.GlobalScale;
        this.PanelComponent.Draw();
    }

    public override void OnClose()
    {
        this.Presenter.ClosePlayer();
        this.Config.PanelType = PanelType.None;
    }

    public override void Initialize()
    {
        this.SetWindowFlags();
        this.ValidateWindowConfig();
    }

    public void ResetWindow()
    {
        this.Config.PanelType = PanelType.None;
        this.SetWindowFlags();
    }

    private void ValidateWindowConfig()
    {
        if (!Enum.IsDefined(this.Config.PanelType))
        {
            this.Config.PanelType = PanelType.None;
        }

        if (this.Size.HasValue)
        {
            if (this.Size.Value.X < 0f ||
                this.Size.Value.Y < 0f)
            {
                this.Size = new Vector2(730f, 380f);
            }
        }
        else
        {
            this.Size = new Vector2(730f, 380f);
        }
    }

    #endregion
}
