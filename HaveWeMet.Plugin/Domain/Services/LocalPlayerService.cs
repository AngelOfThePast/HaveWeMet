using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Data;
using HaveWeMet.Domain.Common;
using HaveWeMet.Extensions;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public class LocalPlayerService
{
    #region Methods

    public static void AddOrUpdateLocalPlayer(LocalPlayerData? localPlayer)
    {
        Plugin.PluginLog.Verbose($"AddOrUpdateLocalPlayer: {localPlayer?.ContentId}");
        if (localPlayer == null)
        {
            Plugin.PluginLog.Warning("AddOrUpdateLocalPlayer: localPlayer is null");
            return;
        }

        var existingPlayer = RepositoryContext.LocalPlayerRepository.GetLocalPlayer(localPlayer.ContentId);
        if (existingPlayer != null)
        {
            Plugin.PluginLog.Verbose($"UpdateLocalPlayer: {localPlayer.ContentId}");
            existingPlayer.Name = localPlayer.Name;
            existingPlayer.WorldId = localPlayer.HomeWorld;
            existingPlayer.Key = PlayerKeyBuilder.Build(localPlayer.Name, localPlayer.HomeWorld);
            existingPlayer.Customize = localPlayer.Customize;
            RepositoryContext.LocalPlayerRepository.UpdateLocalPlayer(existingPlayer);
        }
        else
        {
            Plugin.PluginLog.Verbose($"CreateLocalPlayer: {localPlayer.ContentId}");
            RepositoryContext.LocalPlayerRepository.CreateLocalPlayer(new LocalPlayer
            {
                ContentId = localPlayer.ContentId,
                Name = localPlayer.Name,
                WorldId = localPlayer.HomeWorld,
                Key = PlayerKeyBuilder.Build(localPlayer.Name, localPlayer.HomeWorld),
                Customize = localPlayer.Customize
            });
        }

        EnsureCharacterPlayer(localPlayer.ContentId, localPlayer.Name, localPlayer.HomeWorld);
    }

    public static void EnsureYourCharacterPlayers()
    {
        foreach (var character in GetLocalPlayers())
        {
            EnsureCharacterPlayer(character.ContentId, character.Name, character.WorldId);
        }
    }

    private static void EnsureCharacterPlayer(ulong contentId, string name, uint worldId)
    {
        ServiceContext.PlayerCacheService.MarkAsYourCharacter(contentId);
        if (ServiceContext.PlayerDataService.GetPlayer(contentId) == null)
        {
            PlayerProcessService.CreateNewPlayer(name, worldId, contentId, false);
        }
    }

    public static void DeleteYourCharacter(Player character)
    {
        DeleteCharacterEncounters(character.ContentId);
        DeleteLocalPlayerRecord(character.ContentId);
        ServiceContext.PlayerDataService.DeletePlayer(character.Id);
    }

    private static void DeleteCharacterEncounters(ulong contentId)
    {
        var currentEncounterId = ServiceContext.EncounterService.CurrentEncounter?.Id;
        var encounterIds = EncounterService.GetEncountersForCharacter(contentId)
            .Select(encounter => encounter.Id)
            .Where(id => id != currentEncounterId)
            .ToList();
        if (encounterIds.Count > 0)
        {
            PlayerEncounterService.DeleteEncountersForEveryone(encounterIds);
        }
    }

    private static void DeleteLocalPlayerRecord(ulong contentId)
    {
        if (GetLocalPlayer(contentId) is { } localPlayer)
        {
            RepositoryContext.LocalPlayerRepository.DeleteLocalPlayer(localPlayer.Id);
        }
    }

    public static string CharacterDisplayName(ulong contentId)
    {
        var characters = GetLocalPlayers();
        var character = characters.FirstOrDefault(localPlayer => localPlayer.ContentId == contentId);
        if (character == null)
        {
            return string.Empty;
        }

        var sharesName = characters.Any(other => other.ContentId != contentId && other.Name == character.Name);
        return sharesName ? $"{character.Name} ({Sheets.GetWorldNameById(character.WorldId)})" : character.Name;
    }

    public static LocalPlayer? GetLocalPlayer(ulong contentId)
    {
        return RepositoryContext.LocalPlayerRepository.GetLocalPlayer(contentId);
    }

    public static string GetLocalPlayerFullName(ulong contentId)
    {
        var localPlayer = RepositoryContext.LocalPlayerRepository.GetLocalPlayer(contentId);
        var worldName = Sheets.GetWorldNameById(localPlayer?.WorldId ?? 0);
        return $"{localPlayer?.Name}@{worldName}";
    }

    public static List<LocalPlayer> GetLocalPlayers()
    {
        return RepositoryContext.LocalPlayerRepository.GetAllLocalPlayers();
    }

    public static List<string> GetLocalPlayerNames()
    {
        var names = new List<string>();
        foreach (var localPlayer in GetLocalPlayers())
        {
            var worldName = Sheets.GetWorldNameById(localPlayer.WorldId);
            names.Add($"{localPlayer.Name}@{worldName}");
        }

        return names;
    }

    public static uint GetLocalPlayerDataCenter()
    {
        var localPlayer = Plugin.ClientStateHandler.GetLocalPlayer();
        return localPlayer == null ? 0 : Sheets.Worlds[localPlayer.HomeWorld].DataCenterId;
    }

    public static void DeleteLocalPlayer(LocalPlayer localPlayer)
    {
        Plugin.PluginLog.Verbose($"DeleteLocalPlayer: {localPlayer.Id}");
        RepositoryContext.LocalPlayerRepository.DeleteLocalPlayer(localPlayer.Id);
        SocialListService.DeleteSocialLists(localPlayer.ContentId);
    }

    #endregion
}
