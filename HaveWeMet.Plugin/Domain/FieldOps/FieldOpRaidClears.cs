using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.Chat;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class FieldOpRaidClears
{
    #region Fields

    private const uint EnlightenmentSilverObol = 51975;
    private const uint EnlightenmentGoldObol = 51976;
    private const uint ObtainedCurrencyMessage = 3599;
    private const uint CurrencyCappedMessage = 3539;
    private const uint MettleGainedMessage = 9635;
    private static readonly uint[] RewardMessages = [ObtainedCurrencyMessage, CurrencyCappedMessage];
    private static readonly uint[] RaidOnlyRewards = [EnlightenmentSilverObol, EnlightenmentGoldObol];
    private static HashSet<uint>? RewardItemIds;

    #endregion

    #region Methods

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

    private static void OnLogMessage(ILogMessage message)
    {
        SafeAction.Run(() => CheckForClear(message), "check a field op raid clear");
    }

    private static void CheckForClear(ILogMessage message)
    {
        if (RewardMessages.Contains(message.LogMessageId) &&
            NumberParameters(message).Any(n => RewardItems().Contains((uint)n)))
        {
            ServiceContext.FieldOpService.MarkOpenRaidCleared();
        }
        else if (IsRaidMettle(message))
        {
            ServiceContext.FieldOpService.MarkOpenRaidCleared();
        }
    }

    private static bool IsRaidMettle(ILogMessage message)
    {
        return message.LogMessageId == MettleGainedMessage &&
               ServiceContext.FieldOpService.IsInBozjaRaid;
    }

    private static IEnumerable<int> NumberParameters(ILogMessage message)
    {
        return Enumerable.Range(0, message.ParameterCount)
                         .Select(i => message.TryGetIntParameter(i, out var number) ? number : 0)
                         .Where(n => n > 0);
    }

    private static void OnChat(IChatMessage message)
    {
        SafeAction.Run(() => CheckForClear(message), "check a field op raid clear");
    }

    private static void CheckForClear(IChatMessage message)
    {
        if (IsFromGame(message) &&
            MentionsRaidReward(message))
        {
            ServiceContext.FieldOpService.MarkOpenRaidCleared();
        }
    }

    private static bool IsFromGame(IChatMessage message)
    {
        return message.Sender.TextValue.Length == 0;
    }

    private static bool MentionsRaidReward(IChatMessage message)
    {
        return message.Message.Payloads.OfType<ItemPayload>()
                                       .Any(i => RewardItems().Contains(i.ItemId));
    }

    private static HashSet<uint> RewardItems()
    {
        return RewardItemIds ??= Plugin.DataManager.GetExcelSheet<TomestonesItem>().Select(r => r.Item.RowId)
                                                                                   .Where(i => i != 0)
                                                                                   .Concat(RaidOnlyRewards)
                                                                                   .ToHashSet();
    }

    #endregion
}
