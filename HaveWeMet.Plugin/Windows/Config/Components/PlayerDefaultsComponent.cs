
namespace HaveWeMet;

public class PlayerDefaultsComponent : ConfigViewComponent
{
    #region Fields

    private const string SaveLabel = "Save";
    private const string SaveTooltip = "Saving player settings defaults updates every player who uses the default. Players with a custom setting that now matches the default go back to using it.";
    private readonly PillTabs Tabs = new("PlayerDefaultsTabs");
    private PlayerConfig? WorkingConfig;
    private bool HasUnsavedChanges;

    #endregion

    #region Methods

    public override void Draw()
    {
        if (this.WorkingConfig == null ||
            !this.HasUnsavedChanges)
        {
            this.WorkingConfig = this.Config.PlayerConfig.Clone();
        }

        var drawnConfig = PlayerConfigComponent.DrawDefaultConfigTabs(this.Tabs, this.WorkingConfig, this.DrawSaveButton);
        if (!drawnConfig.IsChanged)
        {
            return;
        }

        drawnConfig.IsChanged = false;
        this.HasUnsavedChanges = true;
    }

    private void DrawSaveButton()
    {
        if (Helper.FooterButton(SaveLabel, SaveTooltip, this.HasUnsavedChanges))
        {
            this.Save();
        }
    }

    private void Save()
    {
        if (this.WorkingConfig == null)
        {
            return;
        }

        this.Config.PlayerConfig = this.WorkingConfig.Clone();
        ServiceContext.ConfigService.SaveConfig(this.Config);
        PlayerConfigService.PruneRedundantCategoryOverrides();
        PlayerConfigService.PruneRedundantPlayerOverrides();
        ServiceContext.PlayerDataService.RefreshAllPlayers();
        this.NotifyConfigChanged();
        this.HasUnsavedChanges = false;
    }

    #endregion
}
