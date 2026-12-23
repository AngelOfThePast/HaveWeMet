using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class MarkedPlayerLists
{
    #region Fields

    public const uint AllMarkersId = 0;
    private const long LifetimeMs = 30000;

    #endregion

    #region Properties

    private static uint[] MarkersSetByHand { get; } =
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

    public static PlayerListFilter[] Lists { get; } =
    [
        PlayerListFilter.MarkedPlayers,
        PlayerListFilter.PlayersByGroup,
        PlayerListFilter.PlayersByTag,
        PlayerListFilter.PlayersByMarker,
        PlayerListFilter.PinnedPlayers,
        PlayerListFilter.HatedRunPlayers,
        PlayerListFilter.FavoriteRunPlayers,
        PlayerListFilter.PlayersWithNotes,
    ];

    private static ExpiringValue<Dictionary<uint, HashSet<int>>> PlayerIdsByMarker { get; } = new(ReadPlayerIdsByMarker, LifetimeMs);
    private static ExpiringValue<HashSet<int>> FavoriteRunPlayerIds { get; } = new(() => ReadRatedPlayerIds(EncounterRating.Favorite), LifetimeMs);
    private static ExpiringValue<HashSet<int>> HatedRunPlayerIds { get; } = new(() => ReadRatedPlayerIds(EncounterRating.Hated), LifetimeMs);

    #endregion

    #region Answers

    public static bool IsMarkList(PlayerListFilter filter) => Lists.Contains(filter);

    public static void Invalidate()
    {
        PlayerIdsByMarker.Invalidate();
        FavoriteRunPlayerIds.Invalidate();
        HatedRunPlayerIds.Invalidate();
    }

    public static List<uint> UsedMarkerIds()
    {
        return MarkersSetByHand.Where(PlayerIdsByMarker.Get().ContainsKey)
                               .ToList();
    }

    public static Func<Player, bool> IsListedIn(PlayerListFilter filter, uint marker_id = AllMarkersId)
    {
        return filter switch
        {
            PlayerListFilter.MarkedPlayers => HasAnyMark(),
            PlayerListFilter.PlayersByTag => HasYourTag,
            PlayerListFilter.PlayersByGroup => HasAnyGroup,
            PlayerListFilter.PlayersByMarker => HasMarker(marker_id),
            PlayerListFilter.PlayersWithNotes => HasNotes,
            PlayerListFilter.PinnedPlayers => HasPinnedRun,
            PlayerListFilter.FavoriteRunPlayers => IsIn(FavoriteRunPlayerIds.Get()),
            PlayerListFilter.HatedRunPlayers => IsIn(HatedRunPlayerIds.Get()),
            _ => _ => false,
        };
    }

    public static bool HasAnyGroup(Player player) => player.AssignedGroups.Count > 0;

    public static bool HasYourTag(Player player)
    {
        return player.AssignedTags.Any(t => !t.IsDefault);
    }

    private static bool HasNotes(Player player) => !string.IsNullOrWhiteSpace(player.Notes);

    private static bool HasPinnedRun(Player player) => PinnedRuns.Of(player.Id) != null;

    private static Func<Player, bool> HasAnyMark()
    {
        var hasMarker = HasMarker(AllMarkersId);
        return player => HasYourTag(player) || HasAnyGroup(player) || HasNotes(player) || HasPinnedRun(player) || hasMarker(player);
    }

    private static Func<Player, bool> HasMarker(uint marker_id)
    {
        var playerIdsByMarker = PlayerIdsByMarker.Get();
        var allPlayerIds = playerIdsByMarker.Values.SelectMany(p => p);
        return IsIn(marker_id == AllMarkersId ? allPlayerIds.ToHashSet() : playerIdsByMarker.GetValueOrDefault(marker_id) ?? []);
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
        return RepositoryContext.PlayerEncounterRepository.GetAllMarkers().SelectMany(r => r.MarkerIds.Select(m => (MarkerId: m, r.PlayerId)))
                                                                          .Where(r => MarkersSetByHand.Contains(r.MarkerId))
                                                                          .GroupBy(r => r.MarkerId, r => r.PlayerId)
                                                                          .ToDictionary(g => g.Key, g => g.ToHashSet());
    }

    #endregion
}
