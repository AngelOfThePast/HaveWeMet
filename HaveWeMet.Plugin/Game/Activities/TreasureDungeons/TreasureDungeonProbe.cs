using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Dalamud.Game.Chat;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using GameObject = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;

namespace HaveWeMet;

public static unsafe class TreasureDungeonProbe
{
    #region Fields

    private const long CheckMilliseconds = 500;
    private const float OverworldRange = 40f;
    private const string LogFileName = "treasure-probe.log";

    #endregion

    #region Properties

    private static Dictionary<ulong, string> SeenObjects { get; } = [];
    private static long LastChecked { get; set; }
    private static string LastPlace { get; set; } = string.Empty;
    private static string LastParty { get; set; } = string.Empty;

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
            SafeAction.Run(Check, "Failed to run the treasure dungeon probe.");
        }
    }

    private static void Check()
    {
        var you = Plugin.ObjectTable.LocalPlayer;
        if (you == null || !IsWatching())
        {
            return;
        }

        var place = $"territory {Plugin.ClientStateHandler.TerritoryType}, map {Plugin.ClientStateHandler.MapId}, treasure dungeon {IsTreasureDungeon()}, {DescribeDirector()}";
        if (place != LastPlace)
        {
            LastPlace = place;
            Write($"Place: {place}");
        }

        var party = string.Join(", ", Plugin.PartyList.Select(m => $"{m.EntityId:X} job {m.ClassJob.RowId} territory {m.Territory.RowId} hp {(m.CurrentHP == 0 ? "none" : "some")}"));
        if (party != LastParty)
        {
            LastParty = party;
            Write($"Party: {party}");
        }

        NoteObjects(you.Position);
    }

    private static void NoteObjects(Vector3 your_position)
    {
        var isInDungeon = IsTreasureDungeon();
        var nearbyObjects = Plugin.ObjectTable.Where(o => IsWorthNoting(o, isInDungeon, your_position))
                                              .ToList();
        foreach (var nearbyObject in nearbyObjects)
        {
            NoteObject(nearbyObject, your_position);
        }

        var presentIds = nearbyObjects.Select(o => o.GameObjectId)
                                      .ToHashSet();
        foreach (var goneId in SeenObjects.Keys.Where(k => !presentIds.Contains(k))
                                               .ToList())
        {
            Write($"    Gone {goneId:X}: {SeenObjects[goneId]}");
            SeenObjects.Remove(goneId);
        }
    }

    private static void NoteObject(IGameObject nearby_object, Vector3 your_position)
    {
        var gameObject = (GameObject*)nearby_object.Address;
        var state = $"{nearby_object.ObjectKind} {nearby_object.BaseId} \"{nearby_object.Name}\", targetable {nearby_object.IsTargetable}, dead {nearby_object.IsDead}, event state {gameObject->EventState}, draws {gameObject->RenderFlags}";
        var lastState = SeenObjects.GetValueOrDefault(nearby_object.GameObjectId);
        if (lastState != state)
        {
            SeenObjects[nearby_object.GameObjectId] = state;
            Write($"    {(lastState == null ? "New" : "Changed")} {nearby_object.GameObjectId:X}: {state}, {Vector3.Distance(nearby_object.Position, your_position):F0}y at {nearby_object.Position.X:F1},{nearby_object.Position.Y:F1},{nearby_object.Position.Z:F1}");
        }
    }

    private static bool IsWorthNoting(IGameObject nearby_object, bool is_in_dungeon, Vector3 your_position)
    {
        return nearby_object.ObjectKind switch
        {
            ObjectKind.Treasure => true,
            ObjectKind.EventObj => is_in_dungeon || Vector3.Distance(nearby_object.Position, your_position) < OverworldRange,
            ObjectKind.BattleNpc => is_in_dungeon,
            _ => false,
        };
    }

    private static string DescribeDirector()
    {
        var framework = EventFramework.Instance();
        var director = framework == null ? null : framework->GetInstanceContentDirector();
        return director == null
            ? "no director"
            : $"director {director->InstanceContentType}, content {director->ContentDirector.Director.ContentId}, sequence {director->ContentDirector.Director.Sequence}";
    }

    private static void OnLogMessage(ILogMessage message)
    {
        SafeAction.Run(() => NoteMessage(message), "Failed to note a treasure dungeon message.");
    }

    private static void NoteMessage(ILogMessage message)
    {
        if (!IsWatching())
        {
            return;
        }

        var numbers = Enumerable.Range(0, message.ParameterCount)
                                .Select(i => message.TryGetIntParameter(i, out var messageNumber) ? $"{i}={messageNumber}" : $"{i}=text");
        Write($"Message {message.LogMessageId} ({string.Join(", ", numbers)}): {message.FormatLogMessageForDebugging()}");
    }

    private static void Write(string line)
    {
        File.AppendAllText(Path.Combine(Plugin.PluginInterface.GetPluginConfigDirectory(), LogFileName), $"{DateTime.Now:HH:mm:ss.fff} {line}{Environment.NewLine}");
    }

    private static bool IsWatching() => IsTreasureDungeon() || !LocationTypeExtensions.IsDutyTerritory(Plugin.ClientStateHandler.TerritoryType);

    private static bool IsTreasureDungeon() => DutyCategories.Of(Plugin.ClientStateHandler.TerritoryType) == DutyCategory.TreasureDungeon;

    #endregion
}
