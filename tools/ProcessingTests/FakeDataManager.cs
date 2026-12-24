using Dalamud.Game;
using Dalamud.Plugin.Services;
using Lumina;
using Lumina.Data;
using Lumina.Data.Files;
using Lumina.Excel;

namespace ProcessingTests;

// Reads the installed game's own files, the way Dalamud does inside the game.
public sealed class FakeDataManager(GameData game_data) : IDataManager
{
    public ClientLanguage Language => ClientLanguage.English;
    public GameData GameData => game_data;
    public ExcelModule Excel => game_data.Excel;
    public bool HasModifiedGameDataFiles => false;

    public ExcelSheet<T> GetExcelSheet<T>(ClientLanguage? language = null, string? name = null) where T : struct, IExcelRow<T> => this.Excel.GetSheet<T>(Lumina.Data.Language.English, name);
    public SubrowExcelSheet<T> GetSubrowExcelSheet<T>(ClientLanguage? language = null, string? name = null) where T : struct, IExcelSubrow<T> => this.Excel.GetSubrowSheet<T>(Lumina.Data.Language.English, name);
    public FileResource? GetFile(string path) => game_data.GetFile(path);
    public T? GetFile<T>(string path) where T : FileResource => game_data.GetFile<T>(path);
    public Task<T> GetFileAsync<T>(string path, CancellationToken cancellation_token) where T : FileResource => Task.FromResult(game_data.GetFile<T>(path)!);
    public bool FileExists(string path) => game_data.FileExists(path);
}
