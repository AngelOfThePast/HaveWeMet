using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using HaveWeMet.Domain;

namespace HaveWeMet.Windows.Components;

public static class MedalToggle
{
    #region Fields

    private const string HideLabel = "Hide Medals";
    private const string ShowLabel = "Show Medals";
    private const string HideTooltip = "Hide medals on this match to see the scores on their own.";
    private const string ShowTooltip = "Show medals on this match again.";

    #endregion

    #region Methods

    public static bool IsAvailable(uint territoryId) =>
        PvpModes.Of(territoryId) != null && PvpSettings.ForTerritory(territoryId).ShowMedals;

    public static IReadOnlyList<uint> Visible(IReadOnlyList<uint> markerIds, uint territoryId, bool isHidden = false) =>
        IsAvailable(territoryId) && !isHidden ? markerIds : markerIds.Where(markerId => !PvpMarkers.IsMedal(markerId)).ToList();

    public static bool DrawFooterButton(bool besideOtherButton, bool isHidden)
    {
        if (besideOtherButton)
        {
            ImGui.SameLine();
        }

        return Helper.FooterButton(isHidden ? ShowLabel : HideLabel, isHidden ? ShowTooltip : HideTooltip);
    }

    #endregion
}
