using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public class HuntTrainPage : ZoneMapPageBase
{
    #region Fields

    private const float ConductorNameGap = 20f;
    private const float TrainBillScale = 0.9f;
    private const int PathSamples = 40;

    #endregion

    #region Properties

    private List<HuntTrainMark> RouteMarks { get; set; } = [];
    private List<HuntTeleport> Teleports { get; set; } = [];
    private List<RouteLeg> RouteLegs { get; set; } = [];
    private Dictionary<HuntTrainMark, HuntTeleport> TeleportsFrom { get; set; } = [];
    private Dictionary<uint, List<HuntBills.MapBill>> MapBills { get; set; } = [];
    private bool AllBillsOnMap { get; set; }

    private bool IsTrain => HuntNames.IsTrain(this.OpenedEncounter.HuntLabel);
    protected override string PreviousLabel => Language.PreviousHunt;
    protected override string NextLabel => Language.NextHunt;

    #endregion

    #region Constructors

    public HuntTrainPage(IMainPresenter presenter, EncounterPlayers players) : base(presenter, players) { }

    #endregion

    #region Drawing

    public override void DrawHeading() => HuntTrainLabel.Heading(this.Title);

    protected override void DrawZone(uint territory_id)
    {
        var markPins = this.LabeledMarks()
                           .Where(m => m.Mark.TerritoryId == territory_id)
                           .Select(m => new MapPin(m.Mark.X, m.Mark.Z, HuntMarks.Name(m.Mark.MarkId), HuntTrainLabel.HuntIconId, m.Label, this.TeleportNote(m.Mark)));
        var pins = this.TeleportPins(territory_id)
                       .Concat(this.DeparturePins(territory_id))
                       .Concat(markPins)
                       .ToList();
        var route = this.RouteLegs.Where(l => l.TerritoryId == territory_id)
                                  .ToList();
        this.Map.Draw(MapId, territory_id, [], pins, route, this.MapBills.GetValueOrDefault(territory_id));
    }

    private void DrawTrainTab()
    {
        if (this.DrawConductors())
        {
            PanelText.SectionBreak();
        }

        HuntBills.Draw(BillMarks(this.RouteMarks), TrainBillScale);
        if (this.IsTrain)
        {
            PanelText.SectionBreak();
            using var block = ScrollCanvas.BeginBlock();
            DrawCenteredTable(RouteColumns(), this.RouteMarks);
        }
    }

    private bool DrawConductors()
    {
        var conductors = this.Players.Participants.Where(IsConductor)
                                                  .ToList();
        if (conductors.Count == 0)
        {
            return false;
        }

        var marker = conductors.Count == 1 ? EncounterMarker.Conductor : EncounterMarker.CoConductor;
        var conductorTag = ServiceContext.TagService.GetDefaultTag(TagType.Marker, (uint)marker);
        var gap = ConductorNameGap * ImGuiHelpers.GlobalScale;
        var start = ImGui.GetCursorPosX();
        var pillWidth = conductorTag == null ? 0f : TagPill.Width(conductorTag, PillSize.Large);
        float namesWidth;
        using (Plugin.Fonts.Heading.Push())
        {
            namesWidth = conductors.Sum(c => gap + ConductorNameWidth(c));
        }

        ImGui.SetCursorPosX(start + Math.Max(0f, (ScrollCanvas.VisibleWidth() - start - pillWidth - namesWidth) / 2f));
        var top = ImGui.GetCursorPosY();
        var rowHeight = 0f;
        if (conductorTag != null)
        {
            TagPill.DrawStatic(conductorTag, PillSize.Large);
            rowHeight = ImGui.GetItemRectSize().Y;
        }

        using var font = Plugin.Fonts.Heading.Push();
        rowHeight = Math.Max(rowHeight, ImGui.GetTextLineHeight());
        for (var index = 0; index < conductors.Count; index++)
        {
            if (conductorTag != null || index > 0)
            {
                ImGui.SameLine(0f, gap);
            }

            ImGui.SetCursorPosY(top);
            this.DrawConductor(conductors[index], rowHeight);
        }

        return true;
    }

    private void DrawConductor(Participant conductor, float row_height)
    {
        using (ImRaii.Group())
        {
            var color = conductor.Player?.PlayerListNameColor ?? ImGui.GetStyle().Colors[(int)ImGuiCol.Text];
            if (conductor.Player != null && ListIconStrip.Draw(conductor.Player.ListIcons, color, row_height, ImGui.GetTextLineHeight()))
            {
                ImGui.SameLine();
            }

            var min = ImGui.GetCursorScreenPos();
            ImGui.GetWindowDrawList().AddText(min + new Vector2(0f, TextCentering.TopForCentredCapitals(row_height)), ImGui.GetColorU32(color), conductor.Name);
            ImGui.Dummy(new Vector2(ImGui.CalcTextSize(conductor.Name).X, row_height));
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            if (ImGui.IsItemClicked())
            {
                this.Players.OpenPlayer(conductor.PlayerId);
            }
        }
    }

    private static List<RowTable.RowColumn<HuntTrainMark>> RouteColumns()
    {
        return
        [
            RowTable.TextColumn<HuntTrainMark>(Language.Date, m => EncounterFormat.LocalTime(m.Ended)),
            new(Language.Hunt, HuntTrainLabel.MarkWidth, HuntTrainLabel.MarkPill),
            RowTable.TextColumn<HuntTrainMark>(Language.Location, HuntTrainPlaces.Zone),
            RowTable.TextColumn<HuntTrainMark>(Language.Coordinates, HuntTrainPlaces.Coordinates),
        ];
    }

    protected override void DrawCounts()
    {
        if (this.IsTrain)
        {
            PanelText.LabelValue(Language.Marks, this.RouteMarks.Count.ToString(CultureInfo.CurrentCulture));
        }

        DrawCountIfAny(Language.Teleports, this.Teleports.Count(t => !t.ByGate));
    }

    #endregion

    #region Layout

    private static float ConductorNameWidth(Participant conductor)
    {
        var iconsWidth = conductor.Player == null ? 0f : ListIconStrip.Width(conductor.Player.ListIcons.Count, ImGui.GetTextLineHeight());
        var iconsGap = iconsWidth > 0f ? ImGui.GetStyle().ItemSpacing.X : 0f;
        return iconsWidth + iconsGap + ImGui.CalcTextSize(conductor.Name).X;
    }

    private void PlaceBills()
    {
        this.MapBills = [];
        var billCount = 0;
        foreach (var territoryId in this.Zones)
        {
            var zoneMarks = this.RouteMarks.Where(m => m.TerritoryId == territoryId)
                                           .ToList();
            var bills = BillMarks(zoneMarks);
            var markers = OnMap(territoryId, zoneMarks.Select(m => new Vector2(m.X, m.Z)));
            var aetherytes = OnMap(territoryId, this.Teleports.Where(t => t.TerritoryId == territoryId)
                                                              .Select(t => new Vector2(t.X, t.Z)));
            var notes = OnMap(territoryId, zoneMarks.Where(this.TeleportsFrom.ContainsKey)
                                                    .Select(m => new Vector2(m.X, m.Z))).SelectMany(ZoneVisitMap.NoteSpots);
            billCount += bills.Count;
            this.MapBills[territoryId] = HuntBills.PlaceOnMap(bills, markers, aetherytes, [.. OnMap(territoryId, this.PathPoints(territoryId)), .. notes]);
        }

        this.AllBillsOnMap = this.MapBills.Values.Sum(b => b.Count) == billCount;
    }

    private static List<Vector2> OnMap(uint territory_id, IEnumerable<Vector2> spots)
    {
        return spots.Select(s => ZoneVisitMap.MapShareOf(territory_id, s.X, s.Y))
                    .OfType<Vector2>()
                    .ToList();
    }

    private IEnumerable<Vector2> PathPoints(uint territory_id)
    {
        return this.RouteLegs.Where(l => l.TerritoryId == territory_id)
                             .SelectMany(l => l.Points.Zip(l.Points.Skip(1)))
                             .SelectMany(l => Enumerable.Range(0, PathSamples + 1)
                                                        .Select(s => Vector2.Lerp(l.First, l.Second, s / (float)PathSamples)));
    }

    #endregion

    #region Actions

    protected override void FocusOnZone(uint territory_id)
    {
        if (this.RouteMarks.All(m => m.TerritoryId != territory_id))
        {
            this.Map.FocusOn(territory_id, this.RouteLegs.Where(l => l.TerritoryId == territory_id)
                                                         .SelectMany(l => l.Points)
                                                         .ToList());
        }
    }

    #endregion

    #region Loading

    public override void Load(Encounter opened_encounter)
    {
        base.Load(opened_encounter);
        this.Title = opened_encounter.HuntLabel ?? HuntTrainLabel.Name;
        this.RouteMarks = RepositoryContext.HuntTrainRepository.GetMarks(opened_encounter.Id);
        this.Teleports = RepositoryContext.HuntTrainRepository.GetTeleports(opened_encounter.Id);
        this.RouteLegs = this.IsTrain ? HuntRoute.Legs(this.RouteMarks, this.Teleports) : [];
        this.TeleportsFrom = this.IsTrain ? HuntRoute.TeleportsFrom(this.RouteMarks, this.Teleports) : [];
        this.Zones = HuntRoute.Zones(this.RouteMarks, this.Teleports, this.RouteLegs)
                              .Where(ZoneVisitMap.CanDraw)
                              .ToList();
        this.ShowFirstZone();
        this.PlaceBills();
    }

    public override List<TabOption> Tabs()
    {
        var tabs = base.Tabs();
        if (this.IsTrain || !this.AllBillsOnMap)
        {
            tabs.Add(new TabOption(this.IsTrain ? Language.Train : Language.SRank, this.DrawTrainTab));
        }

        tabs.Add(new TabOption(Language.Hunters, this.DrawMainTab));
        return tabs;
    }

    public override string PlayersHeading(int player_count) => PanelLabels.Hunters(player_count);

    private IEnumerable<(HuntTrainMark Mark, string? Label)> LabeledMarks()
    {
        if (this.IsTrain)
        {
            return this.NumberedRoute();
        }

        var minions = this.RouteMarks.Where(IsMinion)
                                     .ToList();
        return this.RouteMarks.Where(m => !IsMinion(m))
                              .Select(m => (m, HuntMarks.RankOf(m.MarkId)?.ToString()))
                              .Concat(minions.Count > 1 ? Numbered(minions) : minions.Select(m => (m, (string?)null)));
    }

    private IEnumerable<(HuntTrainMark Mark, string? Label)> NumberedRoute()
    {
        var numbered = Numbered(this.RouteMarks).ToList();
        if (numbered.Count > 1)
        {
            numbered[0] = (numbered[0].Mark, Language.Start);
            numbered[^1] = (numbered[^1].Mark, Language.Finish);
        }

        return numbered;
    }

    private static IEnumerable<(HuntTrainMark Mark, string? Label)> Numbered(IEnumerable<HuntTrainMark> marks)
    {
        return marks.Select((m, i) => (m, (string?)(i + 1).ToString(CultureInfo.CurrentCulture)));
    }

    private static List<HuntTrainMark> BillMarks(IEnumerable<HuntTrainMark> marks)
    {
        return marks.DistinctBy(m => (HuntMarks.NameId(m.MarkId), IsMinion(m) ? (HuntTrainMark?)null : m))
                    .ToList();
    }

    private static bool IsMinion(HuntTrainMark mark) => HuntMarks.RankOf(mark.MarkId) == HuntRank.Minion;

    private static bool IsConductor(Participant participant)
    {
        return participant.MarkerIds.Contains((uint)EncounterMarker.Conductor) || participant.MarkerIds.Contains((uint)EncounterMarker.CoConductor);
    }

    private IEnumerable<MapPin> TeleportPins(uint territory_id)
    {
        return this.Teleports.Where(t => t.TerritoryId == territory_id)
                             .GroupBy(t => (t.ByGate, Name: ArrivalName(t)))
                             .Select(g => ArrivalPin(g.Key.ByGate, g.Key.Name, g.ToList()));
    }

    private static MapPin ArrivalPin(bool by_gate, string place_name, List<HuntTeleport> arrivals)
    {
        var arrivalText = string.Format(by_gate ? Language.CameThrough : Language.TeleportedTo, place_name);
        var landingTimes = string.Join('\n', arrivals.Select(a => EncounterFormat.LocalTime(a.Landed)));
        return new MapPin(arrivals[0].X, arrivals[0].Z, $"{arrivalText}\n{landingTimes}", by_gate ? Aetherytes.GateIconId : Aetherytes.IconId);
    }

    private static string ArrivalName(HuntTeleport arrival)
    {
        return arrival.ByGate
            ? Aetherytes.NearestGateName(arrival.TerritoryId, arrival.X, arrival.Z)
            : Aetherytes.NearestName(arrival.TerritoryId, arrival.X, arrival.Z);
    }

    private IEnumerable<MapPin> DeparturePins(uint territory_id)
    {
        return this.RouteLegs.Where(l => l.TerritoryId == territory_id && l.LeavesFor != null)
                             .Select(l => new MapPin(l.To.X, l.To.Y, DepartureLabel(l), Aetherytes.GateIconId));
    }

    private static string DepartureLabel(RouteLeg leg)
    {
        return leg.LeavesFor == leg.TerritoryId ? Language.EnteredGate : string.Format(Language.LeftFor, ZoneName(leg.LeavesFor!.Value));
    }

    private PinNote? TeleportNote(HuntTrainMark mark)
    {
        if (!this.TeleportsFrom.TryGetValue(mark, out var teleport))
        {
            return null;
        }

        var aetheryteName = Aetherytes.NearestName(teleport.TerritoryId, teleport.X, teleport.Z);
        return new PinNote(Aetherytes.TeleportIconId, aetheryteName, $"{string.Format(Language.TeleportedTo, aetheryteName)}\n{ZoneName(teleport.TerritoryId)}\n{EncounterFormat.LocalTime(teleport.Landed)}");
    }

    #endregion
}
