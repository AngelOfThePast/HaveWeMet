using System.Linq;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public static class ClearRewards
{
    #region Methods

    public static void Apply(Encounter encounter)
    {
        var settings = DutySettings.ClearsFor(encounter.TerritoryTypeId);
        if (!settings.Use)
        {
            return;
        }

        var playerIds = PlayerEncounterService.GetPlayerEncountersByEncounter(encounter.Id)
            .Select(playerEncounter => playerEncounter.PlayerId)
            .Distinct()
            .ToList();
        if (playerIds.Count == 0)
        {
            return;
        }

        PlayerBatch.Assign(playerIds, settings.GroupIds.ToList(), settings.TagIds.ToList(), GroupSource.ClearedDuty(encounter.TerritoryTypeId));
        if (settings.PlayerColorId != ClearSettings.NoColorId)
        {
            PlayerBatch.SetNameColor(playerIds, settings.PlayerColorId);
        }

        foreach (var (icon, slotIndex) in settings.PlayerIcons.Select((icon, slotIndex) => (icon, slotIndex)))
        {
            if (icon.Type != TagIconType.None)
            {
                PlayerBatch.SetListIcon(playerIds, slotIndex, new ListIconSlot(ListIconSource.Custom, icon));
            }
        }
    }

    #endregion
}
