using System;
using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Domain.Common;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public static class PlayerMarks
{
    #region Fields

    public const uint AllMarkersId = 0;
    private const long LifetimeMs = 30000;
    private static readonly uint[] MarkersSetByHand =
    [
        (uint)EncounterMarker.Goat,
        (uint)EncounterMarker.StarPlayer,
        (uint)EncounterMarker.CalloutKing,
        (uint)EncounterMarker.CalloutQueen,
        (uint)EncounterMarker.FirstTimeClear,
        (uint)EncounterMarker.Toxic,
        (uint)EncounterMarker.RaidLead,
        (uint)EncounterMarker.ShotCaller,
        (uint)EncounterMarker.TerribleShotCaller,
    ];
    public static readonly PlayerListFilter[] Lists =
    [
        PlayerListFilter.MarkedPlayers,
        PlayerListFilter.PlayersByCategory,
        PlayerListFilter.PlayersByTag,
        PlayerListFilter.PlayersByMarker,
        PlayerListFilter.PinnedPlayers,
        PlayerListFilter.HatedRunPlayers,
        PlayerListFilter.FavoriteRunPlayers,
        PlayerListFilter.PlayersWithNotes,
    ];
    private static readonly ExpiringValue<Dictionary<uint, HashSet<int>>> PlayerIdsByMarker = new(ReadPlayerIdsByMarker, LifetimeMs);
    private static readonly ExpiringValue<HashSet<int>> FavoriteRunPlayerIds = new(() => ReadRatedPlayerIds(EncounterRating.Favorite), LifetimeMs);
    private static readonly ExpiringValue<HashSet<int>> HatedRunPlayerIds = new(() => ReadRatedPlayerIds(EncounterRating.Hated), LifetimeMs);

    #endregion

    #region Methods

    public static bool IsMarkList(PlayerListFilter filter) => Lists.Contains(filter);

    public static void Invalidate()
    {
        PlayerIdsByMarker.Invalidate();
        FavoriteRunPlayerIds.Invalidate();
        HatedRunPlayerIds.Invalidate();
    }

    public static List<uint> UsedMarkerIds()
    {
        var playerIdsByMarker = PlayerIdsByMarker.Get();
        return MarkersSetByHand.Where(playerIdsByMarker.ContainsKey).ToList();
    }

    public static Func<Player, bool> IsListedIn(PlayerListFilter filter, uint markerId = AllMarkersId) => filter switch
    {
        PlayerListFilter.MarkedPlayers => HasAnyMark(),
        PlayerListFilter.PlayersByTag => HasYourTag,
        PlayerListFilter.PlayersByCategory => HasAnyGroup,
        PlayerListFilter.PlayersByMarker => HasMarker(markerId),
        PlayerListFilter.PlayersWithNotes => HasNotes,
        PlayerListFilter.PinnedPlayers => HasPinnedRun,
        PlayerListFilter.FavoriteRunPlayers => IsIn(FavoriteRunPlayerIds.Get()),
        PlayerListFilter.HatedRunPlayers => IsIn(HatedRunPlayerIds.Get()),
        _ => _ => false,
    };

    public static bool HasAnyGroup(Player player) => player.AssignedCategories.Count > 0;

    public static bool HasYourTag(Player player) => player.AssignedTags.Any(tag => !tag.IsDefault);

    private static bool HasNotes(Player player) => !string.IsNullOrWhiteSpace(player.Notes);

    private static bool HasPinnedRun(Player player) => PinnedRuns.Of(player.Id) != null;

    private static Func<Player, bool> HasAnyMark()
    {
        var hasMarker = HasMarker(AllMarkersId);
        return player => HasYourTag(player) || HasAnyGroup(player) || HasNotes(player) || HasPinnedRun(player) || hasMarker(player);
    }

    private static Func<Player, bool> HasMarker(uint markerId)
    {
        var playerIdsByMarker = PlayerIdsByMarker.Get();
        return IsIn(markerId == AllMarkersId
            ? playerIdsByMarker.Values.SelectMany(playerIds => playerIds).ToHashSet()
            : playerIdsByMarker.GetValueOrDefault(markerId) ?? []);
    }

    private static Func<Player, bool> IsIn(HashSet<int> playerIds) => player => playerIds.Contains(player.Id);

    private static HashSet<int> ReadRatedPlayerIds(EncounterRating rating) =>
        RepositoryContext.PlayerEncounterRepository.GetPlayerIdsInRatedRuns(rating).ToHashSet();

    private static Dictionary<uint, HashSet<int>> ReadPlayerIdsByMarker() =>
        RepositoryContext.PlayerEncounterRepository.GetAllMarkers()
            .SelectMany(row => row.MarkerIds.Select(markerId => (MarkerId: markerId, row.PlayerId)))
            .Where(row => MarkersSetByHand.Contains(row.MarkerId))
            .GroupBy(row => row.MarkerId, row => row.PlayerId)
            .ToDictionary(group => group.Key, group => group.ToHashSet());

    #endregion
}
