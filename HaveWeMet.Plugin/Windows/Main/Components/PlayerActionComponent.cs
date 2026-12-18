using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Main.Presenters;

namespace HaveWeMet.Windows.Main.Components;

public class PlayerActionComponent : ViewComponent
{
    #region Fields

    private const string DeletePlayerQuestion = "Delete player {0}?";
    private const string DeleteHistoryQuestion = "Delete {0}'s name, world and appearance history?";
    private readonly IMainPresenter Presenter;
    private readonly ConfirmPrompt DeletePrompt = new("##PlayerActionDeletePrompt");

    #endregion

    #region Constructors

    public PlayerActionComponent(IMainPresenter presenter)
    {
        Presenter = presenter;
    }

    #endregion

    #region Methods

    public override void Draw()
    {
        DeletePrompt.Draw();
        var player = Presenter.GetSelectedPlayer();
        if (player == null)
        {
            return;
        }

        using var child = ImRaii.Child("###PlayerAction", new Vector2(-1, 0), false);
        if (!child.Success)
        {
            return;
        }

        var buttonSize = ImGuiHelpers.ScaledVector2(120f, 25f);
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

        if (GlassControls.Button(Language.Reset, buttonSize))
        {
            PlayerConfigService.ResetPlayerConfig(player.Id);
            PlayerCategoryService.RemovePlayerAddedGroups(player.Id);
            PlayerTagService.UnassignTagsFromPlayer(player.Id);
            Presenter.ClosePlayer();
            Presenter.HidePanel();
        }

        if (GlassControls.Button(Language.Delete, buttonSize))
        {
            DeletePrompt.AskToDeleteOrBatch(string.Format(DeletePlayerQuestion, player.Name), ConfirmPrompt.PlayersName, () => RunAndClose(() => ServiceContext.PlayerDataService.DeletePlayer(player.Id)), () => Presenter.OpenBatchDelete(DataActionType.DeletePlayers));
        }

        if (GlassControls.Button(Language.DeleteHistory, buttonSize))
        {
            DeletePrompt.AskToDelete(string.Format(DeleteHistoryQuestion, player.Name), () => RunAndClose(() => ServiceContext.PlayerDataService.DeleteHistory(player.Id)));
        }
    }

    private void RunAndClose(System.Action action)
    {
        action();
        Presenter.ClosePlayer();
        Presenter.HidePanel();
    }

    #endregion
}
