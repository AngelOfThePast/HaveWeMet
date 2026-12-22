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
    private static PartyFinderListing? Joined;
    private static PartyFinderListing? Current;
    private static ulong ViewedListingId;
    private static ulong DroppedListingId;
    private static long ViewedAt;
    private static long LastGroupedAt;
    private static long CheckedAt;

    #endregion

    #region Methods

    public static PartyFinderListing? ReadCurrent(ulong your_content_id, uint territory_id)
    {
        var now = Environment.TickCount64;
        if (now - CheckedAt < CheckIntervalMilliseconds)
        {
            return Current;
        }

        CheckedAt = now;
        Current = FindCurrent(your_content_id, now);
        if (Current != null && LocationTypeExtension.IsDutyTerritory(territory_id) && !Current.IsFor(territory_id))
        {
            Current = Drop(Current, OtherDutyReason);
        }

        return Current;
    }

    private static PartyFinderListing? FindCurrent(ulong your_content_id, long now)
    {
        var partyIds = PartyRoster.ReadCurrentContentIds();
        partyIds.Add(your_content_id);
        var own = NotDropped(PartyFinderReader.ReadOwn(your_content_id));

        var isGrouped = partyIds.Count > 1 ||
                        own != null;
        if (isGrouped ||
            Plugin.ConditionHandler[ConditionFlag.BetweenAreas] ||
            Plugin.ConditionHandler[ConditionFlag.BetweenAreas51])
        {
            LastGroupedAt = now;
        }
        else if (Joined != null && now - LastGroupedAt > AloneGraceMilliseconds)
        {
            Drop(Joined, LeftPartyReason);
        }

        var viewed = NotDropped(ReadJustViewed(now));
        var listing = Joined;
        if (viewed != null && partyIds.Contains(viewed.LeaderContentId))
        {
            listing = viewed;
        }
        else if (Joined == null ||
                 !partyIds.Contains(Joined.LeaderContentId) ||
                 Joined.LeaderContentId == your_content_id)
        {
            listing = own ?? Joined;
        }

        if (listing != Joined)
        {
            Joined = listing;
            if (listing != null)
            {
                Plugin.PluginLog.Information($"[PartyFinder] In the party for listing {listing.ListingId}: {listing.Category} duty {listing.DutyId}, objective {listing.Objective}, tags {listing.Tags}, message of {listing.Message.Length} characters.");
            }
        }

        return Joined != null &&
               partyIds.Contains(Joined.LeaderContentId) ? Joined : null;
    }

    private static PartyFinderListing? ReadJustViewed(long now)
    {
        if (PartyFinderReader.ReadLastViewed() is not { } viewed)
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
        return listing != null &&
               listing.ListingId == DroppedListingId ? null : listing;
    }

    private static PartyFinderListing? Drop(PartyFinderListing listing, string reason)
    {
        DroppedListingId = listing.ListingId;
        Joined = null;
        Plugin.PluginLog.Information($"[PartyFinder] Forgot listing {listing.ListingId} after {reason}.");
        return null;
    }

    #endregion
}
