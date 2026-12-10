using System;

namespace HaveWeMet.Domain;

public static class PartyFinderParty
{
    private const long CheckIntervalMilliseconds = 1000;
    private const long JoinWindowMilliseconds = 600000;
    private const long AloneGraceMilliseconds = 60000;

    private static PartyFinderListing? Joined;
    private static PartyFinderListing? Current;
    private static ulong ViewedListingId;
    private static long ViewedAt;
    private static long LastGroupedAt;
    private static long CheckedAt;

    public static PartyFinderListing? ReadCurrent(ulong yourContentId)
    {
        var now = Environment.TickCount64;
        if (now - CheckedAt < CheckIntervalMilliseconds)
            return Current;

        CheckedAt = now;
        Current = FindCurrent(yourContentId, now);
        return Current;
    }

    private static PartyFinderListing? FindCurrent(ulong yourContentId, long now)
    {
        var partyIds = PartyRoster.ReadCurrentContentIds();
        partyIds.Add(yourContentId);
        var own = PartyFinderReader.ReadOwn(yourContentId);
        ForgetAfterLeavingParty(partyIds.Count > 1 || own != null, now);

        if (ReadJustViewed(now) is { } viewed && partyIds.Contains(viewed.LeaderContentId))
            Join(viewed);
        else if (Joined == null || !partyIds.Contains(Joined.LeaderContentId) || Joined.LeaderContentId == yourContentId)
            Join(own ?? Joined);

        return Joined != null && partyIds.Contains(Joined.LeaderContentId) ? Joined : null;
    }

    private static void ForgetAfterLeavingParty(bool isGrouped, long now)
    {
        if (isGrouped)
            LastGroupedAt = now;
        else if (now - LastGroupedAt > AloneGraceMilliseconds)
            Joined = null;
    }

    private static PartyFinderListing? ReadJustViewed(long now)
    {
        if (PartyFinderReader.ReadLastViewed() is not { } viewed)
            return null;

        if (viewed.ListingId != ViewedListingId || Plugin.PartyFinderWatcher.IsViewingListing)
        {
            ViewedListingId = viewed.ListingId;
            ViewedAt = now;
        }

        return now - ViewedAt <= JoinWindowMilliseconds ? viewed : null;
    }

    private static void Join(PartyFinderListing? listing)
    {
        if (listing == Joined)
            return;

        Joined = listing;
        if (listing != null)
            Plugin.PluginLog.Information($"[PartyFinder] In the party for listing {listing.ListingId}: {listing.Category} duty {listing.DutyId}, objective {listing.Objective}, message of {listing.Message.Length} characters.");
    }
}
