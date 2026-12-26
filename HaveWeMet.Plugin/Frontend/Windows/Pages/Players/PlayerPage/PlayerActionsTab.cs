using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public class PlayerActionsTab : ScreenBase
{
    #region Fields

    private const float ButtonWidth = 120f;

    #endregion

    #region Properties

    private IMainPresenter Presenter { get; }
    private ConfirmPrompt DeletePrompt { get; } = new("##PlayerActionDeletePrompt");

    #endregion

    #region Constructors

    public PlayerActionsTab(IMainPresenter presenter)
    {
        this.Presenter = presenter;
    }

    #endregion

    #region Drawing

    public override void Draw()
    {
        this.DeletePrompt.Draw();
        var player = this.Presenter.SelectedPlayer;
        if (player == null)
        {
            return;
        }

        using var child = ImRaii.Child("###PlayerAction", new Vector2(-1, 0), false);
        if (!child.Success)
        {
            return;
        }

        ImGuiHelpers.ScaledDummy(1f);
        using (ImRaii.PushColor(ImGuiCol.Text, ImGuiColors.DalamudYellow))
        {
            using (ImRaii.PushFont(UiBuilder.IconFont))
            {
                ImGui.TextUnformatted(FontAwesomeIcon.ExclamationTriangle.ToIconString());
            }

            ImGui.SameLine();
            ImGui.TextUnformatted(Language.WarningZone);
        }

        ImGuiHelpers.ScaledDummy(1f);

        if (GlassControls.Button(Language.Reset, ButtonWidth))
        {
            this.DeletePrompt.AskToConfirm(string.Format(Language.ResetPlayerQuestion, player.Name), Language.Reset, () => this.ResetPlayer(player.Id));
        }

        if (GlassControls.Button(Language.Delete, ButtonWidth))
        {
            this.DeletePrompt.AskToDeleteOrBatch(string.Format(Language.DeletePlayerQuestion, player.Name), Language.BatchDeletePlayersNote, () => this.DeletePlayer(player.Id), () => this.Presenter.OpenBatchDelete(DeletionType.DeletePlayers));
        }

        if (GlassControls.Button(Language.DeleteHistory, ButtonWidth))
        {
            this.DeletePrompt.AskToDelete(string.Format(Language.DeleteHistoryQuestion, player.Name), () => this.DeleteHistory(player.Id));
        }
    }

    #endregion

    #region Actions

    private void ResetPlayer(int player_id)
    {
        PlayerConfigService.RestorePlayerDefaults(player_id);
        PlayerGroupService.RemovePlayerAddedGroups(player_id);
        PlayerTagService.UnassignTagsFromPlayer(player_id);
        this.CloseThePlayer();
    }

    private void DeletePlayer(int player_id)
    {
        ServiceContext.PlayerDataService.DeletePlayer(player_id);
        this.CloseThePlayer();
    }

    private void DeleteHistory(int player_id)
    {
        ServiceContext.PlayerDataService.DeleteHistory(player_id);
        this.CloseThePlayer();
    }

    private void CloseThePlayer()
    {
        this.Presenter.ClosePlayer();
        this.Presenter.HidePanel();
    }

    #endregion
}
