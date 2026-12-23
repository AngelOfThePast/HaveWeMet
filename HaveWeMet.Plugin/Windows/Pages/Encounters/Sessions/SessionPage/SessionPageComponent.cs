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

    private const string ViewComboKey = "SessionPageView";
    private const string PeopleListId = "SessionPeople";
    private const float ViewComboWidth = 220f;
    private const float ColumnGap = 24f;
    private const int AreaColumn = 1;

    #endregion

    #region Properties

    private ConfirmPrompt DeletePrompt { get; } = new("##SessionPageDeletePrompt");
    private static Vector4 CurrentSessionColor { get; } = new(0.45f, 0.75f, 0.2f, 1f);
    private static Vector4 PastSessionColor { get; } = new(0.7f, 0.22f, 0.2f, 1f);
    private static PillStyle ServerStyle { get; } = new(new Vector4(0.05f, 0.05f, 0.05f, 1f), new Vector4(1f, 1f, 1f, 1f));
    private IMainPresenter Presenter { get; }
    private ScrollCanvas Canvas { get; } = new("###SessionPageContent");
    private LoginSession? Session { get; set; }
    private Dictionary<int, HashSet<int>> PeopleByEntry { get; set; } = [];
    private Dictionary<int, int> NewPeopleByEntry { get; set; } = [];
    private List<Participant> People { get; set; } = [];
    private List<AreaLine> ZoneLines { get; set; } = [];
    private int NewPeople { get; set; }
    private int HuntTrainCount { get; set; }
    private int SRankCount { get; set; }
    private int SsRankCount { get; set; }

    public PillTabs Tabs { get; } = new("SessionPageTabs");

    private static SessionView View => ServiceContext.ConfigService.GetConfig().SessionView;

    #endregion

    #region Constructors

    public SessionPageComponent(IMainPresenter presenter)
    {
        this.Presenter = presenter;
    }

    #endregion

    #region Drawing

    public void Draw()
    {
        this.DeletePrompt.Draw();
        using var child = ImRaii.Child("###SessionPage", new Vector2(-1, 0), false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        if (child.Success)
        {
            using var canvas = this.Canvas.Begin(new Vector2(-1, 0));
            if (canvas.IsVisible)
            {
                this.DrawContent();
            }
        }
    }

    private void DrawContent()
    {
        if (this.Session == null)
        {
            ImGui.TextUnformatted(Language.SessionNotFound);
            return;
        }

        var session = this.Session;
        DefaultTagLabel.TagHeading(SessionTag(session));
        PanelText.SectionBreak();
        this.Tabs.Draw([new PillTab(Language.Areas, () => this.DrawAreasTab(session)), new PillTab(Language.Players, this.DrawPlayersTab)]);
    }

    private void DrawAreasTab(LoginSession session)
    {
        this.DrawAreaStats(session);
        PanelText.SectionBreak();

        var selected = (int)View;
        if (Dropdown.Draw(ViewComboKey, ref selected, [Language.TimelineNewestFirst, Language.TimelineOldestFirst, Language.ByZone], (int)ViewComboWidth))
        {
            var config = ServiceContext.ConfigService.GetConfig();
            config.SessionView = (SessionView)selected;
            ServiceContext.ConfigService.SaveConfig(config);
        }

        PanelText.SectionBreak();
        if (View == SessionView.ByZone)
        {
            this.DrawTable([Language.Time, Language.Area, Language.Visits, Language.People, Language.NewPeople], this.ZoneLines);
        }
        else
        {
            this.DrawTable([Language.Time, Language.Area, Language.People, Language.NewPeople], this.TimelineLines(session));
        }
    }

    private void DrawAreaStats(LoginSession session)
    {
        using var block = ScrollCanvas.BeginBlock();
        if (session.YourContentId != null)
        {
            PanelText.LabelValue(Language.Character, LocalPlayerService.CharacterDisplayName(session.YourContentId.Value));
        }

        PanelText.LabelValue(Language.Duration, EncounterFormat.Duration(session.Started, session.Ended));
        DrawCountIfAny(Language.HuntTrains, this.HuntTrainCount);
        DrawCountIfAny(Language.SRanks, this.SRankCount);
        DrawCountIfAny(Language.SsRanks, this.SsRankCount);
        DrawCountIfAny(FateLabel.AllName, session.Entries.Where(e => e.IsFateFarm)
                                                         .Sum(e => FateFarms.Beaten(e.Id)));
        DrawCountIfAny(Language.Duties, session.Entries.Count(e => !e.IsOverworld));
    }

    private static void DrawCountIfAny(string label, int count)
    {
        if (count > 0)
        {
            PanelText.LabelValue(label, count.ToString());
        }
    }

    private void DrawTable(string[] headings, List<AreaLine> area_lines)
    {
        var columnWidths = headings.Select((h, i) => area_lines.Select(l => CellWidth(l, i))
                                                               .Append(PanelText.HeadingWidth(h))
                                                               .Max())
                                   .ToList();
        var columnLefts = new List<float> { ImGui.GetCursorPosX() };
        foreach (var columnWidth in columnWidths.SkipLast(1))
        {
            columnLefts.Add(columnLefts[^1] + columnWidth + (ColumnGap * ImGuiHelpers.GlobalScale));
        }

        var left = columnLefts[0];
        var tableWidth = columnLefts[^1] + columnWidths[^1] - left;
        var top = ImGui.GetCursorPosY();
        for (var column = 0; column < headings.Length; column++)
        {
            ImGui.SetCursorPos(new Vector2(CenteredLeft(column, columnLefts[column], columnWidths[column], PanelText.HeadingWidth(headings[column])), top));
            PanelText.Heading(headings[column]);
        }

        uint? shownWorld = null;
        foreach (var areaLine in area_lines)
        {
            if (areaLine.WorldId != null && areaLine.WorldId != shownWorld)
            {
                shownWorld = areaLine.WorldId;
                ImGuiHelpers.ScaledDummy(2f);
                Pill.DrawStaticSpanning(tableWidth, string.Format(Language.ServerName, Sheets.GetWorldNameById(shownWorld.Value)), ServerStyle, Language.ServerDescription);
            }

            this.DrawAreaLine(areaLine, columnLefts, columnWidths);
        }

        ScrollCanvas.RequireFrom(left, tableWidth);
    }

    private void DrawAreaLine(AreaLine area_line, List<float> column_lefts, List<float> column_widths)
    {
        var top = ImGui.GetCursorPosY();
        if (ImGui.Selectable($"###SessionRow_{area_line.Entry.Id}", false, ImGuiSelectableFlags.None, new Vector2(0, DefaultTagLabel.RowHeight)))
        {
            this.Presenter.OpenEncounterFromSession(area_line.Entry.Id);
        }

        var menuId = $"###SessionRowMenu_{area_line.Entry.Id}";
        GlassMenu.OpenOnRightClick(menuId);
        this.DrawAreaMenu(menuId, area_line);

        var nextRowStart = ImGui.GetCursorPos();
        for (var column = 0; column < column_lefts.Count; column++)
        {
            ImGui.SetCursorPos(new Vector2(CenteredLeft(column, column_lefts[column], column_widths[column], CellWidth(area_line, column)), top));
            if (column == AreaColumn)
            {
                SessionEntryLabel.Pill(area_line.Entry);
            }
            else
            {
                DefaultTagLabel.Text(CellText(area_line, column));
            }
        }

        ImGui.SetCursorPos(nextRowStart);
    }

    private void DrawAreaMenu(string menu_id, AreaLine area_line)
    {
        using var popup = GlassMenu.Begin(menu_id);
        if (!popup.Success)
        {
            return;
        }

        if (GlassMenu.Item(Language.Open, FontAwesomeIcon.FolderOpen))
        {
            this.Presenter.OpenEncounterFromSession(area_line.Entry.Id);
        }

        var hasManyVisits = area_line.EncounterIds.Count > 1;
        var visitLabel = area_line.Entry.IsZoneVisit ? Language.DeleteVisit : Language.DeleteEncounter;
        using var disabled = ImRaii.Disabled(!hasManyVisits && area_line.Entry.Id == ServiceContext.EncounterService.CurrentEncounter?.Id);
        if (GlassMenu.Item(hasManyVisits ? Language.DeleteArea : visitLabel, FontAwesomeIcon.Trash))
        {
            this.DeletePrompt.AskToDelete(hasManyVisits ? Language.DeleteZoneVisitsQuestion : Language.DeleteFromSessionQuestion, () => this.DeleteEncounters(area_line.EncounterIds));
        }
    }

    private void DrawPlayersTab()
    {
        using (ScrollCanvas.BeginBlock())
        {
            PanelText.LabelValue(Language.PeopleMet, this.People.Count.ToString());
            PanelText.LabelValue(Language.NewPeople, this.NewPeople.ToString());
        }

        if (this.People.Count > 0)
        {
            PanelText.SectionBreak();
            ParticipantList.Draw(PeopleListId, this.People, false, this.OpenPlayer, _ => { });
        }
    }

    #endregion

    #region Layout

    private static float CellWidth(AreaLine area_line, int column)
    {
        return column == AreaColumn ? SessionEntryLabel.Width(area_line.Entry) : DefaultTagLabel.TextWidth(CellText(area_line, column));
    }

    private static float CenteredLeft(int column, float column_left, float column_width, float content_width)
    {
        return column == 0 ? column_left : column_left + ((column_width - content_width) / 2f);
    }

    #endregion

    #region Actions

    public void Open(long started)
    {
        if (this.Session?.Started != started)
        {
            this.Tabs.Select(0);
        }

        this.Session = LoginSessions.Load().FirstOrDefault(s => s.Started == started);
        var meetings = this.Session?.Entries.ToDictionary(e => e.Id, e => PlayerEncounterService.GetPlayerEncountersByEncounter(e.Id)) ?? [];
        this.PeopleByEntry = meetings.ToDictionary(p => p.Key, p => p.Value.Select(m => m.PlayerId).ToHashSet());
        this.People = ParticipantList.Sort(meetings.Values.SelectMany(m => m)
                                                          .GroupBy(m => m.PlayerId)
                                                          .Select(ToParticipant));
        this.NewPeopleByEntry = this.Session?.Entries.ToDictionary(e => e.Id, e => FirstMetDuring(this.PeopleIn(e), e.Created, e.Ended)) ?? [];
        this.NewPeople = this.Session == null ? 0 : FirstMetDuring(this.People.Select(p => p.PlayerId), this.Session.Started, this.Session.Ended);
        this.ZoneLines = this.Session == null ? [] : this.SummarizeZones(this.Session);
        this.CountHunts();
    }

    public void Close() => this.Session = null;

    private void DeleteEncounters(List<int> encounter_ids)
    {
        if (this.Session != null && LoginSessions.Delete(encounter_ids))
        {
            this.Presenter.OpenSession(this.Session.Started);
            if (this.Session == null)
            {
                this.Presenter.CloseSession();
            }
        }
    }

    private void OpenPlayer(int player_id)
    {
        var clickedPlayer = ServiceContext.PlayerCacheService.GetPlayer(player_id);
        if (clickedPlayer != null)
        {
            this.Presenter.OpenPlayerFromEncounter(clickedPlayer);
        }
    }

    #endregion

    #region Loading

    private void CountHunts()
    {
        var hunts = this.Session?.Entries.Where(e => e.IsHuntTrain)
                                         .ToList() ?? [];
        this.HuntTrainCount = hunts.Count(e => HuntNames.IsTrain(e.Name));
        var sRankMarks = hunts.Where(e => !HuntNames.IsTrain(e.Name))
                              .SelectMany(e => RepositoryContext.HuntTrainRepository.GetMarks(e.Id))
                              .Select(m => HuntMarks.RankOf(m.MarkId))
                              .ToList();
        this.SRankCount = sRankMarks.Count(r => r == HuntRank.S);
        this.SsRankCount = sRankMarks.Count(r => r == HuntRank.SS);
    }

    private static int FirstMetDuring(IEnumerable<int> player_ids, long started, long ended)
    {
        return player_ids.Select(ServiceContext.PlayerCacheService.GetPlayer)
                         .Count(p => p != null && p.FirstSeen >= started && p.FirstSeen <= ended);
    }

    private List<AreaLine> SummarizeZones(LoginSession session)
    {
        return session.Entries.Where(e => e.IsZoneVisit)
                              .GroupBy(e => (e.WorldId, e.Name))
                              .Select(g => new AreaLine(g.First(), g.Key.WorldId, [g.Count(), g.SelectMany(this.PeopleIn).Distinct().Count(), g.Sum(e => this.NewPeopleByEntry.GetValueOrDefault(e.Id))], g.Select(e => e.Id).ToList()))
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

    private HashSet<int> PeopleIn(SessionEntry entry)
    {
        return this.PeopleByEntry.TryGetValue(entry.Id, out var people) ? people : [];
    }

    private List<AreaLine> TimelineLines(LoginSession session)
    {
        var entries = EntriesWithWorlds(session);
        if (View == SessionView.TimelineNewestFirst)
        {
            entries.Reverse();
        }

        return entries.Select(e => new AreaLine(e.Entry, e.World, [this.PeopleIn(e.Entry).Count, this.NewPeopleByEntry.GetValueOrDefault(e.Entry.Id)], [e.Entry.Id]))
                      .ToList();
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

    private static string CellText(AreaLine area_line, int column)
    {
        return column == 0 ? SessionFormat.Clock(area_line.Entry.Created) : area_line.Counts[column - AreaColumn - 1].ToString();
    }

    private static Tag SessionTag(LoginSession session)
    {
        var isCurrent = SessionFormat.IsCurrent(session);
        return new Tag
        {
            Name = SessionFormat.Title(session),
            Description = isCurrent ? Language.CurrentSessionDescription : Language.PastSessionDescription,
            IconType = TagIconType.Uld,
            IconId = isCurrent ? UldIcon.Footsteps : UldIcon.Travel,
            Color = Sheets.FindClosestTextColor(isCurrent ? CurrentSessionColor : PastSessionColor).Id,
        };
    }

    #endregion

    #region Nested Classes

    private sealed record AreaLine(SessionEntry Entry, uint? WorldId, int[] Counts, List<int> EncounterIds);

    #endregion
}
