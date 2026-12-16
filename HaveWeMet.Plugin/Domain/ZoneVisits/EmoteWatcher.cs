using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using HaveWeMet.Data;

namespace HaveWeMet.Domain;

public sealed record SeenEmote(PlayerData Player, uint EmoteId, bool IsFromYou, bool IsMessageHidden, long At, Vector2 Position, uint MapId);

public sealed record EmoteLink(PlayerData First, PlayerData Second);

public sealed record EmoteFrame(List<SeenEmote> WithYou, List<EmoteLink> BetweenOthers);

public static unsafe class EmoteWatcher
{
    private static readonly Dictionary<ulong, CurrentEmote> LastEmotes = [];

    private readonly record struct CurrentEmote(uint EmoteId, ulong TargetId);

    public static EmoteFrame Read(IPlayerCharacter? you, List<PlayerData> players, VisitFrame? visit)
    {
        if (you == null || visit == null || !ServiceContext.ConfigService.GetConfig().SaveEmotes)
        {
            LastEmotes.Clear();
            return new EmoteFrame([], []);
        }

        var seen = new List<SeenEmote>();
        var links = new List<EmoteLink>();
        var presentIds = new HashSet<ulong>();
        foreach (var character in Plugin.ObjectCollection.OfType<IPlayerCharacter>())
        {
            presentIds.Add(character.GameObjectId);
            if (StartedEmote(character) is not { } emote)
                continue;

            if (OtherPlayer(character, emote, you, players) is { } other)
                seen.Add(new SeenEmote(other, emote.EmoteId, character.GameObjectId == you.GameObjectId, !EmoteMessages.WasShown(character.Name.TextValue, character.HomeWorld.RowId), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), new Vector2(other.Position.X, other.Position.Z), Plugin.ClientStateHandler.MapId));
            else if (LinkBetween(character.GameObjectId, emote.TargetId, players) is { } link)
                links.Add(link);
        }

        foreach (var goneId in LastEmotes.Keys.Where(id => !presentIds.Contains(id)).ToList())
            LastEmotes.Remove(goneId);

        return new EmoteFrame(seen, links);
    }

    private static EmoteLink? LinkBetween(ulong firstId, ulong secondId, List<PlayerData> players) =>
        firstId != secondId && players.FirstOrDefault(player => player.GameObjectId == firstId) is { } first && players.FirstOrDefault(player => player.GameObjectId == secondId) is { } second
            ? new EmoteLink(first, second)
            : null;

    private static CurrentEmote? StartedEmote(IPlayerCharacter character)
    {
        var controller = ((Character*)character.Address)->EmoteController;
        var emote = new CurrentEmote(controller.EmoteId, controller.Target);
        var wasPresent = LastEmotes.TryGetValue(character.GameObjectId, out var last);
        LastEmotes[character.GameObjectId] = emote;
        return wasPresent && emote.EmoteId != 0 && emote != last ? emote : null;
    }

    private static PlayerData? OtherPlayer(IPlayerCharacter character, CurrentEmote emote, IPlayerCharacter you, List<PlayerData> players)
    {
        if (character.GameObjectId == you.GameObjectId)
            return players.FirstOrDefault(player => player.GameObjectId == emote.TargetId);

        return emote.TargetId == you.GameObjectId ? players.FirstOrDefault(player => player.GameObjectId == character.GameObjectId) : null;
    }
}
