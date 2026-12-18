using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public class SessionListComponent : ViewComponent
{
    #region Fields

    private const long ReloadIntervalMs = 30000;
    private const int MaxSearchLength = 200;
    private const string SearchPlacesHint = "Search places";
    private const string NoSessionsLabel = "No overworld sessions yet.";
    private const string NoEntriesLabel = "Nothing here yet.";
    private static readonly Dictionary<OverworldFilter, string> FilterLabels = new()
    {
        [OverworldFilter.All] = "All",
        [OverworldFilter.Sessions] = "Sessions",
        [OverworldFilter.SRanks] = "S Ranks",
        [OverworldFilter.ATrains] = "A Trains",
        [OverworldFilter.Fates] = FateLabel.AllName,
        [OverworldFilter.Locations] = "Locations",
        [OverworldFilter.Interactions] = "Interactions",
    };
    private const string OpenSessionLabel = "Open session";
    private const string DeleteSessionLabel = "Delete session";
    private const string OpenEntryLabel = "Open";
    private const string DeleteEntryLabel = "Delete";
    private const string DeleteEntryQuestion = "Delete this? It is deleted for everyone who was in it.";
    private const string DeleteSessionQuestion = "Delete this session? Its area visits, hunts and FATEs are deleted for everyone in them. Duties stay in Encounters.";
    private readonly ConfirmPrompt DeletePrompt = new("##SessionListDeletePrompt");
    private int LoadedVersion = -1;
    private readonly IMainPresenter Presenter;
    private List<LoginSession> AllSessions = [];
    private long LoadedAt;
    private string SearchText = string.Empty;
    private List<SessionEntry> Entries = [];
    private string EntriesKey = string.Empty;
    private readonly ListPager SessionPager = new("###SessionList");
    private readonly ListPager EntryPager = new("###OverworldEntryList");
    private string PagedQuery = string.Empty;
    private long LastShownSession;
    private int LastShownEntryId;

    #endregion

    #region Properties

    private bool ShowsTimeLine => this.Config.EncounterTimeDisplay != EncounterTimeDisplay.Hidden;

    private float DateLineHeight => this.ShowsTimeLine ? ImGui.GetTextLineHeight() + ImGui.GetStyle().ItemSpacing.Y : 0f;

    #endregion

    #region Constructors

    public SessionListComponent(IMainPresenter presenter)
    {
        this.Presenter = presenter;
    }

    #endregion

    #region Methods

    public void Invalidate()
    {
        this.LoadedAt = 0;
    }

    public override void Draw()
    {
        this.DeletePrompt.Draw();
        this.ReloadWhenStale();
        this.DrawFilterCombo();
        this.DrawSearchBox();
        this.GoToFirstPageWhenChanged();
        if (this.Config.OverworldFilter == OverworldFilter.Sessions)
        {
            this.DrawSessions(this.VisibleSessions());
        }
        else
        {
            this.DrawEntries(this.VisibleEntries());
        }
    }

    private void GoToFirstPageWhenChanged()
    {
        var query = $"{this.Config.OverworldFilter}|{this.SearchText.Trim()}";
        if (query == this.PagedQuery)
        {
            return;
        }

        this.PagedQuery = query;
        this.SessionPager.GoToFirstPage();
        this.EntryPager.GoToFirstPage();
    }

    private void ShowSelectedSession(List<LoginSession> sessions)
    {
        var selected = this.Presenter.SelectedSessionStarted;
        if (selected == this.LastShownSession)
        {
            return;
        }

        this.LastShownSession = selected;
        this.GoToPageOf(this.SessionPager, sessions.FindIndex(session => session.Started == selected));
    }

    private void ShowSelectedEntry(List<SessionEntry> entries)
    {
        var selectedId = this.Presenter.SelectedEncounterId;
        if (selectedId == this.LastShownEntryId)
        {
            return;
        }

        this.LastShownEntryId = selectedId;
        this.GoToPageOf(this.EntryPager, entries.FindIndex(entry => entry.Id == selectedId));
    }

    private void GoToPageOf(ListPager pager, int index)
    {
        if (index >= 0 &&
            !pager.IsOnPage(index, this.Config.EncounterListPageSize))
        {
            pager.GoToItem(index, this.Config.EncounterListPageSize);
        }
    }

    private void ReloadWhenStale()
    {
        if (this.LoadedAt != 0 &&
            this.LoadedVersion == LoginSessions.Version &&
            Environment.TickCount64 - this.LoadedAt < ReloadIntervalMs)
        {
            return;
        }

        this.LoadedAt = Environment.TickCount64;
        this.LoadedVersion = LoginSessions.Version;
        this.AllSessions = LoginSessions.Load();
    }

    private List<LoginSession> VisibleSessions()
    {
        var search = this.SearchText.Trim();
        return search.Length == 0 ? this.AllSessions : this.AllSessions.Where(s => s.Mentions(search))
                                                                       .ToList();
    }

    private void DrawSearchBox()
    {
        if (!this.Config.ShowEncounterSearchBox)
        {
            return;
        }

        ImGui.SetNextItemWidth(-1);
        Helper.GlassSearch("###SessionList_Search", SearchPlacesHint, ref this.SearchText, MaxSearchLength);
    }

    private void DrawFilterCombo()
    {
        var labels = FilterLabels.Values.ToArray();
        var filters = FilterLabels.Keys.ToList();
        var selected = Math.Max(filters.IndexOf(this.Config.OverworldFilter), 0);
        if (!Helper.PlainCombo("###OverworldList_Filter", ref selected, labels))
        {
            return;
        }

        this.Config.OverworldFilter = filters[selected];
        ServiceContext.ConfigService.SaveConfig(this.Config);
    }

    private List<SessionEntry> VisibleEntries()
    {
        var search = this.SearchText.Trim();
        var key = $"{this.Config.OverworldFilter}|{search}|{this.LoadedAt}";
        if (key == this.EntriesKey)
        {
            return this.Entries;
        }

        this.EntriesKey = key;
        this.Entries = this.AllSessions.SelectMany(s => s.Entries)
                                       .Where(e => IsShown(e, this.Config.OverworldFilter))
                                       .Where(e => search.Length == 0 ||
                        e.Mentions(search))
                                       .OrderByDescending(e => e.Created)
                                       .ToList();
        return this.Entries;
    }

    private static bool IsShown(SessionEntry entry, OverworldFilter filter)
    {
        return filter switch
        {
            OverworldFilter.Locations => entry.IsZoneVisit,
            OverworldFilter.Interactions => entry.IsInteraction,
            OverworldFilter.Fates => entry.IsFateFarm,
            OverworldFilter.ATrains => entry.IsHuntTrain &&
                                       HuntNames.IsTrain(entry.Name),
            OverworldFilter.SRanks => entry.IsHuntTrain &&
                                      !HuntNames.IsTrain(entry.Name),
            _ => entry.IsOverworld,
        };
    }

    private void DrawEntries(List<SessionEntry> entries)
    {
        this.ShowSelectedEntry(entries);
        this.EntryPager.DrawList(entries.Count, this.Config.EncounterListPageSize, (pageStart, rowCount) => this.DrawEntryRows(entries, pageStart, rowCount));
    }

    private void DrawEntryRows(List<SessionEntry> entries, int page_start, int row_count)
    {
        if (entries.Count == 0)
        {
            ImGui.TextUnformatted(NoEntriesLabel);
            return;
        }

        using var clipper = new ListClipper(row_count);
        while (clipper.Step())
        {
            this.EntryPager.ApplyPendingScroll(clipper.ItemsHeight);
            for (var index = page_start + clipper.DisplayStart; index < page_start + clipper.DisplayEnd &&
                                                                index < entries.Count; index++)
            {
                this.DrawEntry(entries[index]);
            }
        }
    }

    private void DrawEntry(SessionEntry entry)
    {
        var isSelected = this.Config.PanelType == PanelType.Encounter &&
                         this.Presenter.SelectedEncounterId == entry.Id;
        var rowMin = ImGui.GetCursorScreenPos();
        if (ImGui.Selectable($"###OverworldEntry_{entry.Id}", isSelected, ImGuiSelectableFlags.None, new Vector2(ScrollingRow.Width(), this.DateLineHeight + DefaultTagLabel.RowHeight)))
        {
            this.ToggleOpen(entry, isSelected);
        }

        GlassMenu.OpenOnRightClick(EntryMenuId(entry));

        var nextRowStart = ImGui.GetCursorScreenPos();
        if (this.ShowsTimeLine)
        {
            ImGui.GetWindowDrawList().AddText(rowMin, ImGui.GetColorU32(ImGuiCol.Text), this.EntryTimeLine(entry));
        }

        ImGui.SetCursorScreenPos(rowMin + new Vector2(0, this.DateLineHeight));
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
        else
        {
            DefaultTagLabel.Area(entry.TerritoryId, entry.Name);
        }

        ImGui.SetCursorScreenPos(nextRowStart);
        this.DrawEntryMenu(entry);
    }

    private static string EntryMenuId(SessionEntry entry)
    {
        return $"###OverworldEntryMenu_{entry.Id}";
    }

    private void DrawEntryMenu(SessionEntry entry)
    {
        using var popup = GlassMenu.Begin(EntryMenuId(entry));
        if (popup.Success)
        {
            if (GlassMenu.Item(OpenEntryLabel, FontAwesomeIcon.FolderOpen))
            {
                this.Presenter.OpenEncounter(entry.Id);
            }

            using var disabled = ImRaii.Disabled(ServiceContext.EncounterService.CurrentEncounter?.Id == entry.Id);
            if (GlassMenu.Item(DeleteEntryLabel, FontAwesomeIcon.Trash))
            {
                this.DeletePrompt.AskToDelete(DeleteEntryQuestion, () => this.DeleteEntry(entry));
            }
        }
    }

    private void DeleteEntry(SessionEntry entry)
    {
        if (LoginSessions.Delete([entry.Id]) &&
            this.Presenter.SelectedEncounterId == entry.Id)
        {
            this.Presenter.CloseEncounter();
        }
    }

    private void ToggleOpen(SessionEntry entry, bool is_selected)
    {
        if (is_selected)
        {
            this.Presenter.CloseEncounter();
        }
        else
        {
            this.Presenter.OpenEncounter(entry.Id);
        }
    }

    private string EntryTimeLine(SessionEntry entry)
    {
        var time = this.TimeLine(entry.Created);
        if (entry.IsFateFarm)
        {
            return $"{time}  {FateFarms.Summary(entry.Id)}";
        }

        return entry.IsInteraction ? $"{time}  {entry.Place}" : time;
    }

    private string TimeLine(long created)
    {
        return this.Config.EncounterTimeDisplay == EncounterTimeDisplay.TimeAgo ? created.ToTimeSpan() : EncounterFormat.LocalTime(created);
    }

    private void DrawSessions(List<LoginSession> sessions)
    {
        this.ShowSelectedSession(sessions);
        this.SessionPager.DrawList(sessions.Count, this.Config.EncounterListPageSize, (pageStart, rowCount) => this.DrawSessionRows(sessions, pageStart, rowCount));
    }

    private void DrawSessionRows(List<LoginSession> sessions, int page_start, int row_count)
    {
        if (sessions.Count == 0)
        {
            ImGui.TextUnformatted(NoSessionsLabel);
            return;
        }

        using var clipper = new ListClipper(row_count);
        while (clipper.Step())
        {
            this.SessionPager.ApplyPendingScroll(clipper.ItemsHeight);
            for (var index = page_start + clipper.DisplayStart; index < page_start + clipper.DisplayEnd &&
                                                                index < sessions.Count; index++)
            {
                this.DrawSession(sessions[index]);
            }
        }
    }

    private void DrawSession(LoginSession session)
    {
        var lineHeight = ImGui.GetTextLineHeight() + ImGui.GetStyle().ItemSpacing.Y;
        var rowMin = ImGui.GetCursorScreenPos();
        var isSelected = this.IsSelected(session);
        var isCurrent = SessionFormat.IsCurrent(session);
        var lineCount = isCurrent ? 1 : 2;
        if (ImGui.Selectable($"###SessionListRow_{session.Started}", isSelected, ImGuiSelectableFlags.None, new Vector2(ScrollingRow.Width(), lineHeight * lineCount)))
        {
            this.ToggleOpen(session, isSelected);
        }

        GlassMenu.OpenOnRightClick(MenuId(session));

        var nextRowStart = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddText(rowMin, ImGui.GetColorU32(ImGuiCol.Text), SessionFormat.Title(session));
        if (!isCurrent)
        {
            drawList.AddText(rowMin + new Vector2(0, lineHeight), ImGui.GetColorU32(ImGuiCol.TextDisabled), SessionFormat.Length(session));
        }

        ImGui.SetCursorScreenPos(nextRowStart);
        this.DrawSessionMenu(session);
    }

    private static string MenuId(LoginSession session)
    {
        return $"###SessionListMenu_{session.Started}";
    }

    private void DrawSessionMenu(LoginSession session)
    {
        using var popup = GlassMenu.Begin(MenuId(session));
        if (!popup.Success)
        {
            return;
        }

        if (GlassMenu.Item(OpenSessionLabel, FontAwesomeIcon.FolderOpen))
        {
            this.Presenter.OpenSession(session.Started);
        }

        using var disabled = ImRaii.Disabled(SessionFormat.IsCurrent(session));
        if (GlassMenu.Item(DeleteSessionLabel, FontAwesomeIcon.Trash))
        {
            this.DeletePrompt.AskToDelete(DeleteSessionQuestion, () => this.DeleteSession(session));
        }
    }

    private void DeleteSession(LoginSession session)
    {
        if (!LoginSessions.Delete(LoginSessions.OverworldIds(session)))
        {
            return;
        }

        if (this.Presenter.SelectedSessionStarted == session.Started)
        {
            this.Presenter.CloseSession();
        }
    }

    private bool IsSelected(LoginSession session)
    {
        return this.Config.PanelType == PanelType.Session &&
               this.Presenter.SelectedSessionStarted == session.Started;
    }

    private void ToggleOpen(LoginSession session, bool is_selected)
    {
        if (is_selected)
        {
            this.Presenter.CloseSession();
        }
        else
        {
            this.Presenter.OpenSession(session.Started);
        }
    }

    #endregion
}
