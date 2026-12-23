namespace HaveWeMet;

public readonly record struct ListIconSlot(ListIconSource Source, TagIconChoice CustomIcon = default);

public enum ListIconSource
{
    Empty,
    Custom,
    MostSeenJob,
    MostSeenDutyType,
    RecentJob,
    RecentDutyType,
}
