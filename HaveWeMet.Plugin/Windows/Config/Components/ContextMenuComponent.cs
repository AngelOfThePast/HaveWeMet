using System;
using HaveWeMet.Domain;
using HaveWeMet.Resource;

namespace HaveWeMet.Windows.Config.Components;

public class ContextMenuComponent : ConfigViewComponent
{
    #region Fields

    public Action? UpdateContextMenu;

    #endregion

    #region Methods

    public override void Draw() => DrawControls();

    private void DrawControls()
    {
        DrawContextMenuToggle();
        DrawPartyFinderToggle();
    }

    private void DrawContextMenuToggle()
    {
        var showOpenInHaveWeMet = Config.ShowOpenInHaveWeMet;
        if (Helper.Checkbox(Language.ShowOpenHaveWeMet, ref showOpenInHaveWeMet))
        {
            Config.ShowOpenInHaveWeMet = showOpenInHaveWeMet;
            ServiceContext.ConfigService.SaveConfig(Config);
        }
    }

    private void DrawPartyFinderToggle()
    {
        var showPartyFinderButton = Config.ShowPartyFinderButton;
        if (Helper.Checkbox(SettingHelp.PartyFinderButtonLabel, ref showPartyFinderButton))
        {
            Config.ShowPartyFinderButton = showPartyFinderButton;
            ServiceContext.ConfigService.SaveConfig(Config);
        }
    }

    #endregion
}
