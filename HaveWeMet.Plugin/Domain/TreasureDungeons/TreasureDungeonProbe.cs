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
    private static readonly Dictionary<ulong, string> SeenObjects = [];
    private static long LastChecked;
    private static string LastPlace = string.Empty;
    private static string LastParty = string.Empty;

    #endregion

    #region Methods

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

    private static bool IsTreasureDungeon()
    {
        return DutyCategories.Of(Plugin.ClientStateHandler.TerritoryType) == DutyCategory.TreasureDungeon;
    }

    private static bool IsWatching()
    {
        return IsTreasureDungeon() ||
               !LocationTypeExtension.IsDutyTerritory(Plugin.ClientStateHandler.TerritoryType);
    }

    private static void OnUpdate(IFramework framework)
    {
        var now = Environment.TickCount64;
        if (now - LastChecked < CheckMilliseconds)
        {
            return;
        }

        LastChecked = now;
        SafeAction.Run(Check, "run the treasure dungeon probe");
    }

    private static void Check()
    {
        var you = Plugin.ObjectTable.LocalPlayer;
        if (you == null ||
            !IsWatching())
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

        CheckObjects(you.Position);
    }

    private static string DescribeDirector()
    {
        var framework = EventFramework.Instance();
        if (framework == null)
        {
            return "no director";
        }

        var director = framework->GetInstanceContentDirector();
        if (director == null)
        {
            return "no director";
        }

        return $"director {director->InstanceContentType}, content {director->ContentDirector.Director.ContentId}, sequence {director->ContentDirector.Director.Sequence}";
    }

    private static void CheckObjects(Vector3 your_position)
    {
        var isInDungeon = IsTreasureDungeon();
        var present = new HashSet<ulong>();
        foreach (var item in Plugin.ObjectTable)
        {
            if (!IsWorthNoting(item, isInDungeon, your_position))
            {
                continue;
            }

            present.Add(item.GameObjectId);
            var state = Describe(item);
            if (SeenObjects.TryGetValue(item.GameObjectId, out var lastState) &&
                lastState == state)
            {
                continue;
            }

            SeenObjects[item.GameObjectId] = state;
            Write($"    {(lastState == null ? "New" : "Changed")} {item.GameObjectId:X}: {state}, {Vector3.Distance(item.Position, your_position):F0}y at {item.Position.X:F1},{item.Position.Y:F1},{item.Position.Z:F1}");
        }

        foreach (var goneId in SeenObjects.Keys.Where(k => !present.Contains(k))
                                               .ToList())
        {
            Write($"    Gone {goneId:X}: {SeenObjects[goneId]}");
            SeenObjects.Remove(goneId);
        }
    }

    private static bool IsWorthNoting(IGameObject item, bool is_in_dungeon, Vector3 your_position)
    {
        if (item.ObjectKind == ObjectKind.Treasure)
        {
            return true;
        }

        if (item.ObjectKind == ObjectKind.EventObj)
        {
            return is_in_dungeon ||
                   Vector3.Distance(item.Position, your_position) < OverworldRange;
        }

        return is_in_dungeon &&
               item.ObjectKind == ObjectKind.BattleNpc;
    }

    private static string Describe(IGameObject item)
    {
        var gameObject = (GameObject*)item.Address;
        return $"{item.ObjectKind} {item.BaseId} \"{item.Name}\", targetable {item.IsTargetable}, dead {item.IsDead}, event state {gameObject->EventState}, draws {gameObject->RenderFlags}";
    }

    private static void OnLogMessage(ILogMessage message)
    {
        SafeAction.Run(() => NoteMessage(message), "note a treasure dungeon message");
    }

    private static void NoteMessage(ILogMessage message)
    {
        if (!IsWatching())
        {
            return;
        }

        var numbers = Enumerable.Range(0, message.ParameterCount)
                                .Select(i => message.TryGetIntParameter(i, out var number) ? $"{i}={number}" : $"{i}=text");
        Write($"Message {message.LogMessageId} ({string.Join(", ", numbers)}): {message.FormatLogMessageForDebugging()}");
    }

    private static void Write(string line)
    {
        File.AppendAllText(Path.Combine(Plugin.PluginInterface.GetPluginConfigDirectory(), LogFileName), $"{DateTime.Now:HH:mm:ss.fff} {line}{Environment.NewLine}");
    }

    #endregion
}
