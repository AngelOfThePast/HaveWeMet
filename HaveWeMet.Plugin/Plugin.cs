using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using Dalamud.Game.ClientState.Objects;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FluentDapperLite.Runner;
using KamiToolKit;

namespace HaveWeMet;

public class Plugin : IDalamudPlugin
{
    #region Properties

    [PluginService] public static ICommandManager CommandManager { get; private set; } = null!;

    [PluginService] public static ICondition ConditionHandler { get; private set; } = null!;

    [PluginService] public static IObjectTable ObjectCollection { get; private set; } = null!;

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

    public static GlassUi Glass { get; set; } = null!;

    public static PluginFonts Fonts { get; set; } = null!;

    public static WindowManager WindowManager { get; set; } = null!;

    public static SocialListHandler SocialListHandler { get; set; } = null!;

    public static PlayerLocationManager PlayerLocationManager { get; set; } = null!;

    public static PartyFinderWatcher PartyFinderWatcher { get; set; } = null!;

    public static DeepDungeonSaveMenuWatcher DeepDungeonSaveMenuWatcher { get; set; } = null!;

    public static PvpResultsWatcher PvpResultsWatcher { get; set; } = null!;

    private HaveWeMetProvider? HaveWeMetProvider { get; set; }

    private PartyFinderButton? PartyFinderButton { get; set; }

    #endregion

    #region Constructors

    public Plugin(IDalamudPluginInterface plugin_interface)
    {
        if (plugin_interface.IsDifferentVersionLoaded())
        {
            PluginLog.Error("Terminating plugin since another version of Have We Met is loaded.");
            return;
        }

        var isDatabaseLoadedSuccessfully = LoadDatabase();
        if (!isDatabaseLoadedSuccessfully)
        {
            return;
        }

        this.LanguageChanged(PluginInterface.UiLanguage);

        Glass = new GlassUi(PluginInterface, PluginLog);
        Fonts = new PluginFonts(PluginInterface.UiBuilder);
        WindowManager = new WindowManager();
        SocialListHandler = new SocialListHandler();
        PlayerLocationManager = new PlayerLocationManager();
        PartyFinderWatcher = new PartyFinderWatcher();
        DeepDungeonSaveMenuWatcher = new DeepDungeonSaveMenuWatcher();
        PvpResultsWatcher = new PvpResultsWatcher();

        RepositoryContext.Initialize(PluginInterface.GetPluginConfigDirectory());
        ServiceContext.Initialize();
        this.RunPostStartup();

        PluginInterface.LanguageChanged += this.LanguageChanged;
    }

    #endregion

    #region Methods

    public void Dispose()
    {
        PluginLog.Verbose("Entering Plugin.Dispose()");
        GC.SuppressFinalize(this);
        DisposePart(() => SocialListHandler.Dispose(), nameof(SocialListHandler));
        DisposePart(() => this.HaveWeMetProvider?.Dispose(), nameof(HaveWeMetProvider));
        DisposePart(() => CommandHandler.Dispose(), nameof(CommandHandler));
        DisposePart(HaveWeMet.HuntPortraits.Dispose, "HuntPortraits");
        DisposePart(() => NameplateHandler.Dispose(), nameof(NameplateHandler));
        DisposePart(() => EventDispatcher.Dispose(), nameof(EventDispatcher));
        DisposePart(() => ContextMenuHandler.Dispose(), nameof(ContextMenuHandler));
        DisposePart(() => GuiController.Dispose(), nameof(GuiController));
        DisposePart(ServiceContext.Dispose, nameof(ServiceContext));
        DisposePart(RepositoryContext.Dispose, nameof(RepositoryContext));
        DisposePart(() => PlayerLocationManager.Dispose(), nameof(PlayerLocationManager));
        DisposePart(() => this.PartyFinderButton?.Dispose(), nameof(PartyFinderButton));
        DisposePart(KamiToolKitLibrary.Dispose, nameof(KamiToolKitLibrary));
        DisposePart(() => PartyFinderWatcher.Dispose(), nameof(PartyFinderWatcher));
        DisposePart(() => DeepDungeonSaveMenuWatcher.Dispose(), nameof(DeepDungeonSaveMenuWatcher));
        DisposePart(() => PvpResultsWatcher.Dispose(), nameof(PvpResultsWatcher));
        DisposePart(BrawlerResultsWatcher.Dispose, nameof(BrawlerResultsWatcher));
        DisposePart(FieldOpRaidClears.Dispose, nameof(FieldOpRaidClears));
        DisposePart(HuntTrainShouts.Dispose, nameof(HuntTrainShouts));
        DisposePart(FishingProbe.Dispose, nameof(FishingProbe));
        DisposePart(TreasureDungeonProbe.Dispose, nameof(TreasureDungeonProbe));
        DisposePart(TreasureDungeonTracker.Dispose, nameof(TreasureDungeonTracker));
        DisposePart(FateInteractions.Dispose, nameof(FateInteractions));
        DisposePart(EmoteMessages.Dispose, nameof(EmoteMessages));
        DisposePart(FirstClears.Dispose, nameof(FirstClears));
        DisposePart(() => WindowManager.Dispose(), nameof(WindowManager));
        DisposePart(() => Glass.Dispose(), nameof(Glass));
        DisposePart(() => Fonts.Dispose(), nameof(Fonts));
        PluginInterface.LanguageChanged -= this.LanguageChanged;
    }

    private static void DisposePart(Action dispose, string part_name)
    {
        SafeAction.Run(dispose, $"Failed to dispose {part_name}.");
    }

    /// <summary>
    /// Sets the language to be used for loc.
    /// </summary>
    private void LanguageChanged(string lang_code)
    {
        var culture = new CultureInfo(lang_code);

        Language.Culture = culture;
        Utils.CurrentCulture = culture;
    }

    private static void SetPluginVersion()
    {
        PluginLog.Verbose("Entering Plugin.SetPluginVersion()");
        var pluginVersion = PluginInterface.GetPluginVersion();
        var config = ServiceContext.ConfigService.GetConfig();
        config.PluginVersion = pluginVersion;
        ServiceContext.ConfigService.SaveConfig(config);
    }

    private static bool LoadDatabase()
    {
        try
        {
            PluginLog.Verbose("Entering Plugin.LoadDatabase()");
            var dataSource = Path.Combine(PluginInterface.GetPluginConfigDirectory(), "data.db");
            SQLiteFluentMigratorRunner.Run(dataSource, Assembly.GetExecutingAssembly());
            return true;
        }
        catch (Exception exception)
        {
            // Log the error to the console and then return false,
            // originally, this method would not return anything if an exception thrown.
            // This method still has the same result if an uncaught error was thrown.
            PluginLog.Error(exception, "Failed to load database.");
            return false;
        }
    }

    private void RunPostStartup()
    {
        Task.Run(async () =>
    {
        PluginLog.Verbose("Entering Plugin.RunPostStartup()");
        EncounterService.EnsureNoOpenEncounters();
        ServiceContext.PlayerCacheService.LoadPlayers();
        LocalPlayerService.EnsureYourCharacterPlayers();
        SetPluginVersion();
        ServiceContext.BackupService.Startup();
        GuiController.Start();
        ContextMenuHandler.Start();
        EventDispatcher.Start();
        NameplateHandler.Start();
        CommandHandler.Start();
        PlayerLocationManager.Start();
        PartyFinderWatcher.Start();
        DeepDungeonSaveMenuWatcher.Start();
        PvpResultsWatcher.Start();
        BrawlerResultsWatcher.Start();
        FieldOpRaidClears.Start();
        HuntTrainShouts.Start();
        FishingProbe.Start();
        TreasureDungeonProbe.Start();
        TreasureDungeonTracker.Start();
        FateInteractions.Start();
        EmoteMessages.Start();
        FirstClears.Start();
        SocialListHandler.Start();
        ServiceContext.PlayerProcessService.Start();
        this.HaveWeMetProvider = new HaveWeMetProvider(PluginInterface, new HaveWeMetAPI());
        await KamiToolKitLibrary.InitializeAsync(PluginInterface, "Have We Met?");
        this.PartyFinderButton = new PartyFinderButton();
        await this.PartyFinderButton.EnableAsync();
    });
    }

    #endregion
}
