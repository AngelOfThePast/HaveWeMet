using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using HaveWeMet.Data;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public static class DefaultTagCatalog
{
    private const uint JobIconBase = 62100;
    private const byte TankRole = 1;
    private const byte HealerRole = 4;
    private const string JobDescriptionFormat = "You have seen this player as a {0}.";
    private const string DutyDescriptionFormat = "You have been in {0} with this player.";
    private const string OtherDutiesName = "Other Duties";

    private static readonly Vector4 TankColor = new(0.25f, 0.45f, 0.95f, 1f);
    private static readonly Vector4 HealerColor = new(0.3f, 0.75f, 0.35f, 1f);
    private static readonly Vector4 DamageColor = new(0.8f, 0.25f, 0.25f, 1f);
    private static readonly Vector4 CrafterGathererColor = new(0.8f, 0.65f, 0.3f, 1f);
    private static readonly Vector4 HighEndDutyColor = new(0.65f, 0.35f, 0.85f, 1f);
    private static readonly Vector4 DutyColor = new(0.3f, 0.6f, 0.7f, 1f);

    public static IEnumerable<Tag> Jobs() =>
        Sheets.ClassJobs.Keys.Select(Job).OfType<Tag>();

    public static IEnumerable<uint> JobIcons() =>
        Jobs().Select(tag => tag.IconId);

    public static IEnumerable<uint> DutyTypeIcons() =>
        Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.ContentType>()
            .Select(contentType => contentType.Icon)
            .Where(icon => icon != 0)
            .Distinct()
            .Order();

    public static (uint Order, string Name) DutyType(uint territoryId)
    {
        var contentId = Sheets.Locations.TryGetValue(territoryId, out var location) ? location.ContentId : 0;
        var contentType = Sheets.ContentFinderSheet.GetRowOrDefault(contentId)?.ContentType.ValueNullable;
        var name = contentType?.Name.ExtractText() ?? string.Empty;
        return string.IsNullOrWhiteSpace(name) ? (uint.MaxValue, OtherDutiesName) : (contentType!.Value.RowId, name);
    }

    public static Tag? Create(TagType type, uint gameId) => type switch
    {
        TagType.Job => Job(gameId),
        TagType.Duty => Duty(gameId),
        _ => null,
    };

    public static Tag? Job(uint jobId)
    {
        if (jobId == 0 || !Sheets.ClassJobs.TryGetValue(jobId, out var job) || string.IsNullOrWhiteSpace(job.Code))
            return null;

        var fullName = TitleCase(job.Name);
        return new Tag
        {
            Type = TagType.Job,
            IsDefault = true,
            GameId = jobId,
            Name = job.Code,
            Description = string.Format(JobDescriptionFormat, fullName),
            IconType = TagIconType.Game,
            IconId = JobIconBase + jobId,
            Color = Sheets.FindClosestUiColor(RoleColor(jobId)).Id,
        };
    }

    public static Tag? Duty(uint territoryId)
    {
        if (!Sheets.Locations.TryGetValue(territoryId, out var location) || !location.InContent())
            return null;

        var name = CapitalizeFirst(location.ContentName);
        var iconId = DutyIcon(location.ContentId);
        return new Tag
        {
            Type = TagType.Duty,
            IsDefault = true,
            GameId = territoryId,
            Name = name,
            Description = string.Format(DutyDescriptionFormat, location.ContentName),
            IconType = iconId == 0 ? TagIconType.None : TagIconType.Game,
            IconId = iconId,
            Color = Sheets.FindClosestUiColor(location.LocationType == LocationType.HighEndContent ? HighEndDutyColor : DutyColor).Id,
        };
    }

    private static Vector4 RoleColor(uint jobId)
    {
        var role = Sheets.ClassJobSheet.GetRowOrDefault(jobId)?.Role ?? 0;
        return role switch
        {
            TankRole => TankColor,
            HealerRole => HealerColor,
            0 => CrafterGathererColor,
            _ => DamageColor,
        };
    }

    private static uint DutyIcon(uint contentId) =>
        Sheets.ContentFinderSheet.GetRowOrDefault(contentId)?.ContentType.ValueNullable?.Icon ?? 0;

    private static string TitleCase(string text) =>
        CultureInfo.CurrentCulture.TextInfo.ToTitleCase(text);

    private static string CapitalizeFirst(string text) =>
        string.IsNullOrEmpty(text) ? text : char.ToUpper(text[0]) + text[1..];
}
