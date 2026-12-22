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
        var showOpenInHaveWeMet = this.Config.ShowOpenInHaveWeMet;
        if (Helper.Checkbox(Language.ShowOpenHaveWeMet, ref showOpenInHaveWeMet))
        {
            this.Config.ShowOpenInHaveWeMet = showOpenInHaveWeMet;
            ServiceContext.ConfigService.SaveConfig(this.Config);
        }

        var showPartyFinderButton = this.Config.ShowPartyFinderButton;
        if (Helper.Checkbox(SettingHelp.PartyFinderButtonLabel, ref showPartyFinderButton))
        {
            this.Config.ShowPartyFinderButton = showPartyFinderButton;
            ServiceContext.ConfigService.SaveConfig(this.Config);
        }

        var showNameplateMarks = this.Config.ShowNameplateMarks;
        if (Helper.Checkbox(SettingHelp.NameplateMarksLabel, ref showNameplateMarks))
        {
            this.Config.ShowNameplateMarks = showNameplateMarks;
            ServiceContext.ConfigService.SaveConfig(this.Config);
            NameplateHandler.RedrawNameplates();
        }
    }

    #endregion
}
