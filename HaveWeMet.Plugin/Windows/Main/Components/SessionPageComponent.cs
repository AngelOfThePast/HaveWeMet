using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public class SessionPageComponent
{
    #region Fields

    private const string NotFoundLabel = "This session no longer exists.";
    private const string OpenLabel = "Open";
    private const string DeleteVisitLabel = "Delete this visit";
    private const string DeleteZoneLabel = "Delete these visits";
    private const string DeleteRowQuestion = "Delete this from the session? It is deleted for everyone who was in it.";
    private const string DeleteZoneQuestion = "Delete every visit to this area in this session? They are deleted for everyone who was in them.";
    private readonly ConfirmPrompt DeletePrompt = new("##SessionPageDeletePrompt");
    private const string CurrentSessionDescription = "The session you are playing right now.";
    private const string PastSessionDescription = "A past login session.";
    private const string PeopleLabel = "People met";
    private const string NewPeopleLabel = "New people";
    private const string HuntTrainsLabel = "Hunt trains";
    private const string SRanksLabel = "S ranks";
    private const string SsRanksLabel = "SS ranks";
    private const string DutiesLabel = "Duties";
    private const string CharacterLabel = "Character";
    private const string TimeHeading = "Time";
    private const string AreaHeading = "Area";
    private const string PeopleHeading = "People";
    private const string NewPeopleHeading = "New people";
    private const string VisitsHeading = "Visits";
    private const string ServerFormat = "Server: {0}";
    private const string ServerDescription = "The server you were on.";
    private const string ViewComboKey = "SessionPageView";
    private const string PeopleListId = "SessionPeople";
    private const string AreasTabLabel = "Areas";
    private const string PlayersTabLabel = "Players";
    private const float ViewComboWidth = 220f;
    private const float ColumnGap = 24f;
    private static readonly string[] ViewLabels = ["Timeline newest first", "Timeline oldest first", "By zone"];
    private static readonly Vector4 CurrentSessionColor = new(0.45f, 0.75f, 0.2f, 1f);
    private static readonly Vector4 PastSessionColor = new(0.7f, 0.22f, 0.2f, 1f);
    private static readonly PillStyle ServerStyle = new(new Vector4(0.05f, 0.05f, 0.05f, 1f), new Vector4(1f, 1f, 1f, 1f));
    private readonly IMainPresenter Presenter;
    private readonly ScrollCanvas Canvas = new("###SessionPageContent");
    private LoginSession? Session;
    private Dictionary<int, HashSet<int>> PeopleByEntry = [];
    private Dictionary<int, int> NewPeopleByEntry = [];
    private List<Participant> People = [];
    private List<ZoneSummary> Zones = [];
    private int NewPeople;
    private int HuntTrainCount;
    private int SRankCount;
    private int SsRankCount;

    #endregion

    #region Properties

    public PillTabs Tabs { get; } = new("SessionPageTabs");

    public long OpenedSessionStarted => this.Session?.Started ?? 0;

    private static SessionView View => ServiceContext.ConfigService.GetConfig().SessionView;

    #endregion

    #region Constructors

    public SessionPageComponent(IMainPresenter presenter)
    {
        this.Presenter = presenter;
    }

    #endregion

    #region Methods

    public void Open(long started)
    {
        if (this.Session?.Started != started)
        {
            this.Tabs.Select(0);
        }

        this.Session = LoginSessions.Load().FirstOrDefault(s => s.Started == started);
        var meetings = this.Session?.Entries.ToDictionary(e => e.Id, e => PlayerEncounterService.GetPlayerEncountersByEncounter(e.Id)) ?? [];
        this.PeopleByEntry = meetings.ToDictionary(p => p.Key, p => p.Value.Select(m => m.PlayerId)
                                                                           .ToHashSet());
        this.People = ParticipantList.Sort(meetings.Values.SelectMany(l => l)
                                                          .GroupBy(m => m.PlayerId)
                                                          .Select(ToParticipant));
        this.NewPeopleByEntry = this.Session?.Entries.ToDictionary(e => e.Id, e => FirstMetDuring(this.PeopleIn(e), e.Created, e.Ended)) ?? [];
        this.NewPeople = this.Session == null ? 0 : FirstMetDuring(this.People.Select(p => p.PlayerId), this.Session.Started, this.Session.Ended);
        this.Zones = this.Session == null ? [] : this.SummarizeZones(this.Session);
        this.CountHunts();
    }

    private void CountHunts()
    {
        var hunts = this.Session?.Entries.Where(e => e.IsHuntTrain)
                                         .ToList() ?? [];
        this.HuntTrainCount = hunts.Count(e => HuntNames.IsTrain(e.Name));
        var sRankRanks = hunts.Where(e => !HuntNames.IsTrain(e.Name))
                              .SelectMany(e => RepositoryContext.HuntTrainRepository.GetMarks(e.Id))
                              .Select(m => HuntMarks.RankOf(m.MarkId))
                              .ToList();
        this.SRankCount = sRankRanks.Count(r => r == HuntRank.S);
        this.SsRankCount = sRankRanks.Count(r => r == HuntRank.SS);
    }

    public void Close()
    {
        this.Session = null;
    }

    public void Draw()
    {
        this.DeletePrompt.Draw();
        using var child = ImRaii.Child("###SessionPage", new Vector2(-1, 0), false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        if (child.Success)
        {
            this.Canvas.Draw(new Vector2(-1, 0), this.DrawContent);
        }
    }

    private void DrawContent()
    {
        if (this.Session == null)
        {
            ImGui.TextUnformatted(NotFoundLabel);
            return;
        }

        var session = this.Session;
        DefaultTagLabel.TagHeading(SessionTag(session));
        PanelText.SectionBreak();
        this.Tabs.Draw([new PillTab(AreasTabLabel, () => this.DrawAreasTab(session)), new PillTab(PlayersTabLabel, this.DrawPlayersTab)]);
    }

    private static Tag SessionTag(LoginSession session)
    {
        var isCurrent = SessionFormat.IsCurrent(session);
        return new Tag
        {
            Name = SessionFormat.Title(session),
            Description = isCurrent ? CurrentSessionDescription : PastSessionDescription,
            IconType = TagIconType.Uld,
            IconId = isCurrent ? UldIcon.Footsteps : UldIcon.Travel,
            Color = Sheets.FindClosestTextColor(isCurrent ? CurrentSessionColor : PastSessionColor).Id,
        };
    }

    private void DrawAreasTab(LoginSession session)
    {
        ScrollCanvas.Block(() => this.DrawAreaStats(session));
        PanelText.SectionBreak();

        var selected = (int)View;
        if (Helper.Combo(ViewComboKey, ref selected, ViewLabels, (int)ViewComboWidth, false, false))
        {
            var config = ServiceContext.ConfigService.GetConfig();
            config.SessionView = (SessionView)selected;
            ServiceContext.ConfigService.SaveConfig(config);
        }

        PanelText.SectionBreak();
        string[] headings;
        List<TableRow> listedAreas;
        if (View == SessionView.ByZone)
        {
            headings = [TimeHeading, AreaHeading, VisitsHeading, PeopleHeading, NewPeopleHeading];
            listedAreas = this.ZoneRows();
        }
        else
        {
            headings = [TimeHeading, AreaHeading, PeopleHeading, NewPeopleHeading];
            listedAreas = this.TimelineRows(session);
        }

        this.DrawTable(headings, listedAreas);
    }

    private void DrawAreaStats(LoginSession session)
    {
        if (session.YourContentId is { } contentId)
        {
            PanelText.LabelValue(CharacterLabel, LocalPlayerService.CharacterDisplayName(contentId));
        }

        PanelText.LabelValue(Language.Duration, EncounterFormat.Duration(session.Started, session.Ended));
        DrawCountIfAny(HuntTrainsLabel, this.HuntTrainCount);
        DrawCountIfAny(SRanksLabel, this.SRankCount);
        DrawCountIfAny(SsRanksLabel, this.SsRankCount);
        DrawCountIfAny(FateLabel.AllName, session.Entries.Where(e => e.IsFateFarm)
                                                         .Sum(e => FateFarms.Beaten(e.Id)));
        DrawCountIfAny(DutiesLabel, session.Entries.Count(IsDuty));
    }

    private void DrawPlayersTab()
    {
        ScrollCanvas.Block(() =>
        {
            PanelText.LabelValue(PeopleLabel, this.People.Count.ToString());
            PanelText.LabelValue(NewPeopleLabel, this.NewPeople.ToString());
        });
        if (this.People.Count == 0)
        {
            return;
        }

        PanelText.SectionBreak();
        ParticipantList.Draw(PeopleListId, this.People, false, this.OpenPlayer, _ => { });
    }

    private static void DrawCountIfAny(string label, int count)
    {
        if (count > 0)
        {
            PanelText.LabelValue(label, count.ToString());
        }
    }

    private static bool IsDuty(SessionEntry entry)
    {
        return !entry.IsOverworld;
    }

    private static IEnumerable<T> InSortOrder<T>(IEnumerable<T> oldest_first)
    {
        return View == SessionView.TimelineNewestFirst ? oldest_first.Reverse() : oldest_first;
    }

    private static List<(SessionEntry Entry, uint? World)> EntriesWithWorlds(LoginSession session)
    {
        var worldNow = session.Entries.Select(e => e.WorldId)
                                      .FirstOrDefault(w => w != null);
        var entries = new List<(SessionEntry, uint?)>();
        foreach (var entry in session.Entries)
        {
            worldNow = entry.WorldId ?? worldNow;
            entries.Add((entry, worldNow));
        }

        return entries;
    }

    private List<TableRow> TimelineRows(LoginSession session)
    {
        var listedAreas = new List<TableRow>();
        uint? shownWorld = null;
        foreach (var (entry, worldNow) in InSortOrder(EntriesWithWorlds(session)))
        {
            if (worldNow != null && worldNow != shownWorld)
            {
                listedAreas.Add(WorldRow(worldNow.Value));
                shownWorld = worldNow;
            }

            listedAreas.Add(new TableRow(entry.Id, null, entry.Created, () => DrawArea(entry), AreaWidth(entry), [this.PeopleIn(entry).Count.ToString(), this.NewPeopleByEntry.GetValueOrDefault(entry.Id).ToString()], () => this.Presenter.OpenEncounterFromSession(entry.Id), [entry.Id], entry.IsZoneVisit ? DeleteVisitLabel : Language.DeleteEncounter));
        }

        return listedAreas;
    }

    private List<TableRow> ZoneRows()
    {
        var listedAreas = new List<TableRow>();
        uint? shownWorld = null;
        foreach (var zone in this.Zones)
        {
            if (zone.WorldId != null && zone.WorldId != shownWorld)
            {
                listedAreas.Add(WorldRow(zone.WorldId.Value));
                shownWorld = zone.WorldId;
            }

            var firstVisit = zone.First;
            listedAreas.Add(new TableRow(firstVisit.Id, null, firstVisit.Created, () => DrawArea(firstVisit), AreaWidth(firstVisit), [zone.Ids.Count.ToString(), zone.People.ToString(), zone.NewPeople.ToString()], () => this.Presenter.OpenEncounterFromSession(firstVisit.Id), zone.Ids, zone.Ids.Count == 1 ? DeleteVisitLabel : DeleteZoneLabel));
        }

        return listedAreas;
    }

    private static TableRow WorldRow(uint world_id)
    {
        return new(-(int)world_id, world_id, 0, () => { }, 0f, [], null);
    }

    private void DrawTable(string[] headings, List<TableRow> listed_areas)
    {
        var gap = ColumnGap * ImGuiHelpers.GlobalScale;
        var timeWidth = listed_areas.Where(r => r.WorldBreak == null)
                                    .Select(r => DefaultTagLabel.TextWidth(SessionFormat.Clock(r.Time)))
                                    .Append(PanelText.HeadingWidth(headings[0]))
                                    .Max();
        var areaWidth = listed_areas.Select(r => r.AreaWidth)
                                    .Append(PanelText.HeadingWidth(headings[1]))
                                    .Max();
        var numberWidths = headings.Skip(2)
                                   .Select((h, i) => listed_areas.Where(r => r.Numbers.Length > i)
                                                                 .Select(r => DefaultTagLabel.TextWidth(r.Numbers[i]))
                                                                 .Append(PanelText.HeadingWidth(h))
                                                                 .Max())
                                   .ToList();
        var columnLefts = new List<float> { 0f, timeWidth + gap };
        foreach (var numberWidth in numberWidths.Prepend(areaWidth)
                                                .SkipLast(1))
        {
            columnLefts.Add(columnLefts[^1] + numberWidth + gap);
        }

        var columnWidths = new List<float> { timeWidth, areaWidth }.Concat(numberWidths)
                                                                   .ToList();

        var left = ImGui.GetCursorPosX();

        var top = ImGui.GetCursorPosY();
        for (var index = 0; index < headings.Length; index++)
        {
            var shift = index >= 1 ? (columnWidths[index] - PanelText.HeadingWidth(headings[index])) / 2f : 0f;
            ImGui.SetCursorPos(new Vector2(left + columnLefts[index] + shift, top));
            PanelText.Heading(headings[index]);
        }

        foreach (var listedArea in listed_areas)
        {
            if (listedArea.WorldBreak is { } worldId)
            {
                DrawServerRow(worldId, columnLefts[^1] + columnWidths[^1]);
            }
            else
            {
                this.DrawEntryRow(listedArea, columnLefts, columnWidths, left);
            }
        }

        ScrollCanvas.RequireFrom(left, columnLefts[^1] + columnWidths[^1]);
    }

    private static void DrawServerRow(uint world_id, float table_width)
    {
        ImGuiHelpers.ScaledDummy(2f);
        Pill.DrawStaticSpanning(table_width, string.Format(ServerFormat, Sheets.GetWorldNameById(world_id)), ServerStyle, ServerDescription);
    }

    private void DrawEntryRow(TableRow listed_area, List<float> column_lefts, List<float> column_widths, float left)
    {
        var height = DefaultTagLabel.RowHeight;
        var top = ImGui.GetCursorPosY();
        if (ImGui.Selectable($"###SessionRow_{listed_area.Key}", false, ImGuiSelectableFlags.None, new Vector2(0, height)))
        {
            listed_area.Open?.Invoke();
        }

        GlassMenu.OpenOnRightClick(RowMenuId(listed_area));
        this.DrawRowMenu(listed_area);

        var next = ImGui.GetCursorPos();
        ImGui.SetCursorPos(new Vector2(left + column_lefts[0], top));
        DefaultTagLabel.Text(SessionFormat.Clock(listed_area.Time));
        ImGui.SetCursorPos(new Vector2(left + column_lefts[1] + ((column_widths[1] - listed_area.AreaWidth) / 2f), top));
        listed_area.DrawArea();
        for (var index = 0; index < listed_area.Numbers.Length; index++)
        {
            var column = index + 2;
            var shift = (column_widths[column] - DefaultTagLabel.TextWidth(listed_area.Numbers[index])) / 2f;
            ImGui.SetCursorPos(new Vector2(left + column_lefts[column] + shift, top));
            DefaultTagLabel.Text(listed_area.Numbers[index]);
        }

        ImGui.SetCursorPos(next);
    }

    private static string RowMenuId(TableRow listed_area)
    {
        return $"###SessionRowMenu_{listed_area.Key}";
    }

    private void DrawRowMenu(TableRow listed_area)
    {
        using var popup = GlassMenu.Begin(RowMenuId(listed_area));
        if (!popup.Success)
        {
            return;
        }

        if (listed_area.Open != null && GlassMenu.Item(OpenLabel, FontAwesomeIcon.FolderOpen))
        {
            listed_area.Open();
        }

        if (listed_area.DeleteIds is not { Count: > 0 } ids)
        {
            return;
        }

        using var disabled = ImRaii.Disabled(ids.Contains(ServiceContext.EncounterService.CurrentEncounter?.Id ?? 0) &&
                                             ids.Count == 1);
        if (GlassMenu.Item(listed_area.DeleteLabel, FontAwesomeIcon.Trash))
        {
            this.DeletePrompt.AskToDelete(ids.Count == 1 ? DeleteRowQuestion : DeleteZoneQuestion, () => this.DeleteRows(ids));
        }
    }

    private void DeleteRows(List<int> ids)
    {
        if (this.Session is not { } session ||
            !LoginSessions.Delete(ids))
        {
            return;
        }

        this.Presenter.OpenSession(session.Started);
        if (this.Session == null)
        {
            this.Presenter.CloseSession();
        }
    }

    private void OpenPlayer(int player_id)
    {
        if (ServiceContext.PlayerCacheService.GetPlayer(player_id) is { } clickedPlayer)
        {
            this.Presenter.OpenPlayerFromEncounter(clickedPlayer);
        }
    }

    private static void DrawArea(SessionEntry entry)
    {
        if (entry.IsHuntTrain)
        {
            HuntTrainLabel.Pill(entry.Name);
        }
        else if (entry.IsFateFarm)
        {
            FateLabel.AllPill();
        }
        else if (entry.IsInteraction)
        {
            InteractionLabel.Pill(entry.Name);
        }
        else if (entry.IsZoneVisit)
        {
            DefaultTagLabel.Area(entry.TerritoryId, entry.Name);
        }
        else
        {
            DefaultTagLabel.Duty(entry.TerritoryId, entry.Name);
        }
    }

    private static float AreaWidth(SessionEntry entry)
    {
        if (entry.IsHuntTrain)
        {
            return HuntTrainLabel.Width(entry.Name);
        }

        if (entry.IsFateFarm)
        {
            return FateLabel.AllWidth();
        }

        if (entry.IsInteraction)
        {
            return InteractionLabel.Width(entry.Name);
        }

        return entry.IsZoneVisit ? DefaultTagLabel.AreaWidth(entry.TerritoryId, entry.Name) : DefaultTagLabel.DutyWidth(entry.TerritoryId, entry.Name);
    }

    private HashSet<int> PeopleIn(SessionEntry entry)
    {
        return this.PeopleByEntry.TryGetValue(entry.Id, out var people) ? people : [];
    }

    private static int FirstMetDuring(IEnumerable<int> player_ids, long started, long ended)
    {
        return player_ids.Count(p => ServiceContext.PlayerCacheService.GetPlayer(p) is { } player &&
                                     player.FirstSeen >= started &&
                                     player.FirstSeen <= ended);
    }

    private List<ZoneSummary> SummarizeZones(LoginSession session)
    {
        return session.Entries.Where(e => e.IsZoneVisit)
                              .GroupBy(e => (e.WorldId, e.Name))
                              .Select(g => new ZoneSummary(
                g.Key.WorldId,
                g.First(),
                g.Select(e => e.Id)
                 .ToList(),
                g.SelectMany(this.PeopleIn)
                 .Distinct()
                 .Count(),
                g.Sum(e => this.NewPeopleByEntry.GetValueOrDefault(e.Id))))
                              .ToList();
    }

    private static Participant ToParticipant(IGrouping<int, PlayerEncounter> meetings)
    {
        var jobIds = meetings.SelectMany(m => m.AllJobIds)
                             .Distinct()
                             .ToList();
        var jobPairs = meetings.SelectMany(m => m.JobPairs)
                               .Distinct()
                               .ToList();
        return Participant.Create(meetings.Key, jobIds, jobPairs, null, []);
    }

    #endregion

    #region Nested Classes

    private sealed record ZoneSummary(uint? WorldId, SessionEntry First, List<int> Ids, int People, int NewPeople);

    private sealed record TableRow(int Key, uint? WorldBreak, long Time, Action DrawArea, float AreaWidth, string[] Numbers, Action? Open, List<int>? DeleteIds = null, string DeleteLabel = "");

    #endregion
}
