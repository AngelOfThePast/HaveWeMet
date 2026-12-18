using System;

namespace HaveWeMet;

public class ContextMenuComponent : ConfigViewComponent
{
    #region Fields

    public Action? UpdateContextMenu;

    #endregion

    #region Methods

    public override void Draw()
    {
        this.DrawControls();
    }

    private void DrawControls()
    {
        this.DrawContextMenuToggle();
        this.DrawPartyFinderToggle();
    }

    private void DrawContextMenuToggle()
    {
        var showOpenInHaveWeMet = this.Config.ShowOpenInHaveWeMet;
        if (Helper.Checkbox(Language.ShowOpenHaveWeMet, ref showOpenInHaveWeMet))
        {
            this.Config.ShowOpenInHaveWeMet = showOpenInHaveWeMet;
            ServiceContext.ConfigService.SaveConfig(this.Config);
        }
    }

    private void DrawPartyFinderToggle()
    {
        var showPartyFinderButton = this.Config.ShowPartyFinderButton;
        if (Helper.Checkbox(SettingHelp.PartyFinderButtonLabel, ref showPartyFinderButton))
        {
            this.Config.ShowPartyFinderButton = showPartyFinderButton;
            ServiceContext.ConfigService.SaveConfig(this.Config);
        }
    }

    #endregion
}
