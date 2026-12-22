using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public static class MedalToggle
{
    #region Fields

    private const string HideLabel = "Hide Medals";
    private const string ShowLabel = "Show Medals";
    private const string HideTooltip = "Hide medals on this match to see the scores on their own.";
    private const string ShowTooltip = "Show medals on this match again.";

    #endregion

    #region Methods

    public static bool IsAvailable(uint territory_id)
    {
        return PvpModes.Of(territory_id) != null &&
               PvpSettings.ForTerritory(territory_id).ShowMedals;
    }

    public static IReadOnlyList<uint> Visible(IReadOnlyList<uint> marker_ids, uint territory_id, bool is_hidden = false)
    {
        return IsAvailable(territory_id) &&
               !is_hidden ? marker_ids : marker_ids.Where(m => !PvpMarkers.IsMedal(m))
                                                   .ToList();
    }

    public static bool DrawFooterButton(bool beside_other_button, bool is_hidden)
    {
        if (beside_other_button)
        {
            ImGui.SameLine();
        }

        return Helper.FooterButton(is_hidden ? ShowLabel : HideLabel, is_hidden ? ShowTooltip : HideTooltip);
    }

    #endregion
}
