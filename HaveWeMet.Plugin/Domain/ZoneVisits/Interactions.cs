using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace HaveWeMet;

public static class Interactions
{
    #region Fields

    private const int NamesShown = 2;
    private static readonly object LinkLock = new();
    private static readonly HashSet<(ulong, ulong)> LinkedContentIds = [];
    private static readonly Dictionary<ulong, ulong> LastPartners = [];
    private static readonly List<HeldEmote> HeldEmotes = [];
    private static long ClosedAt;

    #endregion

    #region Methods

    public static void Close()
    {
        lock (LinkLock)
        {
            ClosedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            LinkedContentIds.Clear();
            LastPartners.Clear();
            HeldEmotes.Clear();
        }
    }

    public static void Save(EmoteFrame emotes, ulong your_content_id, List<PlayerData> players)
    {
        if (CurrentVisit() is not { } visit)
        {
            return;
        }

        foreach (var emote in emotes.WithYou)
        {
            SafeAction.Run(() => Save(emote, visit, your_content_id), "Failed to save an emote.");
        }

        RememberPartners(emotes, your_content_id);
        var groups = ServiceContext.ConfigService.GetConfig().GroupInteractions;
        if (groups)
        {
            Group(emotes, visit);
        }

        foreach (var emote in emotes.Untargeted)
        {
            SafeAction.Run(() => SaveUntargeted(emote, visit, your_content_id, players), "Failed to save an untargeted emote.");
        }

        if (groups && HasEmotes(emotes))
        {
            SafeAction.Run(() => SaveHeldEmotes(visit, your_content_id), "Failed to save held emotes.");
        }
    }

    private static void Group(EmoteFrame emotes, Encounter visit)
    {
        foreach (var emote in emotes.BetweenOthers)
        {
            SafeAction.Run(() => AddLink(emote, visit), "Failed to group interactions.");
            SafeAction.Run(() => Hold(ToSeenEmote(emote), emote.To.ContentId, visit), "Failed to hold an emote.");
        }

        foreach (var emote in emotes.WithYou)
        {
            SafeAction.Run(() => MergeLinked(emote.Player.ContentId, visit), "Failed to group interactions.");
        }
    }

    private static bool HasEmotes(EmoteFrame emotes)
    {
        return emotes.WithYou.Count > 0 ||
               emotes.BetweenOthers.Count > 0 ||
               emotes.Untargeted.Count > 0;
    }

    private static SeenEmote ToSeenEmote(EmoteBetweenOthers emote)
    {
        return new(emote.From, emote.EmoteId, false, emote.IsMessageHidden, emote.At, new Vector2(emote.From.Position.X, emote.From.Position.Z), emote.MapId);
    }

    private static void Hold(SeenEmote emote, ulong partner_id, Encounter visit)
    {
        if (OpenInteraction(emote.Player.ContentId, visit) == null && OpenInteraction(partner_id, visit) == null)
        {
            return;
        }

        lock (LinkLock)
        {
            HeldEmotes.Add(new HeldEmote(emote, partner_id));
        }
    }

    private static void SaveHeldEmotes(Encounter visit, ulong your_content_id)
    {
        foreach (var held in TakeGroupedEmotes(visit))
        {
            var targetId = held.Emote.IsUntargeted ? null : ServiceContext.PlayerDataService.GetPlayer(held.PartnerId)?.Id;
            Save(held.Emote with { TargetPlayerId = targetId }, visit, your_content_id);
        }
    }

    private static List<HeldEmote> TakeGroupedEmotes(Encounter visit)
    {
        lock (LinkLock)
        {
            var openInteractions = HeldEmotes.SelectMany(h => new[] { h.Emote.Player.ContentId, h.PartnerId })
                                             .Distinct()
                                             .ToDictionary(i => i, i => OpenInteraction(i, visit));
            var grouped = HeldEmotes.Where(h => openInteractions[h.PartnerId] is { } interaction &&
                                                openInteractions[h.Emote.Player.ContentId] == interaction)
                                    .ToList();
            HeldEmotes.RemoveAll(grouped.Contains);
            return grouped;
        }
    }

    public static Dictionary<int, string> NamesByEncounter()
    {
        return RepositoryContext.InteractionRepository.GetPlayerIdsByEncounter().ToDictionary(p => p.Key, p => JoinNames(p.Value));
    }

    public static bool IsOpenWith(Player player)
    {
        return CurrentVisit() is { } visit &&
               IsOpenWith(player, visit);
    }

    private static bool IsOpenWith(Player player, Encounter visit)
    {
        return RepositoryContext.InteractionRepository.FindOpen(visit, OpenSince(visit), player.Id) != null;
    }

    public static bool IsInDuty()
    {
        var currentEncounter = ServiceContext.EncounterService.GetCurrentEncounter();
        if (currentEncounter != null)
        {
            var encounterTerritory = Sheets.TerritoryLookup.GetValueOrDefault(currentEncounter.TerritoryTypeId);
            if (encounterTerritory != null)
            {
                return encounterTerritory.LocationType != LocationType.Overworld &&
                       encounterTerritory.LocationType != LocationType.None &&
                       ServiceContext.ConfigService.GetConfig().SaveAllInteractions;
            }
        }

        return false;
    }

    private static Encounter? CurrentVisit()
    {
        var currentEncounter = ServiceContext.EncounterService.GetCurrentEncounter();
        if (currentEncounter != null)
        {
            if (Sheets.TerritoryLookup.GetValueOrDefault(currentEncounter.TerritoryTypeId)?.LocationType == LocationType.Overworld ||
                IsInDuty())
            {
                return currentEncounter;
            }
        }

        return null;
    }

    private static void Save(SeenEmote emote, Encounter visit, ulong your_content_id)
    {
        var interactingPlayer = ServiceContext.PlayerDataService.GetPlayer(emote.Player.ContentId, emote.Player.Name, emote.Player.HomeWorld) ?? Create(emote);
        if (!IsOpenWith(interactingPlayer, visit) && !WasMetAsPasserby(interactingPlayer, visit))
        {
            interactingPlayer.OverworldSeenCount += 1;
            interactingPlayer.LastSeen = emote.At;
            interactingPlayer.LastTerritoryType = visit.TerritoryTypeId;
            if (interactingPlayer.FirstSeen == 0)
            {
                interactingPlayer.FirstSeen = emote.At;
            }

            ServiceContext.PlayerDataService.UpdatePlayer(interactingPlayer);
        }

        var encounterId = RepositoryContext.InteractionRepository.SaveEmote(visit, your_content_id, OpenSince(visit), interactingPlayer.Id, emote);
        LoginSessions.Changed();
        Plugin.PluginLog.Information($"[Interactions] Saved {(emote.IsUntargeted ? "untargeted " : string.Empty)}emote {emote.EmoteId} {(emote.IsFromYou ? "to" : "from")} player {interactingPlayer.Id} in interaction {encounterId}.");
    }

    private static void RememberPartners(EmoteFrame emotes, ulong your_content_id)
    {
        foreach (var emote in emotes.WithYou)
        {
            var (from, to) = emote.IsFromYou ? (your_content_id, emote.Player.ContentId) : (emote.Player.ContentId, your_content_id);
            RememberPartner(from, to);
        }

        foreach (var emote in emotes.BetweenOthers)
        {
            RememberPartner(emote.From.ContentId, emote.To.ContentId);
        }
    }

    private static void RememberPartner(ulong player_id, ulong partner_id)
    {
        if (player_id == 0 || partner_id == 0)
        {
            return;
        }

        lock (LinkLock)
        {
            LastPartners[player_id] = partner_id;
            LastPartners.TryAdd(partner_id, player_id);
        }
    }

    private static ulong? LastPartnerOf(ulong content_id)
    {
        lock (LinkLock)
        {
            return LastPartners.TryGetValue(content_id, out var partner) ? partner : null;
        }
    }

    private static void SaveUntargeted(UntargetedEmote emote, Encounter visit, ulong your_content_id, List<PlayerData> players)
    {
        if (LastPartnerOf(emote.Player?.ContentId ?? your_content_id) is not { } partnerId)
        {
            return;
        }

        var emotingPlayer = emote.Player ?? players.FirstOrDefault(p => p.ContentId == partnerId &&
                                                                        !p.IsOutOfSight);
        if (emotingPlayer == null)
        {
            return;
        }

        var seen = new SeenEmote(emotingPlayer, emote.EmoteId, emote.Player == null, emote.IsMessageHidden, emote.At, new Vector2(emotingPlayer.Position.X, emotingPlayer.Position.Z), emote.MapId, IsUntargeted: true);
        var isWithYou = emote.Player == null ||
                        partnerId == your_content_id;
        if (!isWithYou && ServiceContext.ConfigService.GetConfig().GroupInteractions)
        {
            Hold(seen, partnerId, visit);
        }
        else if (isWithYou && OpenInteraction(emotingPlayer.ContentId, visit) != null)
        {
            Save(seen, visit, your_content_id);
        }
    }

    private static long OpenSince(Encounter visit)
    {
        return Math.Max(visit.Created, ClosedAt);
    }

    private static void AddLink(EmoteBetweenOthers emote, Encounter visit)
    {
        var (first, second) = (emote.From.ContentId, emote.To.ContentId);
        if (first == 0 || second == 0)
        {
            return;
        }

        lock (LinkLock)
        {
            LinkedContentIds.Add(first < second ? (first, second) : (second, first));
        }

        Merge(first, second, visit);
    }

    private static void MergeLinked(ulong content_id, Encounter visit)
    {
        List<(ulong First, ulong Second)> links;
        lock (LinkLock)
        {
            links = LinkedContentIds.Where(l => l.Item1 == content_id ||
                                                l.Item2 == content_id)
                                    .ToList();
        }

        foreach (var (first, second) in links)
        {
            Merge(first, second, visit);
        }
    }

    private static void Merge(ulong first_content_id, ulong second_content_id, Encounter visit)
    {
        if (OpenInteraction(first_content_id, visit) is not { } first ||
            OpenInteraction(second_content_id, visit) is not { } second ||
            first == second)
        {
            return;
        }

        var (kept, merged) = (Math.Min(first, second), Math.Max(first, second));
        RepositoryContext.InteractionRepository.Merge(kept, merged);
        LoginSessions.Changed();
        Plugin.PluginLog.Information($"[Interactions] Merged interaction {merged} into {kept}.");
    }

    private static int? OpenInteraction(ulong content_id, Encounter visit)
    {
        return ServiceContext.PlayerDataService.GetPlayer(content_id) is { } player
            ? RepositoryContext.InteractionRepository.FindOpen(visit, OpenSince(visit), player.Id)
            : null;
    }

    private static bool WasMetAsPasserby(Player player, Encounter visit)
    {
        return visit.IsZoneVisit &&
               RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(player.Id, visit.Id) != null;
    }

    private static Player Create(SeenEmote emote)
    {
        var newPlayer = new Player
        {
            Key = PlayerKeyBuilder.Build(emote.Player.Name, emote.Player.HomeWorld),
            EntityId = emote.Player.EntityId,
            ContentId = emote.Player.ContentId,
            Name = emote.Player.Name,
            WorldId = emote.Player.HomeWorld,
            Customize = emote.Player.Customize,
            FreeCompany = FreeCompanyMembership.CheckFreeCompany(emote.Player.CompanyTag, false),
            Created = emote.At,
            FirstSeen = emote.At,
            LastSeen = emote.At,
        };

        ServiceContext.PlayerDataService.AddPlayer(newPlayer);
        return newPlayer;
    }

    public static string JoinNames(IEnumerable<int> player_ids)
    {
        var names = player_ids.Select(i => ServiceContext.PlayerCacheService.GetPlayer(i)?.Name)
                              .OfType<string>()
                              .ToList();
        var shown = string.Join(", ", names.Take(NamesShown));
        return names.Count > NamesShown ? $"{shown} +{names.Count - NamesShown}" : shown;
    }

    #endregion

    #region Nested Classes

    private sealed record HeldEmote(SeenEmote Emote, ulong PartnerId);

    #endregion
}
