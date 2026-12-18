using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows.Config.Components;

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
        if (WorkingConfig == null || !HasUnsavedChanges)
        {
            WorkingConfig = Config.PlayerConfig.Clone();
        }

        var drawnConfig = PlayerConfigComponent.DrawDefaultConfigTabs(Tabs, WorkingConfig, DrawSaveButton);
        if (!drawnConfig.IsChanged)
        {
            return;
        }

        drawnConfig.IsChanged = false;
        HasUnsavedChanges = true;
    }

    private void DrawSaveButton()
    {
        if (Helper.FooterButton(SaveLabel, SaveTooltip, HasUnsavedChanges))
        {
            Save();
        }
    }

    private void Save()
    {
        if (WorkingConfig == null)
        {
            return;
        }

        Config.PlayerConfig = WorkingConfig.Clone();
        ServiceContext.ConfigService.SaveConfig(Config);
        PlayerConfigService.PruneRedundantCategoryOverrides();
        PlayerConfigService.PruneRedundantPlayerOverrides();
        ServiceContext.PlayerDataService.RefreshAllPlayers();
        NotifyConfigChanged();
        HasUnsavedChanges = false;
    }

    #endregion
}
