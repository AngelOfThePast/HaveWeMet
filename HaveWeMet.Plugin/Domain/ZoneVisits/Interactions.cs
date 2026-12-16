using System;
using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;
using HaveWeMet.Windows.Main.Components;

namespace HaveWeMet.Domain;

public static class Interactions
{
    private const int NamesShown = 2;
    private static readonly object LinkLock = new();
    private static readonly HashSet<(ulong, ulong)> LinkedContentIds = [];
    private static long ClosedAt;

    public static void Close()
    {
        lock (LinkLock)
        {
            ClosedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            LinkedContentIds.Clear();
        }
    }

    public static void Save(EmoteFrame emotes)
    {
        if (ServiceContext.EncounterService.GetCurrentEncounter() is not { IsZoneVisit: true, SaveEncounter: true } visit)
            return;

        foreach (var emote in emotes.WithYou)
            SafeAction.Run(() => Save(emote, visit), "Failed to save an emote.");

        if (!ServiceContext.ConfigService.GetConfig().GroupInteractions)
            return;

        foreach (var link in emotes.BetweenOthers)
            SafeAction.Run(() => AddLink(link, visit), "Failed to group interactions.");

        foreach (var emote in emotes.WithYou)
            SafeAction.Run(() => MergeLinked(emote.Player.ContentId, visit), "Failed to group interactions.");
    }

    public static Dictionary<int, string> NamesByEncounter() =>
        RepositoryContext.InteractionRepository.GetPlayerIdsByEncounter().ToDictionary(pair => pair.Key, pair => JoinNames(pair.Value));

    private static void Save(SeenEmote emote, Encounter visit)
    {
        if (ServiceContext.PlayerDataService.GetPlayer(emote.Player.ContentId, emote.Player.Name, emote.Player.HomeWorld) is not { } player)
            return;

        var encounterId = RepositoryContext.InteractionRepository.SaveEmote(visit, OpenSince(visit), player.Id, emote);
        LoginSessions.Changed();
        Plugin.PluginLog.Information($"[Interactions] Saved emote {emote.EmoteId} {(emote.IsFromYou ? "to" : "from")} player {player.Id} in interaction {encounterId}.");
    }

    private static long OpenSince(Encounter visit) => Math.Max(visit.Created, ClosedAt);

    private static void AddLink(EmoteLink link, Encounter visit)
    {
        var (first, second) = (link.First.ContentId, link.Second.ContentId);
        if (first == 0 || second == 0)
            return;

        lock (LinkLock)
            LinkedContentIds.Add(first < second ? (first, second) : (second, first));

        Merge(first, second, visit);
    }

    private static void MergeLinked(ulong contentId, Encounter visit)
    {
        List<(ulong First, ulong Second)> links;
        lock (LinkLock)
            links = LinkedContentIds.Where(link => link.Item1 == contentId || link.Item2 == contentId).ToList();

        foreach (var (first, second) in links)
            Merge(first, second, visit);
    }

    private static void Merge(ulong firstContentId, ulong secondContentId, Encounter visit)
    {
        if (OpenInteraction(firstContentId, visit) is not { } first || OpenInteraction(secondContentId, visit) is not { } second || first == second)
            return;

        var (kept, merged) = (Math.Min(first, second), Math.Max(first, second));
        RepositoryContext.InteractionRepository.Merge(kept, merged);
        LoginSessions.Changed();
        Plugin.PluginLog.Information($"[Interactions] Merged interaction {merged} into {kept}.");
    }

    private static int? OpenInteraction(ulong contentId, Encounter visit) =>
        ServiceContext.PlayerDataService.GetPlayer(contentId) is { } player
            ? RepositoryContext.InteractionRepository.FindOpen(visit, OpenSince(visit), player.Id)
            : null;

    private static string JoinNames(List<int> playerIds)
    {
        var names = playerIds.Select(id => ServiceContext.PlayerCacheService.GetPlayer(id)?.Name).OfType<string>().ToList();
        var shown = string.Join(", ", names.Take(NamesShown));
        return names.Count > NamesShown ? $"{shown} +{names.Count - NamesShown}" : shown;
    }
}
