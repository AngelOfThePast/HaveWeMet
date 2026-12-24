using System;

namespace HaveWeMet;

public static class ServiceContext
{
    #region Properties

    public static BackupService BackupService { get; set; } = null!;

    public static GroupService GroupService { get; set; } = null!;

    public static ConfigService ConfigService { get; set; } = null!;

    public static EncounterService EncounterService { get; set; } = null!;

    public static PlayerDataService PlayerDataService { get; set; } = null!;

    public static PlayerNameplateService PlayerNameplateService { get; set; } = null!;

    public static PlayerGroupService PlayerGroupService { get; set; } = null!;

    public static PlayerTagService PlayerTagService { get; set; } = null!;

    public static PlayerHistoryService PlayerHistoryService { get; set; } = null!;

    public static PlayerEncounterService PlayerEncounterService { get; set; } = null!;

    public static PlayerTrackingService PlayerTrackingService { get; set; } = null!;

    public static FieldOpService FieldOpService { get; set; } = null!;

    public static HuntTrainService HuntTrainService { get; set; } = null!;

    public static FateService FateService { get; set; } = null!;

    public static DeepDungeonService DeepDungeonService { get; set; } = null!;

    public static PlayerCacheService PlayerCacheService { get; set; } = null!;

    public static TagService TagService { get; set; } = null!;

    public static LocalPlayerService LocalPlayerService { get; set; } = null!;

    public static SocialListService SocialListService { get; set; } = null!;

    #endregion

    #region Start and Stop

    public static void Initialize()
    {
        ConfigService = new ConfigService();
        BackupService = new BackupService();
        GroupService = new GroupService();
        TagService = new TagService();
        EncounterService = new EncounterService();
        PlayerNameplateService = new PlayerNameplateService();
        PlayerGroupService = new PlayerGroupService();
        PlayerTagService = new PlayerTagService();
        PlayerHistoryService = new PlayerHistoryService();
        PlayerCacheService = new PlayerCacheService();
        PlayerDataService = new PlayerDataService();
        PlayerEncounterService = new PlayerEncounterService();
        PlayerTrackingService = new PlayerTrackingService();
        FieldOpService = new FieldOpService();
        HuntTrainService = new HuntTrainService();
        FateService = new FateService();
        DeepDungeonService = new DeepDungeonService();
        LocalPlayerService = new LocalPlayerService();
        SocialListService = new SocialListService();
    }

    public static void Dispose()
    {
        DisposeService(PlayerTrackingService.Dispose, nameof(PlayerTrackingService));
        DisposeService(FieldOpService.Dispose, nameof(FieldOpService));
        DisposeService(HuntTrainService.Dispose, nameof(HuntTrainService));
        DisposeService(FateService.Dispose, nameof(FateService));
        DisposeService(EncounterService.Dispose, nameof(EncounterService));
    }

    private static void DisposeService(Action dispose, string service_name) => SafeAction.Run(dispose, $"Failed to dispose {service_name}.");

    #endregion
}
