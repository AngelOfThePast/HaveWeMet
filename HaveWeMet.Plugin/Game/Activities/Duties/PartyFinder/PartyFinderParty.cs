using System.Collections.Generic;
using System;
using Dalamud.Game.ClientState.Conditions;

namespace HaveWeMet;

public static class PartyFinderParty
{
    #region Fields

    private const long CheckIntervalMilliseconds = 1000;
    private const long JoinWindowMilliseconds = 600000;
    private const long AloneGraceMilliseconds = 10000;
    private const string OtherDutyReason = "entering a different duty";
    private const string LeftPartyReason = "leaving the party";

    #endregion

    #region Properties

    private static PartyFinderListing? JoinedListing { get; set; }
    private static PartyFinderListing? CurrentListing { get; set; }
    private static ulong ViewedListingId { get; set; }
    private static ulong DroppedListingId { get; set; }
    private static long ViewedAt { get; set; }
    private static long LastGroupedAt { get; set; }
    private static long CheckedAt { get; set; }

    #endregion

    #region Get

    public static PartyFinderListing? ReadCurrent(ulong your_content_id, uint territory_id)
    {
        var now = Environment.TickCount64;
        if (now - CheckedAt < CheckIntervalMilliseconds)
        {
            return CurrentListing;
        }

        CheckedAt = now;
        CurrentListing = FindCurrent(your_content_id, now);
        if (CurrentListing != null && LocationTypeExtensions.IsDutyTerritory(territory_id) && !CurrentListing.IsFor(territory_id))
        {
            CurrentListing = Drop(CurrentListing, OtherDutyReason);
        }

        return CurrentListing;
    }

    private static PartyFinderListing? FindCurrent(ulong your_content_id, long now)
    {
        var partyIds = PartyRoster.ReadCurrentContentIds();
        partyIds.Add(your_content_id);
        var ownListing = NotDropped(PartyFinderReader.ReadOwn(your_content_id));
        var isLoading = Plugin.ConditionHandler.Any(ConditionFlag.BetweenAreas, ConditionFlag.BetweenAreas51);
        if (partyIds.Count > 1 || ownListing != null || isLoading)
        {
            LastGroupedAt = now;
        }
        else if (JoinedListing != null && now - LastGroupedAt > AloneGraceMilliseconds)
        {
            Drop(JoinedListing, LeftPartyReason);
        }

        Join(PartyListing(partyIds, your_content_id, ownListing, NotDropped(ReadJustViewed(now))));
        return JoinedListing != null && partyIds.Contains(JoinedListing.LeaderContentId) ? JoinedListing : null;
    }

    private static PartyFinderListing? PartyListing(HashSet<ulong> party_ids, ulong your_content_id, PartyFinderListing? own_listing, PartyFinderListing? viewed_listing)
    {
        if (viewed_listing != null && party_ids.Contains(viewed_listing.LeaderContentId))
        {
            return viewed_listing;
        }

        var isWithOtherLeader = JoinedListing != null && JoinedListing.LeaderContentId != your_content_id && party_ids.Contains(JoinedListing.LeaderContentId);
        return isWithOtherLeader ? JoinedListing : own_listing ?? JoinedListing;
    }

    private static void Join(PartyFinderListing? listing)
    {
        if (listing != null && listing != JoinedListing)
        {
            Plugin.PluginLog.Information($"[PartyFinder] In the party for listing {listing.ListingId}: {listing.Category} duty {listing.DutyId}, objective {listing.Objective}, tags {listing.Tags}, message of {listing.Message.Length} characters.");
        }

        JoinedListing = listing;
    }

    private static PartyFinderListing? ReadJustViewed(long now)
    {
        var viewed = PartyFinderReader.ReadLastViewed();
        if (viewed == null)
        {
            return null;
        }

        if (Plugin.PartyFinderWatcher.IsViewingListing)
        {
            DroppedListingId = 0;
        }

        if (viewed.ListingId != ViewedListingId || Plugin.PartyFinderWatcher.IsViewingListing)
        {
            ViewedListingId = viewed.ListingId;
            ViewedAt = now;
        }

        return now - ViewedAt <= JoinWindowMilliseconds ? viewed : null;
    }

    private static PartyFinderListing? NotDropped(PartyFinderListing? listing)
    {
        return listing?.ListingId == DroppedListingId ? null : listing;
    }

    private static PartyFinderListing? Drop(PartyFinderListing listing, string reason)
    {
        DroppedListingId = listing.ListingId;
        JoinedListing = null;
        Plugin.PluginLog.Information($"[PartyFinder] Forgot listing {listing.ListingId} after {reason}.");
        return null;
    }

    #endregion
}
