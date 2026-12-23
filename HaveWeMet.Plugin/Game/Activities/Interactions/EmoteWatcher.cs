using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using FFXIVClientStructs.FFXIV.Client.Game.Character;

namespace HaveWeMet;

public static unsafe class EmoteWatcher
{
    #region Fields

    private const ulong NoTarget = 0xE0000000;

    #endregion

    #region Properties

    private static Dictionary<ulong, CurrentEmote> LastEmotes { get; } = [];

    #endregion

    #region Get

    public static EmoteFrame Read(IPlayerCharacter? you, List<PlayerData> players, VisitFrame? visit)
    {
        var emotes = new EmoteFrame([], [], []);
        var isRecording = visit != null || Interactions.IsInDuty();
        if (you == null || !isRecording || !ServiceContext.ConfigService.GetConfig().SaveEmotes)
        {
            LastEmotes.Clear();
            return emotes;
        }

        var characters = Plugin.ObjectTable.OfType<IPlayerCharacter>()
                                           .ToList();
        foreach (var character in characters)
        {
            var emote = StartedEmote(character);
            if (emote != null)
            {
                AddEmote(emotes, character, emote.Value, you, players);
            }
        }

        var presentIds = characters.Select(c => c.GameObjectId)
                                   .ToHashSet();
        foreach (var goneId in LastEmotes.Keys.Where(i => !presentIds.Contains(i))
                                              .ToList())
        {
            LastEmotes.Remove(goneId);
        }

        return emotes;
    }

    private static void AddEmote(EmoteFrame emotes, IPlayerCharacter character, NewEmote emote, IPlayerCharacter you, List<PlayerData> players)
    {
        var isFromYou = character.GameObjectId == you.GameObjectId;
        var isMessageHidden = !EmoteMessageWatcher.WasShown(character.Name.TextValue, character.HomeWorld.RowId);
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var mapId = Plugin.ClientStateHandler.MapId;
        var from = PlayerWith(character.GameObjectId, players);
        var target = PlayerWith(emote.TargetId, players);
        var isAtItself = emote.TargetId == character.GameObjectId;
        var isWithYou = isFromYou || emote.TargetId == you.GameObjectId;
        var otherPlayer = isFromYou ? target : from;
        if (isWithYou && otherPlayer != null)
        {
            emotes.WithYou.Add(new SeenEmote(otherPlayer, emote.EmoteId, isFromYou, isMessageHidden, now, new Vector2(otherPlayer.Position.X, otherPlayer.Position.Z), mapId));
        }
        else if (!isFromYou && !isAtItself && from != null && target != null)
        {
            emotes.BetweenOthers.Add(new EmoteBetweenOthers(from, target, emote.EmoteId, isMessageHidden, now, mapId));
        }
        else if (IsUntargeted(emote, isAtItself) && (isFromYou || from != null))
        {
            emotes.Untargeted.Add(new UntargetedEmote(isFromYou ? null : from, emote.EmoteId, isMessageHidden, now, mapId));
        }
    }

    private static bool IsUntargeted(NewEmote emote, bool is_at_itself)
    {
        var hasNoTarget = emote.TargetId == 0 || emote.TargetId == NoTarget || is_at_itself;
        return !emote.IsSameEmote && hasNoTarget && EmoteMessageWatcher.HasUntargetedMessage(emote.EmoteId);
    }

    private static PlayerData? PlayerWith(ulong game_object_id, List<PlayerData> players)
    {
        return players.FirstOrDefault(p => p.GameObjectId == game_object_id);
    }

    private static NewEmote? StartedEmote(IPlayerCharacter character)
    {
        var controller = ((Character*)character.Address)->EmoteController;
        var emote = new CurrentEmote(controller.EmoteId, controller.Target);
        var wasPresent = LastEmotes.TryGetValue(character.GameObjectId, out var lastEmote);
        LastEmotes[character.GameObjectId] = emote;
        var isNew = wasPresent && emote.EmoteId != 0 && emote != lastEmote;
        return isNew ? new NewEmote(emote.EmoteId, emote.TargetId, emote.EmoteId == lastEmote.EmoteId) : null;
    }

    #endregion

    #region Nested Classes

    private readonly record struct CurrentEmote(uint EmoteId, ulong TargetId);

    private readonly record struct NewEmote(uint EmoteId, ulong TargetId, bool IsSameEmote);

    #endregion
}

public sealed record SeenEmote(PlayerData Player, uint EmoteId, bool IsFromYou, bool IsMessageHidden, long At, Vector2 Position, uint MapId, bool IsUntargeted = false, int? TargetPlayerId = null);

public sealed record UntargetedEmote(PlayerData? Player, uint EmoteId, bool IsMessageHidden, long At, uint MapId);

public sealed record EmoteBetweenOthers(PlayerData From, PlayerData To, uint EmoteId, bool IsMessageHidden, long At, uint MapId);

public sealed record EmoteFrame(List<SeenEmote> WithYou, List<EmoteBetweenOthers> BetweenOthers, List<UntargetedEmote> Untargeted);
