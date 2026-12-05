# GlassDemo

A Dalamud plugin built on [Glasswork](https://github.com/XeldarAlz/FFXIV-Glasswork): a window with glass behind it and Glasswork's drop-in widgets in front of it.

## Build

```bash
dotnet build -c Release
```

Needs the .NET 10 SDK and Dalamud's assemblies on disk, like any Dalamud plugin: an XIVLauncher install puts them in `%AppData%\XIVLauncher\addon\Hooks\dev`, or set `DALAMUD_HOME` to an unpacked [dalamud-distrib](https://goatcorp.github.io/dalamud-distrib/latest.zip). The Glasswork packages come from nuget.org at the version pinned in `GlassDemo.csproj`.

## Run

In the game: `/xlsettings`, Experimental, Dev Plugin Locations, add `bin/Release/GlassDemo.dll`, then enable the plugin in `/xlplugins` and type `/glassdemo`.

## Where things are

- `Plugin.cs` creates the `GlassworkHost`, registers the command, calls `host.BeginFrame()` first and `host.EndFrame()` last in every draw, and on dispose unsubscribes from drawing before it disposes the host.
- `MainWindow.cs` is a `NoBackground` ImGui window with `host.DrawWindowBackground` for the glass and a `Gw` section with a toggle, a slider and a button that posts a toast.
- `GlassDemo.json` is the plugin manifest; the build zips it with the plugin.

Next steps: [Getting started](https://github.com/XeldarAlz/FFXIV-Glasswork/blob/main/docs/getting-started.md).
