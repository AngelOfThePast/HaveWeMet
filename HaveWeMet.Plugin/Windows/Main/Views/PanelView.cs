using System;
using System.Numerics;
using Dalamud.Interface.Utility;
using Dalamud.Bindings.ImGui;
using HaveWeMet.Models;
using HaveWeMet.Windows.Main.Components;
using HaveWeMet.Windows.Main.Presenters;
using HaveWeMet.Windows.Views;

namespace HaveWeMet.Windows.Main.Views;

public class PanelView : HaveWeMetView
{
    #region Fields

    private readonly IMainPresenter Presenter;
    private readonly PanelComponent PanelComponent;

    #endregion

    #region Constructors

    public PanelView(string name, PluginConfig config, PlayerComponent playerComponent, AddPlayerComponent addPlayerComponent, IMainPresenter presenter, ImGuiWindowFlags flags = ImGuiWindowFlags.None) : base(name, config, flags)
    {
        Size = new Vector2(730f, 380f);
        Presenter = presenter;
        PanelComponent = new PanelComponent(playerComponent, addPlayerComponent, presenter.Settings);
    }

    #endregion

    #region Methods

    public override bool DrawConditions()
    {
        if (!base.DrawConditions())
        {
            return false;
        }

        if (Config.PanelType == PanelType.None)
        {
            return false;
        }

        return true;
    }

    public override void Draw()
    {
        DrawGlassBackground();
        Size = ImGui.GetWindowSize() / ImGuiHelpers.GlobalScale;
        PanelComponent.Draw();
    }

    public override void OnClose()
    {
        Presenter.ClosePlayer();
        Config.PanelType = PanelType.None;
    }

    public override void Initialize()
    {
        SetWindowFlags();
        ValidateWindowConfig();
    }

    public void ResetWindow()
    {
        Config.PanelType = PanelType.None;
        SetWindowFlags();
    }

    private void ValidateWindowConfig()
    {
        if (!Enum.IsDefined(Config.PanelType))
        {
            Config.PanelType = PanelType.None;
        }

        if (Size.HasValue)
        {
            if (Size.Value.X < 0f || Size.Value.Y < 0f)
            {
                Size = new Vector2(730f, 380f);
            }
        }
        else
        {
            Size = new Vector2(730f, 380f);
        }
    }

    #endregion
}
