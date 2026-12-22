using System.Numerics;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public class PlayerHistoryComponent : ComponentBase
{
    #region Fields

    private readonly IMainPresenter Presenter;
    private const float SameLineOffset1 = 120f;

    #endregion

    #region Constructors

    public PlayerHistoryComponent(IMainPresenter presenter)
    {
        this.Presenter = presenter;
    }

    #endregion

    #region Methods

    public override void Draw()
    {
        var player = this.Presenter.GetSelectedPlayer();
        if (player == null)
        {
            return;
        }

        using var child = ImRaii.Child("###PlayerSummary_History", new Vector2(-1, 0), false);
        if (!child.Success)
        {
            return;
        }

        // Player Name History
        PanelText.Heading(Language.Time);
        LineLayout.SameLineAt(SameLineOffset1);
        PanelText.Heading(Language.NameWorld);
        if (player.PlayerNameWorldHistories.Count == 0)
        {
            ImGui.TextUnformatted(Language.NoHistoryMessage);
        }
        else
        {
            foreach (var pastName in player.PlayerNameWorldHistories)
            {
                ImGui.TextUnformatted(pastName.Time);
                LineLayout.SameLineAt(SameLineOffset1);
                ImGui.TextUnformatted(pastName.NameWorld);
            }
        }

        // Player Appearance History
        ImGuiHelpers.ScaledDummy(new Vector2(0, 10));
        PanelText.Heading(Language.Time);
        LineLayout.SameLineAt(SameLineOffset1);
        PanelText.Heading(Language.Appearance);
        if (player.PlayerCustomizeHistories.Count == 0)
        {
            ImGui.TextUnformatted(Language.NoHistoryMessage);
        }
        else
        {
            foreach (var pastAppearance in player.PlayerCustomizeHistories)
            {
                ImGui.TextUnformatted(pastAppearance.Time);
                LineLayout.SameLineAt(SameLineOffset1);
                ImGui.TextUnformatted(pastAppearance.Appearance);
            }
        }
    }

    #endregion
}
