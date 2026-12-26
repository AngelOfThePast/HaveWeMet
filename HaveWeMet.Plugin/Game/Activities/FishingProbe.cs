using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Dalamud.Game.Chat;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using Lumina.Excel.Sheets;
using Character = FFXIVClientStructs.FFXIV.Client.Game.Character.Character;
using Map = Lumina.Excel.Sheets.Map;

namespace HaveWeMet;

public static unsafe class FishingProbe
{
    #region Fields

    private const uint FisherJobId = 18;
    private const uint IntuitionStatusId = 568;
    private const uint AnimationSlots = 4;
    private const int HolesShown = 4;
    private const int MapMiddle = 1024;
    private const long CheckMilliseconds = 1000;
    private const long RepeatMilliseconds = 30000;
    private const long MessageWindowMilliseconds = 15000;
    private const long EorzeaHourSeconds = 175;
    private const string AnimationKey = "fishing";
    private const string LogFileName = "fishing-probe.log";

    #endregion

    #region Properties

    private static long LastChecked { get; set; }
    private static long LastWritten { get; set; }
    private static long LastFished { get; set; }
    private static string LastSummary { get; set; } = string.Empty;

    #endregion

    #region Start and Stop

    public static void Start()
    {
        Plugin.GameFramework.Update += OnUpdate;
        Plugin.ChatGuiHandler.LogMessage += OnLogMessage;
    }

    public static void Dispose()
    {
        Plugin.GameFramework.Update -= OnUpdate;
        Plugin.ChatGuiHandler.LogMessage -= OnLogMessage;
    }

    #endregion

    #region Game Events

    private static void OnUpdate(IFramework framework)
    {
        var now = Environment.TickCount64;
        if (now - LastChecked >= CheckMilliseconds)
        {
            LastChecked = now;
            SafeAction.Run(() => Check(now), "Failed to run the fishing probe.");
        }
    }

    private static void Check(long now)
    {
        var you = Plugin.ObjectTable.LocalPlayer;
        if (you == null || you.ClassJob.RowId != FisherJobId)
        {
            return;
        }

        var state = YourState();
        if (state != FishingState.None)
        {
            LastFished = now;
        }

        if (LastFished == 0 || now - LastFished > MessageWindowMilliseconds)
        {
            return;
        }

        var fishers = Plugin.ObjectTable.OfType<IPlayerCharacter>()
                                        .Where(p => p.EntityId != you.EntityId && p.ClassJob.RowId == FisherJobId)
                                        .OrderBy(p => Vector3.Distance(p.Position, you.Position))
                                        .ToList();
        var summary = $"{state} bait {YourBait()} {string.Join(";", fishers.Select(f => $"{f.EntityId:X}{Animations(f)}"))}";
        if (summary == LastSummary && now - LastWritten < RepeatMilliseconds)
        {
            return;
        }

        LastSummary = summary;
        LastWritten = now;
        Write($"You: {state}, bait {YourBait()}, {Describe(you, you.Position)} | {Place(you.Position)}");
        foreach (var fisher in fishers)
        {
            Write($"    Fisher {fisher.EntityId:X}: {Describe(fisher, you.Position)}");
        }
    }

    private static FishingState YourState()
    {
        var framework = EventFramework.Instance();
        var handler = framework == null ? null : framework->EventHandlerModule.FishingEventHandler;
        return handler == null ? FishingState.None : handler->State;
    }

    private static string YourBait()
    {
        var baitId = PlayerState.Instance()->FishingBait;
        return $"{baitId} ({Plugin.DataManager.GetExcelSheet<Item>().GetRowOrDefault(baitId)?.Name.ExtractText()})";
    }

    private static string Describe(IPlayerCharacter player, Vector3 your_position)
    {
        var character = (Character*)player.Address;
        var hasIntuition = player.StatusList.Any(s => s.StatusId == IntuitionStatusId);
        return $"level {player.Level}, {Vector3.Distance(player.Position, your_position):F1}y, mode {character->Mode}/{character->ModeParam}, event {character->EventState}, {Animations(player)}, intuition {hasIntuition}, {player.StatusList.Count(s => s.StatusId != 0)} statuses";
    }

    private static string Animations(IPlayerCharacter player)
    {
        var character = (Character*)player.Address;
        var ids = new List<ushort> { character->Timeline.BaseOverride };
        for (var slot = 0u; slot < AnimationSlots; slot++)
        {
            ids.Add(character->Timeline.TimelineSequencer.GetSlotTimeline(slot));
        }

        var names = ids.Where(i => i != 0)
                       .Select(i => $"{i}={Plugin.DataManager.GetExcelSheet<ActionTimeline>().GetRowOrDefault(i)?.Key.ExtractText()}")
                       .ToList();
        var isFishing = names.Any(n => n.Contains(AnimationKey));
        return $"fishing {isFishing} [{string.Join(", ", names)}]";
    }

    private static string Place(Vector3 position)
    {
        var territoryId = Plugin.ClientStateHandler.TerritoryType;
        var unixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var weatherId = WeatherManager.Instance()->GetCurrentWeather();
        var weather = Plugin.DataManager.GetExcelSheet<Weather>().GetRowOrDefault(weatherId)?.Name.ExtractText();
        return $"territory {territoryId}, map {Plugin.ClientStateHandler.MapId}, ET hour {unixSeconds / EorzeaHourSeconds % 24}, weather {weather}, at {position.X:F1},{position.Z:F1} | nearest holes: {NearestHoles(territoryId, position)}";
    }

    private static string NearestHoles(uint territory_id, Vector3 position)
    {
        var territory = Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territory_id);
        if (territory == null)
        {
            return string.Empty;
        }

        var map = territory.Value.Map.Value;
        var yourPlace = new Vector2(position.X, position.Z);
        var holes = Plugin.DataManager.GetExcelSheet<FishingSpot>().Where(s => s.TerritoryType.RowId == territory_id)
                                                                   .Select(s => (Spot: s, Distance: Vector2.Distance(WorldPosition(s, map), yourPlace)))
                                                                   .OrderBy(s => s.Distance)
                                                                   .Take(HolesShown)
                                                                   .Select(s => $"{s.Spot.RowId} {s.Spot.PlaceName.Value.Name.ExtractText()} {s.Distance:F0}y from middle, radius {s.Spot.Radius}");
        return string.Join("; ", holes);
    }

    private static Vector2 WorldPosition(FishingSpot spot, Map map)
    {
        var scale = map.SizeFactor / 100f;
        return new Vector2(((spot.X - MapMiddle) / scale) - map.OffsetX, ((spot.Z - MapMiddle) / scale) - map.OffsetY);
    }

    private static void OnLogMessage(ILogMessage message)
    {
        SafeAction.Run(() => NoteMessage(message), "Failed to note a fishing message.");
    }

    private static void NoteMessage(ILogMessage message)
    {
        if (Plugin.ObjectTable.LocalPlayer?.ClassJob.RowId != FisherJobId)
        {
            return;
        }

        var numbers = Enumerable.Range(0, message.ParameterCount)
                                .Where(i => message.TryGetIntParameter(i, out _))
                                .Select(i => message.TryGetIntParameter(i, out var messageNumber) ? $"{i}={messageNumber}" : string.Empty);
        Write($"Message {message.LogMessageId} ({string.Join(", ", numbers)}): {message.FormatLogMessageForDebugging()}");
    }

    private static void Write(string line)
    {
        File.AppendAllText(Path.Combine(Plugin.PluginInterface.GetPluginConfigDirectory(), LogFileName), $"{DateTime.Now:HH:mm:ss.fff} {line}{Environment.NewLine}");
    }

    #endregion
}