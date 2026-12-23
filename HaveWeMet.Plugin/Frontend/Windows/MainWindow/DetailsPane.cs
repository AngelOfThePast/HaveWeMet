namespace HaveWeMet;

public class DetailsPane : ScreenBase
{
    #region Properties

    private PlayerPage PlayerPage { get; }
    private EncounterPage EncounterPage { get; }
    private SessionPage SessionPage { get; }
    private SettingsPage Settings { get; }

    #endregion

    #region Constructors

    public DetailsPane(PlayerPage player_page, EncounterPage encounter_page, SessionPage session_page, SettingsPage settings)
    {
        this.PlayerPage = player_page;
        this.EncounterPage = encounter_page;
        this.SessionPage = session_page;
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
            case PanelType.Encounter:
                this.EncounterPage.Draw();
                break;
            case PanelType.Session:
                this.SessionPage.Draw();
                break;
            case PanelType.Settings:
                this.Settings.Draw();
                break;
        }
    }

    #endregion
}
