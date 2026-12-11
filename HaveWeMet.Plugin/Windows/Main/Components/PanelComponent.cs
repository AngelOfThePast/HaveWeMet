using HaveWeMet.Models;
using HaveWeMet.Windows.Config.Components;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows.Main.Components;

public class PanelComponent : ViewComponent
{
    private readonly PlayerComponent PlayerComponent;
    private readonly AddPlayerComponent AddPlayerComponent;
    private readonly SettingsComponent SettingsComponent;

    public PanelComponent(PlayerComponent playerComponent, AddPlayerComponent addPlayerComponent, SettingsComponent settingsComponent)
    {
        SettingsComponent = settingsComponent;
        PlayerComponent = playerComponent;
        AddPlayerComponent = addPlayerComponent;
    }

    public override void Draw()
    {
        switch (Config.PanelType)
        {
            case PanelType.Player:
                PlayerComponent.Draw();
                break;
            case PanelType.AddPlayer:
                AddPlayerComponent.Draw();
                break;
            case PanelType.Encounter:
                PlayerComponent.EncounterPage.Draw();
                break;
            case PanelType.Session:
                PlayerComponent.SessionPage.Draw();
                break;
            case PanelType.Settings:
                SettingsComponent.DrawPage();
                break;
            case PanelType.None:
            default:
                break;
        }
    }
}
