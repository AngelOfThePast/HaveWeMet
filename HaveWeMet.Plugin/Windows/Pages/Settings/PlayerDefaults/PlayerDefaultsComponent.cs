namespace HaveWeMet;

public class PlayerDefaultsComponent : ConfigComponentBase
{
    #region Properties

    private PillTabs Tabs { get; } = new("PlayerDefaultsTabs");
    private PlayerConfig? WorkingConfig { get; set; }
    private bool HasUnsavedChanges { get; set; }

    #endregion

    #region Drawing

    public override void Draw()
    {
        if (this.WorkingConfig == null || !this.HasUnsavedChanges)
        {
            this.WorkingConfig = this.Config.PlayerConfig.Clone();
        }

        var drawnConfig = PlayerConfigComponent.DrawDefaultConfigTabs(this.Tabs, this.WorkingConfig, has_footer: true);
        this.DrawSaveButton();
        if (drawnConfig.IsChanged)
        {
            drawnConfig.IsChanged = false;
            this.HasUnsavedChanges = true;
        }
    }

    private void DrawSaveButton()
    {
        if (FooterButton.DrawRight(Language.Save, Language.SavePlayerDefaultsTooltip, this.HasUnsavedChanges) && this.WorkingConfig != null)
        {
            this.Config.PlayerConfig = this.WorkingConfig.Clone();
            ServiceContext.ConfigService.SaveConfig(this.Config);
            PlayerConfigService.PruneRedundantGroupOverrides();
            PlayerConfigService.PruneRedundantPlayerOverrides();
            ServiceContext.PlayerDataService.RefreshAllPlayers();
            this.NotifyConfigChanged();
            this.HasUnsavedChanges = false;
        }
    }

    #endregion
}
