using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace HaveWeMet;

public static class EventDispatcher
{
    #region Fields

    private const int MaxWaitingEvents = 100;

    #endregion

    #region Properties

    private static Channel<Action> EventChannel { get; } = Channel.CreateBounded<Action>(new BoundedChannelOptions(MaxWaitingEvents)
    {
        FullMode = BoundedChannelFullMode.Wait,
    });

    private static CancellationTokenSource Cancellation { get; } = new();

    #endregion

    #region Start and Stop

    public static void Start()
    {
        Task.Run(() => ProcessChannelAsync(EventChannel.Reader, Cancellation.Token));
        Plugin.TerritoryWatcher.TerritoryEntered += OnTerritoryEntered;
        Plugin.TerritoryWatcher.TerritoryExited += OnTerritoryExited;
        Plugin.TerritoryWatcher.LoggedOut += OnLoggedOut;
        ContextMenuHandler.PlayerSelected += OnPlayerSelected;
        Plugin.ClientStateHandler.Login += OnLogin;
        Plugin.SocialListHandler.FriendListReceived += OnFriendListReceived;
        Plugin.SocialListHandler.FreeCompanyReceived += OnFreeCompanyReceived;
        Plugin.SocialListHandler.BlackListReceived += OnBlackListReceived;
        Plugin.SocialListHandler.LinkShellReceived += OnLinkShellReceived;
        Plugin.SocialListHandler.CrossWorldLinkShellReceived += OnCrossWorldLinkShellReceived;
    }

    private static async Task ProcessChannelAsync(ChannelReader<Action> reader, CancellationToken token)
    {
        await foreach (var action in reader.ReadAllAsync(token))
        {
            SafeAction.Run(action, "Failed to handle a game event.");
        }
    }

    public static void Dispose()
    {
        try
        {
            Plugin.SocialListHandler.FriendListReceived -= OnFriendListReceived;
            Plugin.SocialListHandler.FreeCompanyReceived -= OnFreeCompanyReceived;
            Plugin.SocialListHandler.BlackListReceived -= OnBlackListReceived;
            Plugin.SocialListHandler.LinkShellReceived -= OnLinkShellReceived;
            Plugin.SocialListHandler.CrossWorldLinkShellReceived -= OnCrossWorldLinkShellReceived;
            Plugin.ClientStateHandler.Login -= OnLogin;
            Plugin.TerritoryWatcher.TerritoryEntered -= OnTerritoryEntered;
            Plugin.TerritoryWatcher.TerritoryExited -= OnTerritoryExited;
            Plugin.TerritoryWatcher.LoggedOut -= OnLoggedOut;
            ContextMenuHandler.PlayerSelected -= OnPlayerSelected;
            Cancellation.Cancel();
            EventChannel.Writer.Complete();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to dispose EventDispatcher properly.");
        }
    }

    #endregion

    #region Game Events

    private static void OnTerritoryEntered(Territory entered_territory)
    {
        Queue(() =>
        {
            ServiceContext.EncounterService.StartCurrentEncounter(entered_territory);
        });
    }

    private static void OnTerritoryExited(Territory exited_territory)
    {
        Queue(() =>
        {
            ServiceContext.EncounterService.LeaveCurrentEncounter();
        });
    }

    private static void OnLoggedOut()
    {
        Queue(() =>
        {
            ServiceContext.EncounterService.EndCurrentEncounter();
            Interactions.Close();
            ServiceContext.EncounterService.ForgetVisit();
            SessionClock.End();
        });
    }

    private static void OnPlayerSelected(PlayerData selected_player, bool is_current, PlayerListFilter list_filter)
    {
        Queue(() =>
        {
            ServiceContext.PlayerTrackingService.AddOrUpdatePlayer(selected_player, is_current, true, list_filter);
        });
    }

    private static void OnLogin()
    {
        Queue(() =>
        {
            Plugin.GameFramework.RunOnTick(() => LocalPlayerService.AddOrUpdateLocalPlayer(LocalPlayerReader.Read()));
        });
    }

    private static void OnFriendListReceived(List<SocialListMemberData> members) => QueueMembers(SocialListType.FriendList, members);

    private static void OnBlackListReceived(List<SocialListMemberData> members) => QueueMembers(SocialListType.BlackList, members);

    private static void OnLinkShellReceived(byte index, List<SocialListMemberData> members)
    {
        QueueMembers(SocialListType.LinkShell, members, (ushort)(index + 1));
    }

    private static void OnCrossWorldLinkShellReceived(byte index, List<SocialListMemberData> members)
    {
        QueueMembers(SocialListType.CrossWorldLinkShell, members, (ushort)(index + 1));
    }

    private static void OnFreeCompanyReceived(byte page_count, byte current_page, List<SocialListMemberData> members)
    {
        QueueMembers(SocialListType.FreeCompany, members, 0, current_page, page_count);
    }

    private static void QueueMembers(SocialListType list_type, List<SocialListMemberData> members, ushort list_number = 0, ushort page = 0, ushort page_count = 0)
    {
        Queue(() =>
        {
            Plugin.GameFramework.RunOnTick(() => SocialListService.HandleMembersList(list_type, members, list_number, page, page_count));
        });
    }

    private static void Queue(Action queued_event) => EventChannel.Writer.TryWrite(queued_event);

    #endregion
}
