namespace HaveWeMet;

public static class SessionEntryLabel
{
    #region Drawing

    public static void Pill(SessionEntry entry)
    {
        if (entry.IsHuntTrain)
        {
            HuntTrainLabel.Pill(entry.Name);
        }
        else if (entry.IsFateFarm)
        {
            FateLabel.AllPill();
        }
        else if (entry.IsInteraction)
        {
            InteractionLabel.Pill(entry.Name);
        }
        else if (entry.IsZoneVisit)
        {
            DefaultTagLabel.Area(entry.TerritoryId, entry.Name);
        }
        else
        {
            DefaultTagLabel.Duty(entry.TerritoryId, entry.Name);
        }
    }

    #endregion

    #region Layout

    public static float Width(SessionEntry entry)
    {
        if (entry.IsHuntTrain)
        {
            return HuntTrainLabel.Width(entry.Name);
        }

        if (entry.IsFateFarm)
        {
            return FateLabel.AllWidth();
        }

        if (entry.IsInteraction)
        {
            return InteractionLabel.Width(entry.Name);
        }

        return entry.IsZoneVisit ? DefaultTagLabel.AreaWidth(entry.TerritoryId, entry.Name) : DefaultTagLabel.DutyWidth(entry.TerritoryId, entry.Name);
    }

    #endregion
}
