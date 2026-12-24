using System.Reflection;
using System.Runtime.Loader;
using ProcessingTests;

// Hands made-up game updates to HWM's processing code and checks what it saves. Nothing here touches the running game or the real database.
// dotnet run            every test
// dotnet run -- fate    only the tests with that word in them
var pluginFolder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "Plugin"));
var dalamudFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "addon", "Hooks", "dev");
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    var file = new[] { pluginFolder, dalamudFolder }.Select(f => Path.Combine(f, $"{name.Name}.dll"))
                                                    .FirstOrDefault(File.Exists);
    return file == null ? null : context.LoadFromAssemblyPath(file);
};
return TestRunner.Run(args.FirstOrDefault() ?? string.Empty);
