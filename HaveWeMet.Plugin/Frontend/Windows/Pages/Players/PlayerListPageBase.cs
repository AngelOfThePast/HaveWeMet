using Dalamud.Interface;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public abstract class PlayerListPageBase : ListPageBase
{
    #region Constructors

    protected PlayerListPageBase(IMainPresenter presenter, string delete_prompt_id) : base(presenter, delete_prompt_id) { }

    #endregion

    #region Drawing

    protected void DrawOpenOrClose(Player clicked_player)
    {
        if (this.IsOpen(clicked_player))
        {
            if (GlassMenu.Item(Language.ClosePlayer, FontAwesomeIcon.Times))
            {
                this.ClosePlayer();
            }
        }
        else if (GlassMenu.Item(Language.OpenPlayer, FontAwesomeIcon.User))
        {
            this.Presenter.OpenPlayer(clicked_player);
        }
    }

    #endregion

    #region Layout

    protected static float RowHeight(Player listed_player)
    {
        using var font = Plugin.Fonts.PlayerList.Push();
        return ImGui.GetTextLineHeight();
    }

    #endregion

    #region Actions

    protected void ToggleOpen(Player clicked_player)
    {
        if (this.IsOpen(clicked_player) && this.Config.PanelType == PanelType.Player)
        {
            this.ClosePlayer();
        }
        else
        {
            this.Presenter.OpenPlayer(clicked_player);
        }
    }

    protected void CloseIfOpen(Player clicked_player)
    {
        if (this.IsOpen(clicked_player))
        {
            this.ClosePlayer();
        }
    }

    private void ClosePlayer()
    {
        this.Presenter.ClosePlayer();
        this.Presenter.HidePanel();
    }

    #endregion

    #region Answers

    protected bool IsOpen(Player listed_player) => this.Presenter.SelectedPlayer?.Id == listed_player.Id;

    #endregion
}
