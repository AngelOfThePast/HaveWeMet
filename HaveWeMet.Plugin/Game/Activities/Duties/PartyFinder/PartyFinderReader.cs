using System;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace HaveWeMet;

public static class PartyFinderReader
{
    #region Fields

    private const byte TextEnd = 0;

    #endregion

    #region Properties

    private static string PhraseStart { get; } = $"{(char)SeIconChar.AutoTranslateOpen} ";
    private static string PhraseEnd { get; } = $" {(char)SeIconChar.AutoTranslateClose}";

    #endregion

    #region Get

    public static unsafe PartyFinderListing? ReadLastViewed()
    {
        ref var listing = ref AgentLookingForGroup.Instance()->LastViewedListing;
        if (listing.ListingId == 0 || listing.LeaderContentId == 0)
        {
            return null;
        }

        return new PartyFinderListing(listing.ListingId, listing.LeaderContentId, listing.Category, listing.DutyId, (int)listing.Objective, ReadTags(listing), ReadMessage(listing.Comment));
    }

    public static unsafe PartyFinderListing? ReadOwn(ulong your_content_id)
    {
        var agent = AgentLookingForGroup.Instance();
        if (agent->OwnListingId == 0 || your_content_id == 0)
        {
            return null;
        }

        ref var recruitment = ref agent->StoredRecruitmentInfo;
        return new PartyFinderListing(agent->OwnListingId, your_content_id, recruitment.SelectedCategory, recruitment.SelectedDutyId, (int)recruitment.Objective, ReadTags(recruitment), ReadMessage(recruitment.Comment));
    }

    private static PartyFinderTag ReadTags(in AgentLookingForGroup.Detailed listing)
    {
        return PartyFinderTags.From(listing.CompletionStatus, listing.LootRule, listing.DutyFinderSettingFlags, listing.BeginnerFriendly != 0, listing.JoinConditionFlags.HasFlag(AgentLookingForGroup.JoinCondition.OnePlayerPerJob), listing.LanguageFlags, listing.LeaderClientLanguage);
    }

    private static PartyFinderTag ReadTags(in AgentLookingForGroup.RecruitmentSub recruitment)
    {
        return PartyFinderTags.From(recruitment.CompletionStatus, recruitment.LootRule, recruitment.DutyFinderSettingFlags, recruitment.BeginnerFriendly != 0, recruitment.OnePlayerPerJob != 0, recruitment.LanguageFlags, YourLanguage());
    }

    private static AgentLookingForGroup.Language YourLanguage() => (AgentLookingForGroup.Language)(1 << (int)Plugin.ClientStateHandler.ClientLanguage);

    private static string ReadMessage(ReadOnlySpan<byte> comment)
    {
        var length = comment.IndexOf(TextEnd);
        var listingMessage = SeString.Parse(length < 0 ? comment : comment[..length]).TextValue;
        return listingMessage.Replace(PhraseStart, string.Empty)
                             .Replace(PhraseEnd, string.Empty)
                             .Trim();
    }

    #endregion
}
