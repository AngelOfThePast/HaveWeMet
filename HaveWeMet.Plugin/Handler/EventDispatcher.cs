using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace HaveWeMet;

public static class EventDispatcher
{
    #region Fields

    private static readonly Channel<Action> EventChannel = Channel.CreateBounded<Action>(new BoundedChannelOptions(100)
    {
        FullMode = BoundedChannelFullMode.Wait,
    });
    private static readonly CancellationTokenSource Cts = new();

    #endregion

    #region Methods

    public static void Start()
    {
        Plugin.PluginLog.Verbose("Entering EventDispatcher.Start()");
        Task.Run(() => ProcessChannelAsync(EventChannel.Reader, Cts.Token));
        Plugin.TerritoryWatcher.OnTerritoryEntered += OnTerritoryEntered;
        Plugin.TerritoryWatcher.OnTerritoryExited += OnTerritoryExited;
        Plugin.TerritoryWatcher.OnLoggedOut += OnLoggedOut;
        ContextMenuHandler.OnSelectPlayer += OnSelectPlayer;
        Plugin.ClientStateHandler.Login += OnLogin;
        Plugin.SocialListHandler.OnFriendListReceived += OnFriendListReceived;
        Plugin.SocialListHandler.OnFreeCompanyReceived += OnFreeCompanyReceived;
        Plugin.SocialListHandler.OnBlackListReceived += OnBlackListReceived;
        Plugin.SocialListHandler.OnLinkShellReceived += OnLinkShellReceived;
        Plugin.SocialListHandler.OnCrossWorldLinkShellReceived += OnCrossWorldLinkShellReceived;
    }

    public static void Dispose()
    {
        Plugin.PluginLog.Verbose("Entering EventDispatcher.Dispose()");
        try
        {
            Plugin.SocialListHandler.OnFriendListReceived -= OnFriendListReceived;
            Plugin.SocialListHandler.OnFreeCompanyReceived -= OnFreeCompanyReceived;
            Plugin.SocialListHandler.OnBlackListReceived -= OnBlackListReceived;
            Plugin.SocialListHandler.OnLinkShellReceived -= OnLinkShellReceived;
            Plugin.SocialListHandler.OnCrossWorldLinkShellReceived -= OnCrossWorldLinkShellReceived;
            Plugin.ClientStateHandler.Login -= OnLogin;
            Plugin.TerritoryWatcher.OnTerritoryEntered -= OnTerritoryEntered;
            Plugin.TerritoryWatcher.OnTerritoryExited -= OnTerritoryExited;
            Plugin.TerritoryWatcher.OnLoggedOut -= OnLoggedOut;
            ContextMenuHandler.OnSelectPlayer -= OnSelectPlayer;
            Cts.Cancel();
            EventChannel.Writer.Complete();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to dispose EventDispatcher properly.");
        }
    }

    private static async Task ProcessChannelAsync(ChannelReader<Action> reader, CancellationToken token)
    {
        Plugin.PluginLog.Verbose("Entering EventDispatcher.ProcessChannelAsync()");
        await foreach (var action in reader.ReadAllAsync(token))
        {
            action();
        }
    }

    private static void OnTerritoryEntered(Territory entered_territory)
    {
        EventChannel.Writer.TryWrite(() =>
        {
            Plugin.PluginLog.Verbose($"Entering EventDispatcher.OnTerritoryEntered(): {entered_territory.GetName()}");
            ServiceContext.EncounterService.StartCurrentEncounter(entered_territory);
        });
    }

    private static void OnTerritoryExited(Territory exited_territory)
    {
        EventChannel.Writer.TryWrite(() =>
        {
            Plugin.PluginLog.Verbose($"Entering EventDispatcher.OnTerritoryExited(): {exited_territory.GetName()}");
            ServiceContext.EncounterService.LeaveCurrentEncounter();
        });
    }

    private static void OnLoggedOut()
    {
        EventChannel.Writer.TryWrite(() =>
        {
            ServiceContext.EncounterService.EndCurrentEncounter();
            Interactions.Close();
            ServiceContext.EncounterService.ForgetVisit();
            SessionClock.End();
        });
    }

    private static void OnSelectPlayer(PlayerData toad_player, bool is_current, PlayerListFilter list_filter)
    {
        EventChannel.Writer.TryWrite(() =>
        {
            Plugin.PluginLog.Verbose($"Entering EventDispatcher.OnSelectPlayer(): {toad_player.Name}");
            ServiceContext.PlayerTrackingService.AddOrUpdatePlayer(toad_player, is_current, true, list_filter);
        });
    }

    private static void OnLogin()
    {
        EventChannel.Writer.TryWrite(() =>
    {
        Plugin.PluginLog.Verbose("Entering EventDispatcher.OnLogin()");
        Plugin.GameFramework.RunOnFrameworkThread(Plugin.ClientStateHandler.GetLocalPlayer);
        Plugin.GameFramework.RunOnTick(() => LocalPlayerService.AddOrUpdateLocalPlayer(Plugin.ClientStateHandler.GetLocalPlayer()));
    });
    }

    private static void OnFriendListReceived(List<SocialListMemberData> members)
    {
        EventChannel.Writer.TryWrite(() =>
        {
            Plugin.PluginLog.Verbose("Entering EventDispatcher.OnFriendListReceived()");
            Plugin.GameFramework.RunOnTick(() => SocialListService.HandleMembersList(SocialListType.FriendList, members));
        });
    }

    private static void OnCrossWorldLinkShellReceived(byte index, List<SocialListMemberData> members)
    {
        EventChannel.Writer.TryWrite(() =>
        {
            Plugin.PluginLog.Verbose("Entering EventDispatcher.OnCrossWorldLinkShellReceived()");
            Plugin.GameFramework.RunOnTick(() => SocialListService.HandleMembersList(SocialListType.CrossWorldLinkShell, members, (ushort)(index + 1)));
        });
    }

    private static void OnLinkShellReceived(byte index, List<SocialListMemberData> members)
    {
        EventChannel.Writer.TryWrite(() =>
        {
            Plugin.PluginLog.Verbose("Entering EventDispatcher.OnLinkShellReceived()");
            Plugin.GameFramework.RunOnTick(() => SocialListService.HandleMembersList(SocialListType.LinkShell, members, (ushort)(index + 1)));
        });
    }

    private static void OnBlackListReceived(List<SocialListMemberData> members)
    {
        EventChannel.Writer.TryWrite(() =>
        {
            Plugin.PluginLog.Verbose("Entering EventDispatcher.OnBlackListReceived()");
            Plugin.GameFramework.RunOnTick(() => SocialListService.HandleMembersList(SocialListType.BlackList, members));
        });
    }

    private static void OnFreeCompanyReceived(byte page_count, byte current_page, List<SocialListMemberData> members)
    {
        EventChannel.Writer.TryWrite(() =>
        {
            Plugin.PluginLog.Verbose($"Entering EventDispatcher.OnFreeCompanyReceived(): {current_page}/{page_count}: {members.Count}");
            Plugin.GameFramework.RunOnTick(() => SocialListService.HandleMembersList(SocialListType.FreeCompany, members, 0, current_page, page_count));
        });
    }

    #endregion
}
