using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public class LocalPlayerService
{
    #region Methods

    public static void AddOrUpdateLocalPlayer(LocalPlayerData? local_player)
    {
        Plugin.PluginLog.Verbose($"AddOrUpdateLocalPlayer: {local_player?.ContentId}");
        if (local_player == null)
        {
            Plugin.PluginLog.Warning("AddOrUpdateLocalPlayer: localPlayer is null");
            return;
        }

        var existingPlayer = RepositoryContext.LocalPlayerRepository.GetLocalPlayer(local_player.ContentId);
        if (existingPlayer != null)
        {
            Plugin.PluginLog.Verbose($"UpdateLocalPlayer: {local_player.ContentId}");
            existingPlayer.Name = local_player.Name;
            existingPlayer.WorldId = local_player.HomeWorld;
            existingPlayer.Key = PlayerKeyBuilder.Build(local_player.Name, local_player.HomeWorld);
            existingPlayer.Customize = local_player.Customize;
            RepositoryContext.LocalPlayerRepository.UpdateLocalPlayer(existingPlayer);
        }
        else
        {
            Plugin.PluginLog.Verbose($"CreateLocalPlayer: {local_player.ContentId}");
            RepositoryContext.LocalPlayerRepository.CreateLocalPlayer(new LocalPlayer
            {
                ContentId = local_player.ContentId,
                Name = local_player.Name,
                WorldId = local_player.HomeWorld,
                Key = PlayerKeyBuilder.Build(local_player.Name, local_player.HomeWorld),
                Customize = local_player.Customize
            });
        }

        EnsureCharacterPlayer(local_player.ContentId, local_player.Name, local_player.HomeWorld);
    }

    public static void EnsureYourCharacterPlayers()
    {
        foreach (var character in GetLocalPlayers())
        {
            EnsureCharacterPlayer(character.ContentId, character.Name, character.WorldId);
        }
    }

    private static void EnsureCharacterPlayer(ulong content_id, string name, uint world_id)
    {
        ServiceContext.PlayerCacheService.MarkAsYourCharacter(content_id);
        if (ServiceContext.PlayerDataService.GetPlayer(content_id) == null)
        {
            PlayerProcessService.CreateNewPlayer(name, world_id, content_id, false);
        }
    }

    public static void DeleteYourCharacter(Player character)
    {
        DeleteCharacterEncounters(character.ContentId);
        DeleteLocalPlayerRecord(character.ContentId);
        ServiceContext.PlayerDataService.DeletePlayer(character.Id);
    }

    private static void DeleteCharacterEncounters(ulong content_id)
    {
        var currentEncounterId = ServiceContext.EncounterService.CurrentEncounter?.Id;
        var encounterIds = EncounterService.GetEncountersForCharacter(content_id)
            .Select(encounter => encounter.Id)
            .Where(id => id != currentEncounterId)
            .ToList();
        if (encounterIds.Count > 0)
        {
            PlayerEncounterService.DeleteEncountersForEveryone(encounterIds);
        }
    }

    private static void DeleteLocalPlayerRecord(ulong content_id)
    {
        if (GetLocalPlayer(content_id) is { } localPlayer)
        {
            RepositoryContext.LocalPlayerRepository.DeleteLocalPlayer(localPlayer.Id);
        }
    }

    public static string CharacterDisplayName(ulong content_id)
    {
        var characters = GetLocalPlayers();
        var character = characters.FirstOrDefault(localPlayer => localPlayer.ContentId == content_id);
        if (character == null)
        {
            return string.Empty;
        }

        var sharesName = characters.Any(other => other.ContentId != content_id && other.Name == character.Name);
        return sharesName ? $"{character.Name} ({Sheets.GetWorldNameById(character.WorldId)})" : character.Name;
    }

    public static LocalPlayer? GetLocalPlayer(ulong content_id)
    {
        return RepositoryContext.LocalPlayerRepository.GetLocalPlayer(content_id);
    }

    public static string GetLocalPlayerFullName(ulong content_id)
    {
        var localPlayer = RepositoryContext.LocalPlayerRepository.GetLocalPlayer(content_id);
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

    public static void DeleteLocalPlayer(LocalPlayer local_player)
    {
        Plugin.PluginLog.Verbose($"DeleteLocalPlayer: {local_player.Id}");
        RepositoryContext.LocalPlayerRepository.DeleteLocalPlayer(local_player.Id);
        SocialListService.DeleteSocialLists(local_player.ContentId);
    }

    #endregion
}
