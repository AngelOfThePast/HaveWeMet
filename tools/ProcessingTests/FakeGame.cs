using System.Data.SQLite;
using System.Reflection;
using Dalamud.Game.Text.Sanitizer;
using Dalamud.Game;
using Dalamud.Plugin.Services;
using Dalamud.Plugin;
using HaveWeMet;
using Lumina;
using Lumina.Excel;
using Lumina.Excel.Sheets;

namespace ProcessingTests;

public static class FakeGame
{
    #region Fields

    private const string GameFolder = @"C:\Program Files (x86)\SquareEnix\FINAL FANTASY XIV - A Realm Reborn\game\sqpack";

    #endregion

    #region Properties

    public static List<string> Errors { get; } = [];
    public static List<string> Log { get; } = [];
    public static uint TerritoryId { get; set; }
    private static string? CharacterName { get; set; }
    private static uint CharacterWorldId { get; set; }
    public static DirectoryInfo Folder { get; } = Directory.CreateTempSubdirectory("hwm-processing-tests");

    // Backups go two folders above this one, so it is nested to keep them away from the real ones.
    private static DirectoryInfo ConfigFolder { get; } = Folder.CreateSubdirectory(Path.Combine("pluginConfigs", "HaveWeMet"));

    #endregion

    #region Actions

    public static void Start(bool is_patched = false)
    {
        var gameData = new GameData(Environment.GetEnvironmentVariable("FFXIV_SQPACK") ?? GameFolder, new LuminaOptions { PanicOnSheetChecksumMismatch = false });
        if (is_patched)
        {
            PretendPatch.Install(gameData.Excel);
        }

        var sanitizer = new Sanitizer(ClientLanguage.English);
        var you = FakeCharacter.Create();
        FakeNameCheck.Start();
        Give(nameof(Plugin.PluginLog), Answer<IPluginLog>((m, a) => WriteLog(m.Name, a)));
        Give(nameof(Plugin.DataManager), new FakeDataManager(gameData));
        Give(nameof(Plugin.ClientStateHandler), Answer<IClientState>((m, _) => m.Name switch
        {
            "get_TerritoryType" => TerritoryId,
            "get_IsLoggedIn" => true,
            _ => null,
        }));
        Give(nameof(Plugin.PlayerState), Answer<IPlayerState>((m, _) => m.Name switch
        {
            "get_ContentId" => PretendPlay.YourContentId,
            "get_IsLoaded" => CharacterName != null,
            "get_CharacterName" => CharacterName,
            "get_HomeWorld" => new RowRef<World>(gameData.Excel, CharacterWorldId),
            _ => null,
        }));
        Give(nameof(Plugin.ObjectTable), Answer<IObjectTable>((m, _) => m.Name == "get_LocalPlayer" && CharacterName != null ? you : null));
        Give(nameof(Plugin.ConditionHandler), Answer<ICondition>((_, _) => null));
        Give(nameof(Plugin.PluginInterface), Answer<IDalamudPluginInterface>((m, _) => m.Name switch
        {
            "GetPluginConfigDirectory" => ConfigFolder.FullName,
            "get_ConfigDirectory" => ConfigFolder,
            "get_InternalName" => "HaveWeMet",
            "get_Sanitizer" => sanitizer,
            _ => null,
        }));
    }

    // Your own character, for the few parts that ask who you are. It is gone again once disposed.
    public static CharacterLoaded LoadCharacter(string name, uint world_id)
    {
        CharacterName = name;
        CharacterWorldId = world_id;
        return new CharacterLoaded();
    }

    public static void UnloadCharacter() => CharacterName = null;

    public static int TimesLogged(string text)
    {
        lock (Log)
        {
            return Log.Count(l => l.Contains(text));
        }
    }

    public static void DeleteFolder()
    {
        SQLiteConnection.ClearAllPools();
        Folder.Delete(true);
    }

    private static object? WriteLog(string level, object?[] arguments)
    {
        var line = string.Join(" ", arguments.Where(a => a is string or Exception));
        lock (Log)
        {
            Log.Add(line);
            if (level is "Error" or "Fatal")
            {
                Errors.Add(line);
            }
        }

        return null;
    }

    private static void Give(string property_name, object service)
    {
        typeof(Plugin).GetProperty(property_name)!.GetSetMethod(true)!.Invoke(null, [service]);
    }

    private static T Answer<T>(Func<MethodInfo, object?[], object?> answer) where T : class
    {
        var service = DispatchProxy.Create<T, FakeService>();
        ((FakeService)(object)service).Answer = answer;
        return service;
    }

    #endregion
}

public sealed class CharacterLoaded : IDisposable
{
    public void Dispose() => FakeGame.UnloadCharacter();
}

public class FakeService : DispatchProxy
{
    public Func<MethodInfo, object?[], object?> Answer { get; set; } = (_, _) => null;

    protected override object? Invoke(MethodInfo? asked, object?[]? arguments)
    {
        var answer = this.Answer(asked!, arguments ?? []);
        var type = asked!.ReturnType;
        return answer ?? (type.IsValueType && type != typeof(void) ? Activator.CreateInstance(type) : null);
    }
}
