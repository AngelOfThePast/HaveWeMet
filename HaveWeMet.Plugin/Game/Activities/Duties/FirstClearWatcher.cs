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

    #region Start and Stop

    public static void Start() => Plugin.ChatGuiHandler.LogMessage += OnLogMessage;

    public static void Dispose() => Plugin.ChatGuiHandler.LogMessage -= OnLogMessage;

    #endregion

    #region Game Events

    private static void OnLogMessage(ILogMessage message)
    {
        if (message.LogMessageId == AchievementEarnedMessage)
        {
            SafeAction.Run(() => CheckForFirstClear(message), "Failed to check a first time clear.");
        }
    }

    private static void CheckForFirstClear(ILogMessage message)
    {
        var earner = message.SourceEntity;
        if (earner?.IsPlayer != true || !message.TryGetIntParameter(0, out var achievementId))
        {
            return;
        }

        var earnerName = earner.Name.ExtractText();
        var isFirstClear = IsFirstClear((uint)achievementId);
        Plugin.PluginLog.Debug($"[FirstClear] {earnerName} earned achievement {achievementId} (first clear: {isFirstClear}).");
        var currentEncounter = ServiceContext.EncounterService.CurrentEncounter;
        if (!isFirstClear || currentEncounter == null || currentEncounter.IsZoneVisit || currentEncounter.IsPvpMatch())
        {
            return;
        }

        var achiever = ServiceContext.PlayerDataService.GetPlayer(earnerName, earner.HomeWorldId);
        if (achiever != null)
        {
            PlayerEncounterService.AddMarker(currentEncounter.Id, achiever.Id, EncounterMarker.FirstTimeClear);
        }
    }

    private static bool IsFirstClear(uint achievement_id)
    {
        var achievement = Plugin.DataManager.GetExcelSheet<Achievement>().GetRowOrDefault(achievement_id);
        var isFirstCount = achievement?.Type == CountAchievementType && achievement.Value.Data[0].RowId == FirstCount;
        return isFirstCount || achievement?.Type == DutyAchievementType;
    }

    #endregion
}
