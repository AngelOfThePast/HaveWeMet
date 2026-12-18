using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using FFXIVClientStructs.FFXIV.Client.Game.Character;

namespace HaveWeMet;

public sealed record SeenEmote(PlayerData Player, uint EmoteId, bool IsFromYou, bool IsMessageHidden, long At, Vector2 Position, uint MapId, bool IsUntargeted = false, int? TargetPlayerId = null);

public sealed record UntargetedEmote(PlayerData? Player, uint EmoteId, bool IsMessageHidden, long At, uint MapId);

public sealed record EmoteBetweenOthers(PlayerData From, PlayerData To, uint EmoteId, bool IsMessageHidden, long At, uint MapId);

public sealed record EmoteFrame(List<SeenEmote> WithYou, List<EmoteBetweenOthers> BetweenOthers, List<UntargetedEmote> Untargeted);

public static unsafe class EmoteWatcher
{
    #region Fields

    private const ulong NoTarget = 0xE0000000;
    private static readonly Dictionary<ulong, CurrentEmote> LastEmotes = [];

    #endregion

    #region Methods

    public static EmoteFrame Read(IPlayerCharacter? you, List<PlayerData> players, VisitFrame? visit)
    {
        if (you == null ||
            (visit == null &&
             !Interactions.IsInDuty()) ||
            !ServiceContext.ConfigService.GetConfig().SaveEmotes)
        {
            LastEmotes.Clear();
            return new EmoteFrame([], [], []);
        }

        var seen = new List<SeenEmote>();
        var betweenOthers = new List<EmoteBetweenOthers>();
        var untargeted = new List<UntargetedEmote>();
        var presentIds = new HashSet<ulong>();
        foreach (var character in Plugin.ObjectCollection.OfType<IPlayerCharacter>())
        {
            presentIds.Add(character.GameObjectId);
            if (StartedEmote(character) is not { } emote)
            {
                continue;
            }

            var isFromYou = character.GameObjectId == you.GameObjectId;
            var isMessageHidden = !EmoteMessages.WasShown(character.Name.TextValue, character.HomeWorld.RowId);
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (OtherPlayer(character, emote, you, players) is { } other)
            {
                seen.Add(new SeenEmote(other, emote.EmoteId, isFromYou, isMessageHidden, now, new Vector2(other.Position.X, other.Position.Z), Plugin.ClientStateHandler.MapId));
            }
            else if (!isFromYou &&
                     emote.TargetId != character.GameObjectId &&
                     PlayerWith(character.GameObjectId, players) is { } from &&
                     PlayerWith(emote.TargetId, players) is { } to)
            {
                betweenOthers.Add(new EmoteBetweenOthers(from, to, emote.EmoteId, isMessageHidden, now, Plugin.ClientStateHandler.MapId));
            }
            else if (!emote.IsSameEmote &&
                     IsUntargeted(character, emote) &&
                     (isFromYou ||
                      PlayerWith(character.GameObjectId, players) != null))
            {
                untargeted.Add(new UntargetedEmote(isFromYou ? null : PlayerWith(character.GameObjectId, players), emote.EmoteId, isMessageHidden, now, Plugin.ClientStateHandler.MapId));
            }
        }

        foreach (var goneId in LastEmotes.Keys.Where(i => !presentIds.Contains(i))
                                              .ToList())
        {
            LastEmotes.Remove(goneId);
        }

        return new EmoteFrame(seen, betweenOthers, untargeted);
    }

    private static bool IsUntargeted(IPlayerCharacter character, NewEmote emote)
    {
        return (emote.TargetId is 0 or NoTarget ||
                emote.TargetId == character.GameObjectId) &&
               EmoteMessages.HasUntargetedMessage(emote.EmoteId);
    }

    private static PlayerData? PlayerWith(ulong game_object_id, List<PlayerData> players)
    {
        return players.FirstOrDefault(p => p.GameObjectId == game_object_id);
    }

    private static NewEmote? StartedEmote(IPlayerCharacter character)
    {
        var controller = ((Character*)character.Address)->EmoteController;
        var emote = new CurrentEmote(controller.EmoteId, controller.Target);
        var wasPresent = LastEmotes.TryGetValue(character.GameObjectId, out var last);
        LastEmotes[character.GameObjectId] = emote;
        return wasPresent &&
               emote.EmoteId != 0 &&
               emote != last ? new NewEmote(emote.EmoteId, emote.TargetId, emote.EmoteId == last.EmoteId) : null;
    }

    private static PlayerData? OtherPlayer(IPlayerCharacter character, NewEmote emote, IPlayerCharacter you, List<PlayerData> players)
    {
        if (character.GameObjectId == you.GameObjectId)
        {
            return players.FirstOrDefault(p => p.GameObjectId == emote.TargetId);
        }

        return emote.TargetId == you.GameObjectId ? players.FirstOrDefault(p => p.GameObjectId == character.GameObjectId) : null;
    }

    #endregion

    #region Nested Classes

    private readonly record struct CurrentEmote(uint EmoteId, ulong TargetId);

    private readonly record struct NewEmote(uint EmoteId, ulong TargetId, bool IsSameEmote);

    #endregion
}
