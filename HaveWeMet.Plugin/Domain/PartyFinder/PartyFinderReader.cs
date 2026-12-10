using System;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace HaveWeMet.Domain;

public static class PartyFinderReader
{
    private const byte TextEnd = 0;

    private static readonly string PhraseStart = $"{(char)SeIconChar.AutoTranslateOpen} ";
    private static readonly string PhraseEnd = $" {(char)SeIconChar.AutoTranslateClose}";

    public static unsafe PartyFinderListing? ReadLastViewed()
    {
        ref var listing = ref AgentLookingForGroup.Instance()->LastViewedListing;
        return listing.ListingId == 0 || listing.LeaderContentId == 0
            ? null
            : new PartyFinderListing(listing.ListingId, listing.LeaderContentId, listing.Category, listing.DutyId, (int)listing.Objective, ReadMessage(listing.Comment));
    }

    public static unsafe PartyFinderListing? ReadOwn(ulong yourContentId)
    {
        var agent = AgentLookingForGroup.Instance();
        if (agent->OwnListingId == 0 || yourContentId == 0)
            return null;

        ref var recruitment = ref agent->StoredRecruitmentInfo;
        return new PartyFinderListing(agent->OwnListingId, yourContentId, recruitment.SelectedCategory, recruitment.SelectedDutyId, (int)recruitment.Objective, ReadMessage(recruitment.Comment));
    }

    private static string ReadMessage(ReadOnlySpan<byte> comment)
    {
        var length = comment.IndexOf(TextEnd);
        var text = SeString.Parse(length < 0 ? comment : comment[..length]).TextValue;
        return text.Replace(PhraseStart, string.Empty).Replace(PhraseEnd, string.Empty).Trim();
    }
}
