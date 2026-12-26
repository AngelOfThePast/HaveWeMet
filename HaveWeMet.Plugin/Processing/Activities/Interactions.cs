using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;

namespace HaveWeMet;

public static class Interactions
{
    #region Fields

    private const int NamesShown = 2;

    #endregion

    #region Properties

    private static Lock LinkLock { get; } = new();
    private static HashSet<(ulong First, ulong Second)> LinkedContentIds { get; } = [];
    private static Dictionary<ulong, ulong> LastPartners { get; } = [];
    private static List<HeldEmote> HeldEmotes { get; } = [];
    private static long ClosedAt { get; set; }

    #endregion

    #region Get

    public static Dictionary<int, string> NamesByEncounter()
    {
        return RepositoryContext.InteractionRepository.GetPlayerIdsByEncounter().ToDictionary(p => p.Key, p => JoinNames(p.Value));
    }

    public static string JoinNames(IEnumerable<int> player_ids)
    {
        var names = player_ids.Select(i => ServiceContext.PlayerCacheService.GetPlayer(i)?.Name)
                              .OfType<string>()
                              .ToList();
        var shown = string.Join(", ", names.Take(NamesShown));
        return names.Count > NamesShown ? string.Format(Language.NamesAndMore, shown, names.Count - NamesShown) : shown;
    }

    public static bool IsOpenWith(Player player)
    {
        var visit = CurrentVisit();
        return visit != null && IsOpenWith(player, visit);
    }

    private static bool IsOpenWith(Player player, Encounter visit)
    {
        return RepositoryContext.InteractionRepository.FindOpen(visit, OpenSince(visit), player.Id) != null;
    }

    public static bool IsInDuty()
    {
        var currentEncounter = ServiceContext.EncounterService.CurrentEncounter;
        return currentEncounter != null && IsSavedDuty(currentEncounter);
    }

    #endregion

    #region Add

    public static void Close()
    {
        lock (LinkLock)
        {
            ClosedAt = Clock.Now;
            LinkedContentIds.Clear();
            LastPartners.Clear();
            HeldEmotes.Clear();
        }
    }

    public static void Save(EmoteFrame emotes, ulong your_content_id, List<PlayerData> players)
    {
        var visit = CurrentVisit();
        if (visit == null)
        {
            return;
        }

        foreach (var emote in emotes.WithYou)
        {
            SafeAction.Run(() => Save(emote, visit, your_content_id), "Failed to save an emote.");
        }

        RememberPartners(emotes, your_content_id);
        var isGrouping = ServiceContext.ConfigService.GetConfig().GroupInteractions;
        if (isGrouping)
        {
            Group(emotes, visit);
        }

        foreach (var emote in emotes.Untargeted)
        {
            SafeAction.Run(() => SaveUntargeted(emote, visit, your_content_id, players), "Failed to save an untargeted emote.");
        }

        if (isGrouping && HasEmotes(emotes))
        {
            SafeAction.Run(() => SaveHeldEmotes(visit, your_content_id), "Failed to save held emotes.");
        }
    }

    private static void Save(SeenEmote emote, Encounter visit, ulong your_content_id)
    {
        var interactingPlayer = ServiceContext.PlayerDataService.GetPlayer(emote.Player.ContentId, emote.Player.Name, emote.Player.HomeWorld) ?? Create(emote);
        if (!IsOpenWith(interactingPlayer, visit) && !WasMetAsPasserby(interactingPlayer, visit))
        {
            PlayerDataService.CountPasses(interactingPlayer, 1);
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
        Plugin.PluginLog.Debug($"[Interactions] Saved {(emote.IsUntargeted ? "untargeted " : string.Empty)}emote {emote.EmoteId} {(emote.IsFromYou ? "to" : "from")} player {interactingPlayer.Id} in interaction {encounterId}.");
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
        return emotes.WithYou.Count > 0 || emotes.BetweenOthers.Count > 0 || emotes.Untargeted.Count > 0;
    }

    private static SeenEmote ToSeenEmote(EmoteBetweenOthers emote)
    {
        return new(emote.From, emote.EmoteId, false, emote.IsMessageHidden, emote.At, new Vector2(emote.From.Position.X, emote.From.Position.Z), emote.MapId);
    }

    private static void Hold(SeenEmote emote, ulong partner_id, Encounter visit)
    {
        if (OpenInteraction(emote.Player.ContentId, visit) != null || OpenInteraction(partner_id, visit) != null)
        {
            lock (LinkLock)
            {
                HeldEmotes.Add(new HeldEmote(emote, partner_id));
            }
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
            var grouped = HeldEmotes.Where(h => openInteractions[h.PartnerId] != null && openInteractions[h.PartnerId] == openInteractions[h.Emote.Player.ContentId])
                                    .ToList();
            HeldEmotes.RemoveAll(grouped.Contains);
            return grouped;
        }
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
        if (player_id != 0 && partner_id != 0)
        {
            lock (LinkLock)
            {
                LastPartners[player_id] = partner_id;
                LastPartners.TryAdd(partner_id, player_id);
            }
        }
    }

    private static ulong LastPartnerOf(ulong content_id)
    {
        lock (LinkLock)
        {
            return LastPartners.GetValueOrDefault(content_id);
        }
    }

    private static void SaveUntargeted(UntargetedEmote emote, Encounter visit, ulong your_content_id, List<PlayerData> players)
    {
        var partnerId = LastPartnerOf(emote.Player?.ContentId ?? your_content_id);
        var emotingPlayer = emote.Player ?? players.FirstOrDefault(p => p.ContentId == partnerId && !p.IsOutOfSight);
        if (partnerId == 0 || emotingPlayer == null)
        {
            return;
        }

        var seen = new SeenEmote(emotingPlayer, emote.EmoteId, emote.Player == null, emote.IsMessageHidden, emote.At, new Vector2(emotingPlayer.Position.X, emotingPlayer.Position.Z), emote.MapId, IsUntargeted: true);
        var isWithYou = emote.Player == null || partnerId == your_content_id;
        if (!isWithYou && ServiceContext.ConfigService.GetConfig().GroupInteractions)
        {
            Hold(seen, partnerId, visit);
        }
        else if (isWithYou && OpenInteraction(emotingPlayer.ContentId, visit) != null)
        {
            Save(seen, visit, your_content_id);
        }
    }

    private static void AddLink(EmoteBetweenOthers emote, Encounter visit)
    {
        var first = Math.Min(emote.From.ContentId, emote.To.ContentId);
        var second = Math.Max(emote.From.ContentId, emote.To.ContentId);
        if (first != 0)
        {
            lock (LinkLock)
            {
                LinkedContentIds.Add((first, second));
            }

            Merge(first, second, visit);
        }
    }

    private static void MergeLinked(ulong content_id, Encounter visit)
    {
        List<(ulong First, ulong Second)> links;
        lock (LinkLock)
        {
            links = LinkedContentIds.Where(l => l.First == content_id || l.Second == content_id)
                                    .ToList();
        }

        foreach (var (first, second) in links)
        {
            Merge(first, second, visit);
        }
    }

    private static void Merge(ulong first_content_id, ulong second_content_id, Encounter visit)
    {
        var first = OpenInteraction(first_content_id, visit);
        var second = OpenInteraction(second_content_id, visit);
        if (first != null && second != null && first != second)
        {
            var kept = Math.Min(first.Value, second.Value);
            var merged = Math.Max(first.Value, second.Value);
            RepositoryContext.InteractionRepository.Merge(kept, merged);
            PinnedRuns.Forget();
            EncounterRatings.Forget();
            LoginSessions.Changed();
            Plugin.PluginLog.Debug($"[Interactions] Merged interaction {merged} into {kept}.");
        }
    }

    private static int? OpenInteraction(ulong content_id, Encounter visit)
    {
        var player = ServiceContext.PlayerDataService.GetPlayer(content_id);
        return player == null ? null : RepositoryContext.InteractionRepository.FindOpen(visit, OpenSince(visit), player.Id);
    }

    private static bool WasMetAsPasserby(Player player, Encounter visit)
    {
        return visit.IsZoneVisit && RepositoryContext.PlayerEncounterRepository.GetByPlayerIdAndEncId(player.Id, visit.Id) != null;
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

    #endregion

    #region Helpers

    private static Encounter? CurrentVisit()
    {
        var currentEncounter = ServiceContext.EncounterService.CurrentEncounter;
        if (currentEncounter == null)
        {
            return null;
        }

        var isOverworld = Sheets.TerritoryLookup.GetValueOrDefault(currentEncounter.TerritoryTypeId)?.LocationType == LocationType.Overworld;
        return isOverworld || IsSavedDuty(currentEncounter) ? currentEncounter : null;
    }

    private static bool IsSavedDuty(Encounter encounter)
    {
        var encounterTerritory = Sheets.TerritoryLookup.GetValueOrDefault(encounter.TerritoryTypeId);
        var isDuty = encounterTerritory != null && encounterTerritory.LocationType != LocationType.Overworld && encounterTerritory.LocationType != LocationType.None;
        return isDuty && ServiceContext.ConfigService.GetConfig().SaveAllInteractions;
    }

    private static long OpenSince(Encounter visit) => Math.Max(visit.Created, ClosedAt);

    #endregion

    #region Nested Classes

    private sealed record HeldEmote(SeenEmote Emote, ulong PartnerId);

    #endregion
}
