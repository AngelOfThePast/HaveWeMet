using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace HaveWeMet;

public class PartyFinderWatcher
{
    #region Fields

    private const string ListingWindowName = "LookingForGroupDetail";
    private const ulong UnknownContentId = 0;

    #endregion

    #region Properties

    public bool IsViewingListing { get; private set; }

    #endregion

    #region Events

    public event Action? ListingClosed;

    #endregion

    #region Start and Stop

    public void Start()
    {
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostSetup, ListingWindowName, this.OnListingWindowOpened);
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PreFinalize, ListingWindowName, this.OnListingWindowClosed);
    }

    public void Dispose()
    {
        Plugin.AddonLifecycle.UnregisterListener(this.OnListingWindowOpened, this.OnListingWindowClosed);
        this.ListingClosed = null;
    }

    #endregion

    #region Game Events

    private void OnListingWindowOpened(AddonEvent event_type, AddonArgs args) => this.IsViewingListing = true;

    private void OnListingWindowClosed(AddonEvent event_type, AddonArgs args)
    {
        this.IsViewingListing = false;
        this.ListingClosed?.Invoke();
    }

    #endregion

    #region Responses

    public unsafe HashSet<ulong> ReadViewedListingContentIds()
    {
        if (!this.IsViewingListing)
        {
            return [];
        }

        ref var listing = ref AgentLookingForGroup.Instance()->LastViewedListing;
        var contentIds = listing.MemberContentIds.ToArray().ToHashSet();
        contentIds.Add(listing.LeaderContentId);
        contentIds.Remove(UnknownContentId);
        return contentIds;
    }

    #endregion
}
