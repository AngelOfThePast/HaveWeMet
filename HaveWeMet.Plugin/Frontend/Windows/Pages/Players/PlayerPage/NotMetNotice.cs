using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public static class NotMetNotice
{
    #region Properties

    private static Vector4 TitleColor { get; } = new(0.95f, 0.7f, 0.2f, 1f);

    #endregion

    #region Drawing

    public static void Draw(int player_id)
    {
        var shownPlayer = ServiceContext.PlayerDataService.GetPlayer(player_id);
        if (shownPlayer != null && !TimesSeen.HasMet(shownPlayer))
        {
            using (Plugin.Fonts.Banner.Push())
            {
                ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0f, (ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize(Language.NotMetTitle).X) / 2f));
                ImGui.TextColored(TitleColor, Language.NotMetTitle);
            }

            using (Plugin.Fonts.Heading.Push())
            {
                ImGui.TextWrapped(Explanation(shownPlayer));
            }

            PanelText.SectionBreak();
        }
    }

    #endregion

    #region Loading

    private static string Explanation(Player shown_player)
    {
        if (!IsNearby(shown_player))
        {
            return Language.NotMetNotNearby;
        }

        var currentEncounter = ServiceContext.EncounterService.CurrentEncounter;
        if (currentEncounter != null && DutyCategories.IsFieldOpVisit(currentEncounter.TerritoryTypeId))
        {
            return ServiceContext.ConfigService.GetConfig().FieldOps.Tracking switch
            {
                FieldOpTracking.DontTrack => string.Format(Language.NotMetSettingsOff, Language.FieldOps),
                FieldOpTracking.Party => Language.NotMetFieldOpParty,
                FieldOpTracking.Events => Language.NotMetFieldOpEvents,
                _ => Language.NotMetNearby,
            };
        }

        return currentEncounter != null && !currentEncounter.SavePlayers
            ? string.Format(Language.NotMetSettingsOff, SettingsTab(currentEncounter.TerritoryTypeId))
            : Language.NotMetNearby;
    }

    private static string SettingsTab(uint territory_id)
    {
        if (DutyCategories.Of(territory_id) == DutyCategory.PvP)
        {
            return Language.Pvp;
        }

        return Sheets.TerritoryLookup.TryGetValue(territory_id, out var foundTerritory) &&
               foundTerritory.LocationType == LocationType.Overworld
            ? Language.Overworld
            : Language.Duties;
    }

    private static bool IsNearby(Player shown_player)
    {
        return Plugin.ObjectTable.GetPlayers()
                                      .Any(p => (shown_player.ContentId != 0 &&
                                                 p.ContentId == shown_player.ContentId) ||
                                                (p.Name == shown_player.Name &&
                                                 p.HomeWorld == shown_player.WorldId));
    }

    #endregion
}
