namespace HaveWeMet;

public static class PanelLabels
{
    #region Methods

    public static string DeleteFloorSetQuestion(bool is_only_floor_set)
    {
        return is_only_floor_set
        ? Language.DeleteOnlyFloorSetQuestion
        : Language.DeleteFloorSetQuestion;
    }

    public static string YourMarkers(int count)
    {
        return count == 1 ? Language.YourMarker : Language.YourMarkers;
    }

    public static string YourJobs(int count)
    {
        return count == 1 ? Language.YourJob : Language.YourJobs;
    }

    public static string Players(int count)
    {
        return string.Format(Language.PlayersCount, count);
    }

    public static string Hunters(int count)
    {
        return string.Format(Language.HuntersCount, count);
    }

    #endregion
}
