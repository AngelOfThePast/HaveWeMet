using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using FluentDapperLite.Runner;
using KamiToolKit;

namespace HaveWeMet;

public class Plugin : IDalamudPlugin
{
    #region Properties

    [PluginService] public static ICommandManager CommandManager { get; private set; } = null!;

    [PluginService] public static ICondition ConditionHandler { get; private set; } = null!;

    [PluginService] public static IClientState ClientStateHandler { get; private set; } = null!;

    [PluginService] public static IPlayerState PlayerState { get; private set; } = null!;

    [PluginService] public static IObjectTable ObjectTable { get; private set; } = null!;

    [PluginService] public static IChatGui ChatGuiHandler { get; private set; } = null!;

    [PluginService] public static ISeStringEvaluator SeStringEvaluator { get; private set; } = null!;

    [PluginService] public static IFramework GameFramework { get; private set; } = null!;

    [PluginService] public static IDalamudPluginInterface PluginInterface { get; private set; } = null!;

    [PluginService] public static IPluginLog PluginLog { get; set; } = null!;

    [PluginService] public static IGameInteropProvider HookManager { get; set; } = null!;

    [PluginService] public static IContextMenu ContextMenu { get; set; } = null!;

    [PluginService] public static INamePlateGui NamePlateGuiHandler { get; set; } = null!;

    [PluginService] public static IDataManager DataManager { get; set; } = null!;

    [PluginService] public static ITargetManager TargetManager { get; set; } = null!;

    [PluginService] public static IDutyState DutyState { get; private set; } = null!;

    [PluginService] public static IPartyList PartyList { get; private set; } = null!;

    [PluginService] public static IAddonLifecycle AddonLifecycle { get; private set; } = null!;

    [PluginService] public static IGameGui GameGui { get; private set; } = null!;

    [PluginService] public static ITextureProvider TextureProvider { get; private set; } = null!;

#if TEST_DATABASE
    public static string DataFolder => Path.Combine(PluginInterface.AssemblyLocation.DirectoryName!, "TestDatabase");
#else
    public static string DataFolder => PluginInterface.GetPluginConfigDirectory();
#endif

    public static bool IsOnWine { get; private set; }

    public static GlassUi Glass { get; set; } = null!;

    public static PluginFonts Fonts { get; set; } = null!;

    public static WindowManager WindowManager { get; set; } = null!;

    public static SocialListHandler SocialListHandler { get; set; } = null!;

    public static TerritoryWatcher TerritoryWatcher { get; set; } = null!;

    public static PartyFinderWatcher PartyFinderWatcher { get; set; } = null!;

    public static DeepDungeonSaveMenuWatcher DeepDungeonSaveMenuWatcher { get; set; } = null!;

    public static PvpResultsWatcher PvpResultsWatcher { get; set; } = null!;

    private HaveWeMetIpcProvider? IpcProvider { get; set; }

    private PartyFinderButton? PartyFinderButton { get; set; }

    private bool IsLoaded { get; set; }

    private volatile bool IsStopping;

    #endregion

    #region Constructors

    public Plugin(IDalamudPluginInterface plugin_interface)
    {
        if (plugin_interface.IsDifferentVersionLoaded())
        {
            PluginLog.Error("Terminating plugin since another version of Have We Met is loaded.");
            return;
        }

        IsOnWine = Util.IsWine();
        if (!LoadDatabase())
        {
            return;
        }

        this.LanguageChanged(PluginInterface.UiLanguage);

        Glass = new GlassUi(PluginInterface, PluginLog);
        Fonts = new PluginFonts(PluginInterface.UiBuilder);
        WindowManager = new WindowManager();
        SocialListHandler = new SocialListHandler();
        TerritoryWatcher = new TerritoryWatcher();
        PartyFinderWatcher = new PartyFinderWatcher();
        DeepDungeonSaveMenuWatcher = new DeepDungeonSaveMenuWatcher();
        PvpResultsWatcher = new PvpResultsWatcher();

        RepositoryContext.Initialize(DataFolder);
        ServiceContext.Initialize();
        this.IsLoaded = true;

        Task.Run(this.StartSafelyAsync);

        PluginInterface.LanguageChanged += this.LanguageChanged;
    }

    #endregion

    #region Start and Stop

    private async Task StartSafelyAsync()
    {
        try
        {
            await this.StartAsync();
        }
        catch (Exception ex)
        {
            PluginLog.Error(ex, "Failed to start Have We Met?.");
        }
    }

    private async Task StartAsync()
    {
        EncounterService.EnsureNoOpenEncounters();
        ServiceContext.PlayerCacheService.LoadPlayers();
        LocalPlayerService.EnsureYourCharacterPlayers();
        if (this.IsStopping)
        {
            return;
        }

        var config = ServiceContext.ConfigService.GetConfig();
        config.PluginVersion = PluginInterface.GetPluginVersion();
        ServiceContext.ConfigService.SaveConfig(config);

#if !TEST_DATABASE
        SafeAction.Run(ServiceContext.BackupService.Startup, "Failed to back up the database.");
#endif
        GuiController.Start();
        ContextMenuHandler.Start();
        EventDispatcher.Start();
        NameplateHandler.Start();
        CommandHandler.Start();
        TerritoryWatcher.Start();
        PartyFinderWatcher.Start();
        DeepDungeonSaveMenuWatcher.Start();
        PvpResultsWatcher.Start();
        BrawlerResultsWatcher.Start();
        FieldOpRaidClearWatcher.Start();
        HuntShoutWatcher.Start();
#if DEBUG
        FishingProbe.Start();
        TreasureDungeonProbe.Start();
#endif
        TreasureDungeonTracker.Start();
        FateInteractionWatcher.Start();
        EmoteMessageWatcher.Start();
        FirstClearWatcher.Start();
        SocialListHandler.Start();
        ServiceContext.PlayerTrackingService.Start();
        this.IpcProvider = new HaveWeMetIpcProvider(PluginInterface, new HaveWeMetAPI());
        await KamiToolKitLibrary.InitializeAsync(PluginInterface, "Have We Met?");
        this.PartyFinderButton = new PartyFinderButton();
        await this.PartyFinderButton.EnableAsync();
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);
        this.IsStopping = true;
        if (!this.IsLoaded)
        {
            return;
        }

        PluginInterface.LanguageChanged -= this.LanguageChanged;
        DisposePart(() => SocialListHandler.Dispose(), nameof(SocialListHandler));
        DisposePart(() => this.IpcProvider?.Dispose(), nameof(IpcProvider));
        DisposePart(() => CommandHandler.Dispose(), nameof(CommandHandler));
        DisposePart(() => NameplateHandler.Dispose(), nameof(NameplateHandler));
        DisposePart(() => EventDispatcher.Dispose(), nameof(EventDispatcher));
        DisposePart(() => ContextMenuHandler.Dispose(), nameof(ContextMenuHandler));
        DisposePart(() => GuiController.Dispose(), nameof(GuiController));
        DisposePart(() => TerritoryWatcher.Dispose(), nameof(TerritoryWatcher));
        DisposePart(() => this.PartyFinderButton?.Dispose(), nameof(PartyFinderButton));
        DisposePart(KamiToolKitLibrary.Dispose, nameof(KamiToolKitLibrary));
        DisposePart(() => PartyFinderWatcher.Dispose(), nameof(PartyFinderWatcher));
        DisposePart(() => DeepDungeonSaveMenuWatcher.Dispose(), nameof(DeepDungeonSaveMenuWatcher));
        DisposePart(() => PvpResultsWatcher.Dispose(), nameof(PvpResultsWatcher));
        DisposePart(BrawlerResultsWatcher.Dispose, nameof(BrawlerResultsWatcher));
        DisposePart(FieldOpRaidClearWatcher.Dispose, nameof(FieldOpRaidClearWatcher));
        DisposePart(HuntShoutWatcher.Dispose, nameof(HuntShoutWatcher));
#if DEBUG
        DisposePart(FishingProbe.Dispose, nameof(FishingProbe));
        DisposePart(TreasureDungeonProbe.Dispose, nameof(TreasureDungeonProbe));
#endif
        DisposePart(TreasureDungeonTracker.Dispose, nameof(TreasureDungeonTracker));
        DisposePart(FateInteractionWatcher.Dispose, nameof(FateInteractionWatcher));
        DisposePart(EmoteMessageWatcher.Dispose, nameof(EmoteMessageWatcher));
        DisposePart(FirstClearWatcher.Dispose, nameof(FirstClearWatcher));
        DisposePart(() => WindowManager.Dispose(), nameof(WindowManager));
        DisposePart(HaveWeMet.HuntPortraits.Dispose, nameof(HuntPortraits));
        DisposePart(() => Glass.Dispose(), nameof(Glass));
        DisposePart(() => Fonts.Dispose(), nameof(Fonts));
        DisposePart(ServiceContext.Dispose, nameof(ServiceContext));
        DisposePart(RepositoryContext.Dispose, nameof(RepositoryContext));
    }

    private static void DisposePart(Action dispose, string part_name) => SafeAction.Run(dispose, $"Failed to dispose {part_name}.");

    private void LanguageChanged(string lang_code)
    {
        var culture = new CultureInfo(lang_code);

        Language.Culture = culture;
        LanguageLookup.CurrentCulture = culture;
    }

    private static bool LoadDatabase()
    {
        try
        {
            var dataSource = Path.Combine(DataFolder, "data.db");
            SQLiteFluentMigratorRunner.Run(dataSource, Assembly.GetExecutingAssembly());
            return true;
        }
        catch (Exception exception)
        {
            PluginLog.Error(exception, "Failed to load database.");
            return false;
        }
    }

    #endregion
}
