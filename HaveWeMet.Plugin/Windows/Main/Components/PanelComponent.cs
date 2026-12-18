
namespace HaveWeMet;

public class PanelComponent : ViewComponent
{
    #region Fields

    private readonly PlayerComponent PlayerComponent;
    private readonly AddPlayerComponent AddPlayerComponent;
    private readonly SettingsComponent SettingsComponent;

    #endregion

    #region Constructors

    public PanelComponent(PlayerComponent playerComponent, AddPlayerComponent addPlayerComponent, SettingsComponent settingsComponent)
    {
        this.SettingsComponent = settingsComponent;
        this.PlayerComponent = playerComponent;
        this.AddPlayerComponent = addPlayerComponent;
    }

    #endregion

    #region Methods

    public override void Draw()
    {
        switch (this.Config.PanelType)
        {
            case PanelType.Player:
                this.PlayerComponent.Draw();
                break;
            case PanelType.AddPlayer:
                this.AddPlayerComponent.Draw();
                break;
            case PanelType.Encounter:
                this.PlayerComponent.EncounterPage.Draw();
                break;
            case PanelType.Session:
                this.PlayerComponent.SessionPage.Draw();
                break;
            case PanelType.Settings:
                this.SettingsComponent.DrawPage();
                break;
            case PanelType.None:
            default:
                break;
        }
    }

    #endregion
}
