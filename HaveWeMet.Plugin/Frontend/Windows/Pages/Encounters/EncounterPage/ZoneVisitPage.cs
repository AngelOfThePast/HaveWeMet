using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace HaveWeMet;

public class ZoneVisitPage : EncounterPageBase
{
    #region Fields

    private const string VisitMapId = "###EncounterPageVisitMap";

    #endregion

    #region Properties

    private ZoneVisitMap VisitMap { get; } = new();
    private float MapPickerDrawnWidth { get; set; }
    private string Heading { get; set; } = string.Empty;
    private List<MapDot> VisitDots { get; set; } = [];

    public override bool ListsInteractions => true;

    #endregion

    #region Constructors

    public ZoneVisitPage(IMainPresenter presenter, EncounterPlayers players) : base(presenter, players) { }

    #endregion

    #region Drawing

    public override void DrawHeading() => DefaultTagLabel.AreaHeading(this.OpenedEncounter.TerritoryTypeId, this.Heading);

    private void DrawMap()
    {
        var clickedPlayerId = this.VisitMap.Draw(VisitMapId, this.OpenedEncounter.TerritoryTypeId, this.VisitDots);
        if (clickedPlayerId != null)
        {
            this.Players.OpenPlayer(clickedPlayerId.Value);
        }
    }

    public void DrawMapPicker()
    {
        var pickerWidth = this.MapPickerDrawnWidth > 0 ? this.MapPickerDrawnWidth : ZoneVisitMap.MapPickerWidth * ImGuiHelpers.GlobalScale;
        ImGui.SetCursorPosX(ImGui.GetContentRegionMax().X - pickerWidth);
        this.VisitMap.DrawMapPicker(this.OpenedEncounter.TerritoryTypeId, this.VisitDots);
        this.MapPickerDrawnWidth = ImGui.GetItemRectSize().X;
    }

    #endregion

    #region Loading

    public override void Load(Encounter opened_encounter)
    {
        base.Load(opened_encounter);
        this.Title = ZoneVisitNames.Name(opened_encounter.TerritoryTypeId, opened_encounter.Ward);
        var place = opened_encounter.WorldId == null ? this.Title : $"{this.Title} [{Sheets.GetWorldNameById(opened_encounter.WorldId.Value)}]";
        this.Heading = $"{EncounterFormat.LocalTime(opened_encounter.Created)} · {place}";
        this.VisitDots = LoadVisitDots(opened_encounter.Id);
        this.VisitMap.Reset();
    }

    public override List<TabOption> Tabs()
    {
        var tabs = new List<TabOption> { new(Language.Encounter, this.DrawMap) };
        if (this.Players.Participants.Count > 0)
        {
            tabs.Add(new TabOption(Language.Players, this.DrawPlayers));
        }

        return tabs;
    }

    private static List<MapDot> LoadVisitDots(int encounter_id)
    {
        return PlayerEncounterService.GetPlayerEncountersByEncounter(encounter_id)
                                     .Where(p => p.X != null && p.Z != null)
                                     .Select(ToMapDot)
                                     .ToList();
    }

    private static MapDot ToMapDot(PlayerEncounter player_encounter)
    {
        var playerOnMap = ServiceContext.PlayerDataService.GetPlayer(player_encounter.PlayerId);
        return new MapDot(player_encounter.PlayerId, playerOnMap, playerOnMap?.Name ?? string.Empty, player_encounter.X!.Value, player_encounter.Z!.Value, player_encounter.Created, player_encounter.MapId);
    }

    #endregion
}
