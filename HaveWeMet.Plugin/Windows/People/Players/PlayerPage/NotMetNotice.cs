using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public static class NotMetNotice
{
    #region Fields

    private const string Title = "You haven't officially met this person yet!";
    private const string SettingsOffFormat = "They're nearby, but your settings don't add players here. Turn on Add Players in Settings > What Counts as Meeting People > {0} to start meeting people like this.";
    private const string NearbyText = "They're nearby, so they'll count as met as soon as Have We Met? sees them here.";
    private const string NotNearbyText = "You added them to Have We Met? in a situation where your settings don't add players. If you think you should have met them, check Settings > What Counts as Meeting People and make sure Add Players is set correctly!";
    private const string FieldOpPartyText = "They're nearby, but your Field Ops setting only adds party members. Party up, or change Add Players in Settings > What Counts as Meeting People > Field Ops to meet people like this.";
    private const string FieldOpEventsText = "They're nearby, but your Field Ops setting only adds players who join a CE, FATE or NM with you. Join one together, or set Add Players to Instance in Settings > What Counts as Meeting People > Field Ops to meet everyone in the zone.";
    private const string DutiesTab = "Duties";
    private const string PvpTab = "PvP";
    private const string FieldOpsTab = "Field Ops";
    private static readonly Vector4 TitleColor = new(0.95f, 0.7f, 0.2f, 1f);

    #endregion

    #region Methods

    public static void Draw(int player_id)
    {
        if (ServiceContext.PlayerDataService.GetPlayer(player_id) is not { } shownPlayer ||
            TimesSeen.HasMet(shownPlayer))
        {
            return;
        }

        using (Plugin.Fonts.Banner.Push())
        {
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0f, (ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize(Title).X) / 2f));
            ImGui.TextColored(TitleColor, Title);
        }

        using (Plugin.Fonts.Heading.Push())
        {
            ImGui.TextWrapped(Explanation(shownPlayer));
        }

        PanelText.SectionBreak();
    }

    private static string Explanation(Player shown_player)
    {
        if (!IsNearby(shown_player))
        {
            return NotNearbyText;
        }

        if (ServiceContext.EncounterService.GetCurrentEncounter() is { } current &&
            DutyCategories.IsFieldOpVisit(current.TerritoryTypeId))
        {
            return ServiceContext.ConfigService.GetConfig().FieldOps.Tracking switch
            {
                FieldOpTracking.DontTrack => string.Format(SettingsOffFormat, FieldOpsTab),
                FieldOpTracking.Party => FieldOpPartyText,
                FieldOpTracking.Events => FieldOpEventsText,
                _ => NearbyText,
            };
        }

        return ServiceContext.EncounterService.GetCurrentEncounter() is { SavePlayers: false } currentEncounter
            ? string.Format(SettingsOffFormat, SettingsTab(currentEncounter.TerritoryTypeId))
            : NearbyText;
    }

    private static bool IsNearby(Player shown_player)
    {
        return Plugin.ObjectCollection.GetPlayers().Any(n =>
            (shown_player.ContentId != 0 &&
             n.ContentId == shown_player.ContentId) ||
            (n.Name == shown_player.Name &&
             n.HomeWorld == shown_player.WorldId));
    }

    private static string SettingsTab(uint territory_id)
    {
        if (DutyCategories.IsFieldOpVisit(territory_id))
        {
            return FieldOpsTab;
        }

        if (DutyCategories.Of(territory_id) == DutyCategory.PvP)
        {
            return PvpTab;
        }

        return Sheets.TerritoryLookup.TryGetValue(territory_id, out var foundTerritory) &&
               foundTerritory.LocationType == LocationType.Overworld
            ? Language.Overworld
            : DutiesTab;
    }

    #endregion
}
