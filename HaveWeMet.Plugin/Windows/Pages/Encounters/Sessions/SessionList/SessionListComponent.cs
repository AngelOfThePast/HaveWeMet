using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public class SessionListComponent : ComponentBase
{
    #region Fields

    private const long ReloadIntervalMs = 30000;
    private const int MaxSearchLength = 200;
    private string SearchText = string.Empty;

    #endregion

    #region Properties

    private static OverworldFilter[] FilterOrder { get; } = [OverworldFilter.All, OverworldFilter.Sessions, OverworldFilter.SRanks, OverworldFilter.ATrains, OverworldFilter.Fates, OverworldFilter.Locations, OverworldFilter.Interactions];
    private ConfirmPrompt DeletePrompt { get; } = new("##SessionListDeletePrompt");
    private int LoadedVersion { get; set; } = -1;
    private IMainPresenter Presenter { get; }
    private List<LoginSession> AllSessions { get; set; } = [];
    private long LoadedAt { get; set; }
    private List<SessionEntry> Entries { get; set; } = [];
    private string EntriesKey { get; set; } = string.Empty;
    private ListPager SessionPager { get; } = new("###SessionList");
    private ListPager EntryPager { get; } = new("###OverworldEntryList");
    private string PagedQuery { get; set; } = string.Empty;
    private long LastShownSession { get; set; }
    private int LastShownEntryId { get; set; }

    private bool ShowsTimeLine => this.Config.EncounterTimeDisplay != EncounterTimeDisplay.Hidden;

    private float DateLineHeight => this.ShowsTimeLine ? ImGui.GetTextLineHeight() + ImGui.GetStyle().ItemSpacing.Y : 0f;

    #endregion

    #region Constructors

    public SessionListComponent(IMainPresenter presenter)
    {
        this.Presenter = presenter;
    }

    #endregion

    #region Drawing

    public override void Draw()
    {
        this.DeletePrompt.Draw();
        if (this.LoadedAt == 0 || this.LoadedVersion != LoginSessions.Version || Environment.TickCount64 - this.LoadedAt >= ReloadIntervalMs)
        {
            this.LoadedAt = Environment.TickCount64;
            this.LoadedVersion = LoginSessions.Version;
            this.AllSessions = LoginSessions.Load();
        }

        this.DrawFilterCombo();
        if (this.Config.ShowEncounterSearchBox)
        {
            ImGui.SetNextItemWidth(-1);
            GlassControls.SearchField("###SessionList_Search", Language.SearchPlacesHint, ref this.SearchText, MaxSearchLength);
        }

        var query = $"{this.Config.OverworldFilter}|{this.SearchText.Trim()}";
        if (query != this.PagedQuery)
        {
            this.PagedQuery = query;
            this.SessionPager.GoToFirstPage();
            this.EntryPager.GoToFirstPage();
        }

        if (this.Config.OverworldFilter == OverworldFilter.Sessions)
        {
            this.DrawSessions();
        }
        else
        {
            this.DrawEntries();
        }
    }

    private void DrawFilterCombo()
    {
        var selected = Math.Max(Array.IndexOf(FilterOrder, this.Config.OverworldFilter), 0);
        if (Dropdown.Draw("###OverworldList_Filter", ref selected, FilterOrder.Select(FilterName)))
        {
            this.Config.OverworldFilter = FilterOrder[selected];
            ServiceContext.ConfigService.SaveConfig(this.Config);
        }
    }

    private void DrawSessions()
    {
        var search = this.SearchText.Trim();
        var sessions = this.AllSessions.Where(s => search.Length == 0 || s.Mentions(search))
                                       .ToList();
        var selectedSession = this.Presenter.SelectedSessionStarted;
        if (selectedSession != this.LastShownSession)
        {
            this.LastShownSession = selectedSession;
            this.GoToPageOf(this.SessionPager, sessions.FindIndex(s => s.Started == selectedSession));
        }

        this.SessionPager.DrawList(sessions.Count, this.Config.EncounterListPageSize, (pageStart, rowCount) => this.DrawSessionRows(sessions, pageStart, rowCount));
    }

    private void DrawSessionRows(List<LoginSession> sessions, int page_start, int row_count)
    {
        if (sessions.Count == 0)
        {
            ImGui.TextUnformatted(Language.NoSessions);
            return;
        }

        using var clipper = new ListClipper(row_count);
        while (clipper.Step())
        {
            this.SessionPager.ApplyPendingScroll(clipper.ItemsHeight);
            var lastIndex = Math.Min(page_start + clipper.DisplayEnd, sessions.Count);
            for (var index = page_start + clipper.DisplayStart; index < lastIndex; index++)
            {
                this.DrawSession(sessions[index]);
            }
        }
    }

    private void DrawSession(LoginSession session)
    {
        var lineHeight = ImGui.GetTextLineHeight() + ImGui.GetStyle().ItemSpacing.Y;
        var rowMin = ImGui.GetCursorScreenPos();
        var isSelected = this.Config.PanelType == PanelType.Session && this.Presenter.SelectedSessionStarted == session.Started;
        var isCurrent = SessionFormat.IsCurrent(session);
        if (ImGui.Selectable($"###SessionListRow_{session.Started}", isSelected, ImGuiSelectableFlags.None, new Vector2(ScrollingRow.Width(), lineHeight * (isCurrent ? 1 : 2))))
        {
            if (isSelected)
            {
                this.Presenter.CloseSession();
            }
            else
            {
                this.Presenter.OpenSession(session.Started);
            }
        }

        var menuId = $"###SessionListMenu_{session.Started}";
        GlassMenu.OpenOnRightClick(menuId);

        var nextRowStart = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddText(rowMin, ImGui.GetColorU32(ImGuiCol.Text), SessionFormat.Title(session));
        if (!isCurrent)
        {
            drawList.AddText(rowMin + new Vector2(0, lineHeight), ImGui.GetColorU32(ImGuiCol.TextDisabled), SessionFormat.Length(session));
        }

        ImGui.SetCursorScreenPos(nextRowStart);
        this.DrawSessionMenu(menuId, session);
    }

    private void DrawSessionMenu(string menu_id, LoginSession session)
    {
        using var popup = GlassMenu.Begin(menu_id);
        if (!popup.Success)
        {
            return;
        }

        if (GlassMenu.Item(Language.OpenSession, FontAwesomeIcon.FolderOpen))
        {
            this.Presenter.OpenSession(session.Started);
        }

        using var disabled = ImRaii.Disabled(SessionFormat.IsCurrent(session));
        if (GlassMenu.Item(Language.DeleteSession, FontAwesomeIcon.Trash))
        {
            this.DeletePrompt.AskToDelete(Language.DeleteSessionQuestion, () => this.DeleteSession(session));
        }
    }

    private void DrawEntries()
    {
        var entries = this.VisibleEntries();
        var selectedId = this.Presenter.SelectedEncounterId;
        if (selectedId != this.LastShownEntryId)
        {
            this.LastShownEntryId = selectedId;
            this.GoToPageOf(this.EntryPager, entries.FindIndex(e => e.Id == selectedId));
        }

        this.EntryPager.DrawList(entries.Count, this.Config.EncounterListPageSize, (pageStart, rowCount) => this.DrawEntryRows(entries, pageStart, rowCount));
    }

    private void DrawEntryRows(List<SessionEntry> entries, int page_start, int row_count)
    {
        if (entries.Count == 0)
        {
            ImGui.TextUnformatted(Language.NothingHereYet);
            return;
        }

        using var clipper = new ListClipper(row_count);
        while (clipper.Step())
        {
            this.EntryPager.ApplyPendingScroll(clipper.ItemsHeight);
            var lastIndex = Math.Min(page_start + clipper.DisplayEnd, entries.Count);
            for (var index = page_start + clipper.DisplayStart; index < lastIndex; index++)
            {
                this.DrawEntry(entries[index]);
            }
        }
    }

    private void DrawEntry(SessionEntry entry)
    {
        var isSelected = this.Config.PanelType == PanelType.Encounter && this.Presenter.SelectedEncounterId == entry.Id;
        var rowMin = ImGui.GetCursorScreenPos();
        if (ImGui.Selectable($"###OverworldEntry_{entry.Id}", isSelected, ImGuiSelectableFlags.None, new Vector2(ScrollingRow.Width(), this.DateLineHeight + DefaultTagLabel.RowHeight)))
        {
            if (isSelected)
            {
                this.Presenter.CloseEncounter();
            }
            else
            {
                this.Presenter.OpenEncounter(entry.Id);
            }
        }

        var menuId = $"###OverworldEntryMenu_{entry.Id}";
        GlassMenu.OpenOnRightClick(menuId);

        var nextRowStart = ImGui.GetCursorScreenPos();
        if (this.ShowsTimeLine)
        {
            ImGui.GetWindowDrawList().AddText(rowMin, ImGui.GetColorU32(ImGuiCol.Text), this.EntryTimeLine(entry));
        }

        ImGui.SetCursorScreenPos(rowMin + new Vector2(0, this.DateLineHeight));
        SessionEntryLabel.Pill(entry);
        ImGui.SetCursorScreenPos(nextRowStart);
        this.DrawEntryMenu(menuId, entry);
    }

    private void DrawEntryMenu(string menu_id, SessionEntry entry)
    {
        using var popup = GlassMenu.Begin(menu_id);
        if (popup.Success)
        {
            if (GlassMenu.Item(Language.Open, FontAwesomeIcon.FolderOpen))
            {
                this.Presenter.OpenEncounter(entry.Id);
            }

            using var disabled = ImRaii.Disabled(ServiceContext.EncounterService.CurrentEncounter?.Id == entry.Id);
            if (GlassMenu.Item(Language.Delete, FontAwesomeIcon.Trash))
            {
                this.DeletePrompt.AskToDelete(Language.DeleteEntryQuestion, () => this.DeleteEntry(entry));
            }
        }
    }

    #endregion

    #region Actions

    public void Invalidate() => this.LoadedAt = 0;

    private void GoToPageOf(ListPager pager, int index)
    {
        if (index >= 0 && !pager.IsOnPage(index, this.Config.EncounterListPageSize))
        {
            pager.GoToItem(index, this.Config.EncounterListPageSize);
        }
    }

    private void DeleteSession(LoginSession session)
    {
        if (LoginSessions.Delete(LoginSessions.OverworldIds(session)) && this.Presenter.SelectedSessionStarted == session.Started)
        {
            this.Presenter.CloseSession();
        }
    }

    private void DeleteEntry(SessionEntry entry_to_delete)
    {
        if (LoginSessions.Delete([entry_to_delete.Id]) && this.Presenter.SelectedEncounterId == entry_to_delete.Id)
        {
            this.Presenter.CloseEncounter();
        }
    }

    #endregion

    #region Loading

    private static string FilterName(OverworldFilter filter)
    {
        return filter switch
        {
            OverworldFilter.Sessions => Language.Sessions,
            OverworldFilter.SRanks => Language.SRankHunts,
            OverworldFilter.ATrains => Language.ATrains,
            OverworldFilter.Fates => FateLabel.AllName,
            OverworldFilter.Locations => Language.Locations,
            OverworldFilter.Interactions => Language.Interactions,
            _ => Language.All,
        };
    }

    private List<SessionEntry> VisibleEntries()
    {
        var search = this.SearchText.Trim();
        var key = $"{this.Config.OverworldFilter}|{search}|{this.LoadedAt}";
        if (key != this.EntriesKey)
        {
            this.EntriesKey = key;
            this.Entries = this.AllSessions.SelectMany(s => s.Entries)
                                           .Where(e => IsShown(e, this.Config.OverworldFilter) && (search.Length == 0 || e.Mentions(search)))
                                           .OrderByDescending(e => e.Created)
                                           .ToList();
        }

        return this.Entries;
    }

    private static bool IsShown(SessionEntry entry, OverworldFilter filter)
    {
        return filter switch
        {
            OverworldFilter.Locations => entry.IsZoneVisit,
            OverworldFilter.Interactions => entry.IsInteraction,
            OverworldFilter.Fates => entry.IsFateFarm,
            OverworldFilter.ATrains => entry.IsHuntTrain && HuntNames.IsTrain(entry.Name),
            OverworldFilter.SRanks => entry.IsHuntTrain && !HuntNames.IsTrain(entry.Name),
            _ => entry.IsOverworld,
        };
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
        return this.Config.EncounterTimeDisplay == EncounterTimeDisplay.TimeAgo ? created.ToTimeAgo() : EncounterFormat.LocalTime(created);
    }

    #endregion
}
