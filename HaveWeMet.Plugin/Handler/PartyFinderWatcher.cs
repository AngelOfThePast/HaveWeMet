using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace HaveWeMet.Handler;

public class PartyFinderWatcher
{
    #region Fields

    private const string ListingWindowName = "LookingForGroupDetail";
    private const ulong UnknownContentId = 0;
    public event Action? ListingClosed;

    #endregion

    #region Properties

    public bool IsViewingListing { get; private set; }

    #endregion

    #region Methods

    public void Start()
    {
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostSetup, ListingWindowName, OnListingWindowOpened);
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PreFinalize, ListingWindowName, OnListingWindowClosed);
    }

    public void Dispose()
    {
        Plugin.AddonLifecycle.UnregisterListener(OnListingWindowOpened, OnListingWindowClosed);
        ListingClosed = null;
    }

    public unsafe HashSet<ulong> ReadViewedListingContentIds()
    {
        if (!IsViewingListing)
        {
            return [];
        }

        ref var listing = ref AgentLookingForGroup.Instance()->LastViewedListing;
        var contentIds = listing.MemberContentIds.ToArray().ToHashSet();
        contentIds.Add(listing.LeaderContentId);
        contentIds.Remove(UnknownContentId);
        return contentIds;
    }

    private void OnListingWindowOpened(AddonEvent eventType, AddonArgs args)
    {
        IsViewingListing = true;
    }

    private void OnListingWindowClosed(AddonEvent eventType, AddonArgs args)
    {
        IsViewingListing = false;
        ListingClosed?.Invoke();
    }

    #endregion
}
