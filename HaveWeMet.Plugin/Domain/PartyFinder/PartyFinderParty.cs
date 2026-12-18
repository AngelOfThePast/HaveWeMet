using System;
using Dalamud.Game.ClientState.Conditions;
using HaveWeMet.Extensions;

namespace HaveWeMet.Domain;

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

    public static PartyFinderListing? ReadCurrent(ulong yourContentId, uint territoryId)
    {
        var now = Environment.TickCount64;
        if (now - CheckedAt < CheckIntervalMilliseconds)
        {
            return Current;
        }

        CheckedAt = now;
        Current = FindCurrent(yourContentId, now);
        if (Current != null && LocationTypeExtension.IsDutyTerritory(territoryId) && !Current.IsFor(territoryId))
        {
            Current = Drop(Current, OtherDutyReason);
        }

        return Current;
    }

    private static PartyFinderListing? FindCurrent(ulong yourContentId, long now)
    {
        var partyIds = PartyRoster.ReadCurrentContentIds();
        partyIds.Add(yourContentId);
        var own = NotDropped(PartyFinderReader.ReadOwn(yourContentId));
        ForgetAfterLeavingParty(partyIds.Count > 1 || own != null, now);

        if (NotDropped(ReadJustViewed(now)) is { } viewed && partyIds.Contains(viewed.LeaderContentId))
        {
            Join(viewed);
        }
        else if (Joined == null || !partyIds.Contains(Joined.LeaderContentId) || Joined.LeaderContentId == yourContentId)
        {
            Join(own ?? Joined);
        }

        return Joined != null && partyIds.Contains(Joined.LeaderContentId) ? Joined : null;
    }

    private static void ForgetAfterLeavingParty(bool isGrouped, long now)
    {
        if (isGrouped || IsBetweenAreas())
        {
            LastGroupedAt = now;
        }
        else if (Joined != null && now - LastGroupedAt > AloneGraceMilliseconds)
        {
            Drop(Joined, LeftPartyReason);
        }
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

    private static PartyFinderListing? NotDropped(PartyFinderListing? listing) =>
        listing != null && listing.ListingId == DroppedListingId ? null : listing;

    private static bool IsBetweenAreas() =>
        Plugin.ConditionHandler[ConditionFlag.BetweenAreas] || Plugin.ConditionHandler[ConditionFlag.BetweenAreas51];

    private static PartyFinderListing? Drop(PartyFinderListing listing, string reason)
    {
        DroppedListingId = listing.ListingId;
        Joined = null;
        Plugin.PluginLog.Information($"[PartyFinder] Forgot listing {listing.ListingId} after {reason}.");
        return null;
    }

    private static void Join(PartyFinderListing? listing)
    {
        if (listing == Joined)
        {
            return;
        }

        Joined = listing;
        if (listing != null)
        {
            Plugin.PluginLog.Information($"[PartyFinder] In the party for listing {listing.ListingId}: {listing.Category} duty {listing.DutyId}, objective {listing.Objective}, tags {listing.Tags}, message of {listing.Message.Length} characters.");
        }
    }

    #endregion
}
