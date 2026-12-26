using System.Reflection;
using System.Runtime.Loader;
using ProcessingTests;

// Hands made-up game updates to HWM's processing code and checks what it saves. Nothing here touches the running game or the real database.
// dotnet run            every test
// dotnet run -- fate    only the tests with that word in them
// dotnet run -- random 100     plays that many made-up evenings and checks that every count adds up (add a number to start from another one)
// dotnet run -- find "Worqor"    the game's numbers for anything with that in its name
// dotnet run -- picture "ui/uld/MobHunt6_hr1.tex"    saves one of the game's pictures, to measure in Paint
// dotnet run -- patch            plays through a made-up expansion (PretendPatch.cs)
// dotnet run -- patch DutyTests  the ordinary tests, with that expansion installed
var pluginFolder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "Plugin"));
var dalamudFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "addon", "Hooks", "dev");
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    var file = new[] { pluginFolder, dalamudFolder }.Select(f => Path.Combine(f, $"{name.Name}.dll"))
                                                    .FirstOrDefault(File.Exists);
    return file == null ? null : context.LoadFromAssemblyPath(file);
};
return TestRunner.Start(args);
