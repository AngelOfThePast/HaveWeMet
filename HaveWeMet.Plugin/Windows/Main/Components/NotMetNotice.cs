using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using HaveWeMet.Data;
using HaveWeMet.Domain;
using HaveWeMet.Extensions;
using HaveWeMet.Models;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows.Main.Components;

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

    public static void Draw(int playerId)
    {
        if (ServiceContext.PlayerDataService.GetPlayer(playerId) is not { } player || TimesSeen.HasMet(player))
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
            ImGui.TextWrapped(Explanation(player));
        }

        PanelText.SectionBreak();
    }

    private static string Explanation(Player player)
    {
        if (!IsNearby(player))
        {
            return NotNearbyText;
        }

        if (ServiceContext.EncounterService.GetCurrentEncounter() is { } current && DutyCategories.IsFieldOpVisit(current.TerritoryTypeId))
        {
            return FieldOpText();
        }

        return ServiceContext.EncounterService.GetCurrentEncounter() is { SavePlayers: false } encounter
            ? string.Format(SettingsOffFormat, SettingsTab(encounter.TerritoryTypeId))
            : NearbyText;
    }

    private static string FieldOpText() => ServiceContext.ConfigService.GetConfig().FieldOps.Tracking switch
    {
        FieldOpTracking.DontTrack => string.Format(SettingsOffFormat, FieldOpsTab),
        FieldOpTracking.Party => FieldOpPartyText,
        FieldOpTracking.Events => FieldOpEventsText,
        _ => NearbyText,
    };

    private static bool IsNearby(Player player) =>
        Plugin.ObjectCollection.GetPlayers().Any(nearby =>
            (player.ContentId != 0 && nearby.ContentId == player.ContentId) ||
            (nearby.Name == player.Name && nearby.HomeWorld == player.WorldId));

    private static string SettingsTab(uint territoryId)
    {
        if (DutyCategories.IsFieldOpVisit(territoryId))
        {
            return FieldOpsTab;
        }

        if (DutyCategories.Of(territoryId) == DutyCategory.PvP)
        {
            return PvpTab;
        }

        return Sheets.Locations.TryGetValue(territoryId, out var location) && location.LocationType == LocationType.Overworld
            ? Language.Overworld
            : DutiesTab;
    }

    #endregion
}
