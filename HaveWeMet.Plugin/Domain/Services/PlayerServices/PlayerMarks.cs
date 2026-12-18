using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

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

    public static bool IsMarkList(PlayerListFilter filter)
    {
        return Lists.Contains(filter);
    }

    public static void Invalidate()
    {
        PlayerIdsByMarker.Invalidate();
        FavoriteRunPlayerIds.Invalidate();
        HatedRunPlayerIds.Invalidate();
    }

    public static List<uint> UsedMarkerIds()
    {
        var playerIdsByMarker = PlayerIdsByMarker.Get();
        return MarkersSetByHand.Where(playerIdsByMarker.ContainsKey)
                               .ToList();
    }

    public static Func<Player, bool> IsListedIn(PlayerListFilter filter, uint marker_id = AllMarkersId)
    {
        return filter switch
        {
            PlayerListFilter.MarkedPlayers => HasAnyMark(),
            PlayerListFilter.PlayersByTag => HasYourTag,
            PlayerListFilter.PlayersByCategory => HasAnyGroup,
            PlayerListFilter.PlayersByMarker => HasMarker(marker_id),
            PlayerListFilter.PlayersWithNotes => HasNotes,
            PlayerListFilter.PinnedPlayers => HasPinnedRun,
            PlayerListFilter.FavoriteRunPlayers => IsIn(FavoriteRunPlayerIds.Get()),
            PlayerListFilter.HatedRunPlayers => IsIn(HatedRunPlayerIds.Get()),
            _ => _ => false,
        };
    }

    public static bool HasAnyGroup(Player player)
    {
        return player.AssignedCategories.Count > 0;
    }

    public static bool HasYourTag(Player player)
    {
        return player.AssignedTags.Any(t => !t.IsDefault);
    }

    private static bool HasNotes(Player player)
    {
        return !string.IsNullOrWhiteSpace(player.Notes);
    }

    private static bool HasPinnedRun(Player player)
    {
        return PinnedRuns.Of(player.Id) != null;
    }

    private static Func<Player, bool> HasAnyMark()
    {
        var hasMarker = HasMarker(AllMarkersId);
        return player => HasYourTag(player) ||
                         HasAnyGroup(player) ||
                         HasNotes(player) ||
                         HasPinnedRun(player) ||
                         hasMarker(player);
    }

    private static Func<Player, bool> HasMarker(uint marker_id)
    {
        var playerIdsByMarker = PlayerIdsByMarker.Get();
        return IsIn(marker_id == AllMarkersId
            ? playerIdsByMarker.Values.SelectMany(p => p)
                                      .ToHashSet()
            : playerIdsByMarker.GetValueOrDefault(marker_id) ?? []);
    }

    private static Func<Player, bool> IsIn(HashSet<int> player_ids)
    {
        return player => player_ids.Contains(player.Id);
    }

    private static HashSet<int> ReadRatedPlayerIds(EncounterRating rating)
    {
        return RepositoryContext.PlayerEncounterRepository.GetPlayerIdsInRatedRuns(rating).ToHashSet();
    }

    private static Dictionary<uint, HashSet<int>> ReadPlayerIdsByMarker()
    {
        return RepositoryContext.PlayerEncounterRepository.GetAllMarkers()
            .SelectMany(r => r.MarkerIds.Select(m => (MarkerId: m, r.PlayerId)))
            .Where(r => MarkersSetByHand.Contains(r.MarkerId))
            .GroupBy(r => r.MarkerId, r => r.PlayerId)
            .ToDictionary(g => g.Key, g => g.ToHashSet());
    }

    #endregion
}
