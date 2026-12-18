using System.Numerics;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Main.Presenters;

namespace HaveWeMet.Windows.Main.Components;

public class PlayerHistoryComponent(IMainPresenter presenter) : ViewComponent
{
    #region Fields

    private const float SameLineOffset1 = 120f;

    #endregion

    #region Methods

    public override void Draw()
    {
        var player = presenter.GetSelectedPlayer();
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
            foreach (var ph in player.PlayerNameWorldHistories)
            {
                ImGui.TextUnformatted(ph.Time);
                LineLayout.SameLineAt(SameLineOffset1);
                ImGui.TextUnformatted(ph.NameWorld);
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
            foreach (var ph in player.PlayerCustomizeHistories)
            {
                ImGui.TextUnformatted(ph.Time);
                LineLayout.SameLineAt(SameLineOffset1);
                ImGui.TextUnformatted(ph.Appearance);
            }
        }
    }

    #endregion
}
