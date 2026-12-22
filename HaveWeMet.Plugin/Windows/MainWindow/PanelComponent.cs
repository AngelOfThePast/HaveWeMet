
namespace HaveWeMet;

public class PanelComponent : ComponentBase
{
    #region Fields

    private readonly PlayerComponent PlayerComponent;
    private readonly AddPlayerComponent AddPlayerComponent;
    private readonly SettingsComponent SettingsComponent;

    #endregion

    #region Constructors

    public PanelComponent(PlayerComponent player_component, AddPlayerComponent add_player_component, SettingsComponent settings_component)
    {
        this.SettingsComponent = settings_component;
        this.PlayerComponent = player_component;
        this.AddPlayerComponent = add_player_component;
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
