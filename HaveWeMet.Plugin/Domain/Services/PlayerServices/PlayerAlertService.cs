using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace HaveWeMet;

public class PlayerAlertService
{
    #region Fields

    private const long AlertFrequency = 14400000; // 4 hours
    private static readonly Regex ProximityRegex = new(@"^(?<playerName>[A-Z][a-zA-Z'-]*\s[A-Z][a-zA-Z'-]*)(?<worldName>[A-Z][a-zA-Z]*)\s.*", RegexOptions.Compiled);
    private static readonly Regex NameWorldChangeRegex = new(@".*》\s*(?<playerName>[A-Z][a-zA-Z'-]*\s[A-Z][a-zA-Z'-]*)(?<worldName>[A-Z][a-zA-Z]*)$", RegexOptions.Compiled);
    private readonly DalamudLinkPayload OpenHaveWeMetChatLinkHandler = Plugin.ChatGuiHandler.AddChatLinkHandler(10001, OnChatLinkClick);

    #endregion

    #region Methods

    public void SendPlayerNameWorldChangeAlert(
        Player player,
        string previous_player_name, uint previous_world_id,
        string new_player_name, uint new_world_id)
    {
        Task.Run(() =>
    {
        Plugin.PluginLog.Verbose($"Entering PlayerAlertService.SendPlayerNameWorldChangeAlert(): {previous_player_name}, {previous_world_id}");
        var shouldSendNameAlert = previous_player_name != new_player_name &&
                                  IsNameChangeAlertEnabled(player);
        var shouldSendWorldAlert = previous_world_id != new_world_id &&
                                   IsWorldTransferAlertEnabled(player);
        if (!shouldSendNameAlert &&
            !shouldSendWorldAlert)
        {
            return;
        }

        Plugin.ChatGuiHandler.PluginPrintNotice([
            this.OpenHaveWeMetChatLinkHandler,
            new TextPayload(previous_player_name),
            new IconPayload(BitmapFontIcon.CrossWorld),
            new TextPayload(Sheets.GetWorldNameById(previous_world_id)),
            new TextPayload(" 》 "),
            new TextPayload(new_player_name),
            new IconPayload(BitmapFontIcon.CrossWorld),
            new TextPayload(Sheets.GetWorldNameById(new_world_id)),
            RawPayload.LinkTerminator
        ]);
    });
    }

    public void SendProximityAlert(Player player)
    {
        Task.Run(() =>
    {
        if (!IsProximityAlertEnabled(player) ||
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - player.LastAlertSent <= AlertFrequency ||
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - player.Created <= AlertFrequency)
        {
            return;
        }

        player.LastAlertSent = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        UpdatePlayerAlert(player.Id, player.LastAlertSent);

        Plugin.ChatGuiHandler.PluginPrintNotice([
            this.OpenHaveWeMetChatLinkHandler,
            new TextPayload(player.Name),
            new IconPayload(BitmapFontIcon.CrossWorld),
            new TextPayload(Sheets.GetWorldNameById(player.WorldId)),
            new TextPayload($" {Language.ProximityAlertMessage}"),
            RawPayload.LinkTerminator
        ]);
    });
    }

    public void Dispose()
    {
        Plugin.ChatGuiHandler.RemoveChatLinkHandler();
    }

    private static void OnChatLinkClick(uint id, SeString message)
    {
        Plugin.PluginLog.Verbose($"Entering ChatHandler.OnChatLinkClick(): {id}, {message}");
        var match = NameWorldChangeRegex.Match(message.TextValue);
        if (!match.Success)
        {
            match = ProximityRegex.Match(message.TextValue);
        }

        if (match.Success)
        {
            var name = match.Groups["playerName"].Value;
            var worldName = match.Groups["worldName"].Value;
            ServiceContext.PlayerProcessService.SelectPlayer(name, worldName);
        }
        else
        {
            Plugin.PluginLog.Verbose("Failed to parse chat link.");
        }
    }

    private static bool IsProximityAlertEnabled(Player player)
    {
        return PlayerConfigService.GetIsProximityAlertEnabled(player);
    }

    private static bool IsWorldTransferAlertEnabled(Player player)
    {
        return PlayerConfigService.GetIsWorldTransferAlertEnabled(player);
    }

    private static bool IsNameChangeAlertEnabled(Player player)
    {
        return PlayerConfigService.GetIsNameChangeAlertEnabled(player);
    }

    private static void UpdatePlayerAlert(int player_id, long player_last_alert_sent)
    {
        var player = ServiceContext.PlayerDataService.GetPlayer(player_id);
        if (player == null)
        {
            return;
        }

        player.LastAlertSent = player_last_alert_sent;
        ServiceContext.PlayerDataService.UpdatePlayer(player);
    }

    #endregion
}
