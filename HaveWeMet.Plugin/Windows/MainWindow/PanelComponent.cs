namespace HaveWeMet;

public class PanelComponent : ComponentBase
{
    #region Properties

    private PlayerComponent PlayerPage { get; }
    private EncounterPageComponent EncounterPage { get; }
    private SessionPageComponent SessionPage { get; }
    private AddPlayerComponent AddPlayerPage { get; }
    private SettingsComponent Settings { get; }

    #endregion

    #region Constructors

    public PanelComponent(PlayerComponent player_page, EncounterPageComponent encounter_page, SessionPageComponent session_page, AddPlayerComponent add_player_page, SettingsComponent settings)
    {
        this.PlayerPage = player_page;
        this.EncounterPage = encounter_page;
        this.SessionPage = session_page;
        this.AddPlayerPage = add_player_page;
        this.Settings = settings;
    }

    #endregion

    #region Drawing

    public override void Draw()
    {
        switch (this.Config.PanelType)
        {
            case PanelType.Player:
                this.PlayerPage.Draw();
                break;
            case PanelType.AddPlayer:
                this.AddPlayerPage.Draw();
                break;
            case PanelType.Encounter:
                this.EncounterPage.Draw();
                break;
            case PanelType.Session:
                this.SessionPage.Draw();
                break;
            case PanelType.Settings:
                this.Settings.DrawPage();
                break;
        }
    }

    #endregion
}
