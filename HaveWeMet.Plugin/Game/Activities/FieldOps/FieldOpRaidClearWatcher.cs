using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.Chat;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class FieldOpRaidClearWatcher
{
    #region Fields

    private const uint EnlightenmentSilverObol = 51975;
    private const uint EnlightenmentGoldObol = 51976;
    private const uint ObtainedCurrencyMessage = 3599;
    private const uint CurrencyCappedMessage = 3539;
    private const uint MettleGainedMessage = 9635;

    #endregion

    #region Properties

    private static uint[] RewardMessages { get; } = [ObtainedCurrencyMessage, CurrencyCappedMessage];
    private static uint[] RaidOnlyRewards { get; } = [EnlightenmentSilverObol, EnlightenmentGoldObol];
    private static HashSet<uint>? RewardItemIds { get; set; }

    #endregion

    #region Start and Stop

    public static void Start()
    {
        Plugin.ChatGuiHandler.ChatMessage += OnChat;
        Plugin.ChatGuiHandler.LogMessage += OnLogMessage;
    }

    public static void Dispose()
    {
        Plugin.ChatGuiHandler.ChatMessage -= OnChat;
        Plugin.ChatGuiHandler.LogMessage -= OnLogMessage;
    }

    #endregion

    #region Game Events

    private static void OnLogMessage(ILogMessage message)
    {
        SafeAction.Run(() => CheckForClear(message), "Failed to check a field op raid clear.");
    }

    private static void OnChat(IChatMessage message)
    {
        SafeAction.Run(() => CheckForClear(message), "Failed to check a field op raid clear.");
    }

    private static void CheckForClear(ILogMessage message)
    {
        var isReward = RewardMessages.Contains(message.LogMessageId) && NumberParameters(message).Any(n => RewardItems().Contains((uint)n));
        var isBozjaRaidEnd = message.LogMessageId == MettleGainedMessage && ServiceContext.FieldOpService.IsInBozjaRaid;
        if (isReward || isBozjaRaidEnd)
        {
            ServiceContext.FieldOpService.MarkOpenRaidCleared();
        }
    }

    private static void CheckForClear(IChatMessage message)
    {
        if (message.Sender.TextValue.Length == 0 && MentionsRaidReward(message))
        {
            ServiceContext.FieldOpService.MarkOpenRaidCleared();
        }
    }

    private static IEnumerable<int> NumberParameters(ILogMessage message)
    {
        return Enumerable.Range(0, message.ParameterCount)
                         .Select(i => message.TryGetIntParameter(i, out var messageNumber) ? messageNumber : 0)
                         .Where(n => n > 0);
    }

    private static bool MentionsRaidReward(IChatMessage message)
    {
        return message.Message.Payloads.OfType<ItemPayload>()
                                       .Any(i => RewardItems().Contains(i.ItemId));
    }

    private static HashSet<uint> RewardItems()
    {
        RewardItemIds ??= Plugin.DataManager.GetExcelSheet<TomestonesItem>().Select(t => t.Item.RowId)
                                                                            .Where(i => i != 0)
                                                                            .Concat(RaidOnlyRewards)
                                                                            .ToHashSet();
        return RewardItemIds;
    }

    #endregion
}
