namespace HaveWeMet.Models;

public enum ListIconSource
{
    Empty,
    Custom,
    MostSeenJob,
    MostSeenDutyType,
    RecentJob,
    RecentDutyType,
}

public record struct ListIconSlot(ListIconSource Source, TagIconChoice CustomIcon = default);
