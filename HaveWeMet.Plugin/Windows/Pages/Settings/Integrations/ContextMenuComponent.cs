namespace HaveWeMet;

public class ContextMenuComponent : ConfigComponentBase
{
    #region Drawing

    public override void Draw()
    {
        var showOpenInHaveWeMet = this.Config.ShowOpenInHaveWeMet;
        if (SettingControls.ToggleRow(Language.ShowOpenHaveWeMet, ref showOpenInHaveWeMet))
        {
            this.Config.ShowOpenInHaveWeMet = showOpenInHaveWeMet;
            ServiceContext.ConfigService.SaveConfig(this.Config);
        }

        var showPartyFinderButton = this.Config.ShowPartyFinderButton;
        if (SettingControls.ToggleRow(Language.PartyFinderButton, ref showPartyFinderButton))
        {
            this.Config.ShowPartyFinderButton = showPartyFinderButton;
            ServiceContext.ConfigService.SaveConfig(this.Config);
        }

        var showNameplateMarks = this.Config.ShowNameplateMarks;
        if (SettingControls.ToggleRow(Language.NameplateMarks, ref showNameplateMarks))
        {
            this.Config.ShowNameplateMarks = showNameplateMarks;
            ServiceContext.ConfigService.SaveConfig(this.Config);
            NameplateHandler.RedrawNameplates();
        }
    }

    #endregion
}
