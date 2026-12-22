using System.Linq;
using Dalamud.Game.Chat;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class FirstClearWatcher
{
    #region Fields

    private const uint AchievementEarnedMessage = 952;
    private const byte CountAchievementType = 1;
    private const byte DutyAchievementType = 14;
    private const uint FirstCount = 1;

    #endregion

    #region Methods

    public static void Start()
    {
        Plugin.ChatGuiHandler.LogMessage += OnLogMessage;
    }

    public static void Dispose()
    {
        Plugin.ChatGuiHandler.LogMessage -= OnLogMessage;
    }

    private static void OnLogMessage(ILogMessage message)
    {
        if (message.LogMessageId == AchievementEarnedMessage)
        {
            SafeAction.Run(() => CheckForFirstClear(message), "check a first time clear");
        }
    }

    private static void CheckForFirstClear(ILogMessage message)
    {
        if (!message.TryGetIntParameter(0, out var achievementId) ||
            message.SourceEntity is not { IsPlayer: true } earner)
        {
            return;
        }

        var earnerName = earner.Name.ExtractText();
        var isFirstClear = Plugin.DataManager.GetExcelSheet<Achievement>().GetRowOrDefault(((uint)achievementId)) is { } achievement &&
                           (achievement.Type == DutyAchievementType ||
                            (achievement.Type == CountAchievementType &&
                             achievement.Data[0].RowId == FirstCount));
        Plugin.PluginLog.Information($"[FirstClear] {earnerName} earned achievement {achievementId} (first clear: {isFirstClear}).");
        if (!isFirstClear ||
            ServiceContext.EncounterService.CurrentEncounter is not { IsZoneVisit: false } currentEncounter ||
            currentEncounter.IsPvpMatch())
        {
            return;
        }

        if (ServiceContext.PlayerDataService.GetPlayer(earnerName, earner.HomeWorldId) is { } achiever)
        {
            PlayerEncounterService.AddMarker(currentEncounter.Id, achiever.Id, EncounterMarker.FirstTimeClear);
        }
    }

    #endregion
}
