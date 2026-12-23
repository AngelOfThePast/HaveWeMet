using System.Linq;

namespace HaveWeMet;

public static class ClearRewards
{
    #region Methods

    public static void Apply(Encounter cleared_encounter)
    {
        var settings = DutySettings.ClearsFor(cleared_encounter.TerritoryTypeId);
        if (!settings.Use)
        {
            return;
        }

        var playerIds = PlayerEncounterService.GetPlayerEncountersByEncounter(cleared_encounter.Id)
            .Select(p => p.PlayerId)
            .Distinct()
            .ToList();
        if (playerIds.Count == 0)
        {
            return;
        }

        PlayerBatchChanges.Assign(playerIds, settings.GroupIds.ToList(), settings.TagIds.ToList(), GroupSource.ClearedDuty(cleared_encounter.TerritoryTypeId));
        if (settings.PlayerColorId != ClearSettings.NoColorId)
        {
            PlayerBatchChanges.SetNameColor(playerIds, settings.PlayerColorId);
        }

        foreach (var (icon, slotIndex) in settings.PlayerIcons.Select((i, s) => (i, s)))
        {
            if (icon.Type != TagIconType.None)
            {
                PlayerBatchChanges.SetListIcon(playerIds, slotIndex, new ListIconSlot(ListIconSource.Custom, icon));
            }
        }
    }

    #endregion
}
