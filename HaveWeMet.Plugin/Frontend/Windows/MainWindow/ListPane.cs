using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public class ListPane : ScreenBase
{
    #region Fields

    private const ImGuiWindowFlags StaticPaneFlags = ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;

    #endregion

    #region Properties

    private IMainPresenter Presenter { get; }

    public PlayerListPage PlayerList { get; }

    public EncounterListPage EncounterList { get; }

    public OverworldListPage OverworldList { get; }

    public CharacterListPage CharacterList { get; }

    public SettingsListPage SettingsList { get; }

    private ListPageBase[] ListPages => [this.PlayerList, this.EncounterList, this.OverworldList, this.CharacterList];

    public ScreenBase ShownPage
    {
        get
        {
            if (this.Config.PanelType == PanelType.Settings)
            {
                return this.SettingsList;
            }

            return this.Config.MainListMode switch
            {
                MainListMode.Characters => this.CharacterList,
                MainListMode.Overworld => this.OverworldList,
                MainListMode.Encounters => this.EncounterList,
                _ => this.PlayerList,
            };
        }
    }

    #endregion

    #region Constructors

    public ListPane(IMainPresenter presenter)
    {
        this.Presenter = presenter;
        this.PlayerList = new PlayerListPage(presenter);
        this.EncounterList = new EncounterListPage(presenter);
        this.OverworldList = new OverworldListPage(presenter);
        this.CharacterList = new CharacterListPage(presenter);
        this.SettingsList = new SettingsListPage(presenter.Settings);
    }

    #endregion

    #region Drawing

    public override void Draw()
    {
        using var listPane = ImRaii.Child("###ListPane", new Vector2(PlayerListLayout.PanelWidth, 0), false, StaticPaneFlags);
        if (listPane.Success)
        {
            this.ShownPage.Draw();
        }
    }

    #endregion

    #region Actions

    public void Show(ListPageBase list_page)
    {
        if (this.ShownPage == list_page)
        {
            return;
        }

        this.Presenter.RememberOpenItem();
        if (this.Config.MainListMode != list_page.Mode)
        {
            this.Config.MainListMode = list_page.Mode;
            ServiceContext.ConfigService.SaveConfig(this.Config);
            foreach (var page in this.ListPages)
            {
                page.Invalidate();
            }

            this.Presenter.ClearCache();
        }

        this.Presenter.RestoreOpenItem(list_page.Mode);
    }

    public void ShowSettings()
    {
        this.Presenter.RememberOpenItem();
        this.Presenter.ShowPanel(PanelType.Settings);
    }

    #endregion
}
