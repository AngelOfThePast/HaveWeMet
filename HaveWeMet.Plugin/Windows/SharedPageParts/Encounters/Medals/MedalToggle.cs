using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public static class MedalToggle
{
    #region Drawing

    public static bool DrawFooterButton(bool beside_other_button, bool is_hidden)
    {
        if (beside_other_button)
        {
            ImGui.SameLine();
        }

        return FooterButton.DrawRight(is_hidden ? Language.ShowMedals : Language.HideMedals, is_hidden ? Language.ShowMedalsTooltip : Language.HideMedalsTooltip);
    }

    #endregion

    #region Answers

    public static IReadOnlyList<uint> Visible(IReadOnlyList<uint> marker_ids, uint territory_id, bool is_hidden = false)
    {
        var showsMedals = IsAvailable(territory_id) && !is_hidden;
        return showsMedals ? marker_ids : marker_ids.Where(m => !PvpMarkers.IsMedal(m)).ToList();
    }

    public static bool IsAvailable(uint territory_id)
    {
        return PvpModes.Of(territory_id) != null && PvpSettings.ForTerritory(territory_id).ShowMedals;
    }

    #endregion
}
