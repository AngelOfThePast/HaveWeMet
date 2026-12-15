namespace HaveWeMet.Models;

public enum DateYearDisplay
{
    Hidden,
    Shown,
    ShownIfNotCurrentYear,
}

public enum DateOrder
{
    MonthDayYear,
    DayMonthYear,
    YearMonthDay,
}

public enum TimeDisplay
{
    TwelveHour,
    TwentyFourHour,
    HourOnly,
}

public enum EncounterSortOrder
{
    NewestFirst,
    OldestFirst,
    Alphabetical,
    FavoritesFirst,
    HatedFirst,
}

public enum EncounterTimeDisplay
{
    Hidden,
    DateAndTime,
    TimeAgo,
}
