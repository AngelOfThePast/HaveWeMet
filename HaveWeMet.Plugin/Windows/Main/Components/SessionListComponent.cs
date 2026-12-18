using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using HaveWeMet.Domain;
using HaveWeMet.Extensions;
using HaveWeMet.Models;
using HaveWeMet.Infrastructure;
using HaveWeMet.Windows.Helpers;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Main.Presenters;

namespace HaveWeMet.Windows.Main.Components;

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

    private bool ShowsTimeLine => Config.EncounterTimeDisplay != EncounterTimeDisplay.Hidden;

    private float DateLineHeight => ShowsTimeLine ? ImGui.GetTextLineHeight() + ImGui.GetStyle().ItemSpacing.Y : 0f;

    #endregion

    #region Constructors

    public SessionListComponent(IMainPresenter presenter) => Presenter = presenter;

    #endregion

    #region Methods

    public void Invalidate() => LoadedAt = 0;

    public override void Draw()
    {
        DeletePrompt.Draw();
        ReloadWhenStale();
        DrawFilterCombo();
        DrawSearchBox();
        GoToFirstPageWhenChanged();
        if (Config.OverworldFilter == OverworldFilter.Sessions)
        {
            DrawSessions(VisibleSessions());
        }
        else
        {
            DrawEntries(VisibleEntries());
        }
    }

    private void GoToFirstPageWhenChanged()
    {
        var query = $"{Config.OverworldFilter}|{SearchText.Trim()}";
        if (query == PagedQuery)
        {
            return;
        }

        PagedQuery = query;
        SessionPager.GoToFirstPage();
        EntryPager.GoToFirstPage();
    }

    private void ShowSelectedSession(List<LoginSession> sessions)
    {
        var selected = Presenter.SelectedSessionStarted;
        if (selected == LastShownSession)
        {
            return;
        }

        LastShownSession = selected;
        GoToPageOf(SessionPager, sessions.FindIndex(session => session.Started == selected));
    }

    private void ShowSelectedEntry(List<SessionEntry> entries)
    {
        var selectedId = Presenter.SelectedEncounterId;
        if (selectedId == LastShownEntryId)
        {
            return;
        }

        LastShownEntryId = selectedId;
        GoToPageOf(EntryPager, entries.FindIndex(entry => entry.Id == selectedId));
    }

    private void GoToPageOf(ListPager pager, int index)
    {
        if (index >= 0 && !pager.IsOnPage(index, Config.EncounterListPageSize))
        {
            pager.GoToItem(index, Config.EncounterListPageSize);
        }
    }

    private void ReloadWhenStale()
    {
        if (LoadedAt != 0 && LoadedVersion == LoginSessions.Version && Environment.TickCount64 - LoadedAt < ReloadIntervalMs)
        {
            return;
        }

        LoadedAt = Environment.TickCount64;
        LoadedVersion = LoginSessions.Version;
        AllSessions = LoginSessions.Load();
    }

    private List<LoginSession> VisibleSessions()
    {
        var search = SearchText.Trim();
        return search.Length == 0 ? AllSessions : AllSessions.Where(session => session.Mentions(search)).ToList();
    }

    private void DrawSearchBox()
    {
        if (!Config.ShowEncounterSearchBox)
        {
            return;
        }

        ImGui.SetNextItemWidth(-1);
        Helper.GlassSearch("###SessionList_Search", SearchPlacesHint, ref SearchText, MaxSearchLength);
    }

    private void DrawFilterCombo()
    {
        var labels = FilterLabels.Values.ToArray();
        var filters = FilterLabels.Keys.ToList();
        var selected = Math.Max(filters.IndexOf(Config.OverworldFilter), 0);
        if (!Helper.PlainCombo("###OverworldList_Filter", ref selected, labels))
        {
            return;
        }

        Config.OverworldFilter = filters[selected];
        ServiceContext.ConfigService.SaveConfig(Config);
    }

    private List<SessionEntry> VisibleEntries()
    {
        var search = SearchText.Trim();
        var key = $"{Config.OverworldFilter}|{search}|{LoadedAt}";
        if (key == EntriesKey)
        {
            return Entries;
        }

        EntriesKey = key;
        Entries = AllSessions.SelectMany(session => session.Entries)
            .Where(entry => IsShown(entry, Config.OverworldFilter))
            .Where(entry => search.Length == 0 || entry.Mentions(search))
            .OrderByDescending(entry => entry.Created)
            .ToList();
        return Entries;
    }

    private static bool IsShown(SessionEntry entry, OverworldFilter filter) => filter switch
    {
        OverworldFilter.Locations => entry.IsZoneVisit,
        OverworldFilter.Interactions => entry.IsInteraction,
        OverworldFilter.Fates => entry.IsFateFarm,
        OverworldFilter.ATrains => entry.IsHuntTrain && HuntNames.IsTrain(entry.Name),
        OverworldFilter.SRanks => entry.IsHuntTrain && !HuntNames.IsTrain(entry.Name),
        _ => entry.IsOverworld,
    };

    private void DrawEntries(List<SessionEntry> entries)
    {
        ShowSelectedEntry(entries);
        EntryPager.DrawList(entries.Count, Config.EncounterListPageSize, (pageStart, rowCount) => DrawEntryRows(entries, pageStart, rowCount));
    }

    private void DrawEntryRows(List<SessionEntry> entries, int pageStart, int rowCount)
    {
        if (entries.Count == 0)
        {
            ImGui.TextUnformatted(NoEntriesLabel);
            return;
        }

        using var clipper = new ListClipper(rowCount);
        while (clipper.Step())
        {
            EntryPager.ApplyPendingScroll(clipper.ItemsHeight);
            for (var index = pageStart + clipper.DisplayStart; index < pageStart + clipper.DisplayEnd && index < entries.Count; index++)
            {
                DrawEntry(entries[index]);
            }
        }
    }

    private void DrawEntry(SessionEntry entry)
    {
        var isSelected = Config.PanelType == PanelType.Encounter && Presenter.SelectedEncounterId == entry.Id;
        var rowMin = ImGui.GetCursorScreenPos();
        if (ImGui.Selectable($"###OverworldEntry_{entry.Id}", isSelected, ImGuiSelectableFlags.None, new Vector2(ScrollingRow.Width(), DateLineHeight + DefaultTagLabel.RowHeight)))
        {
            ToggleOpen(entry, isSelected);
        }

        GlassMenu.OpenOnRightClick(EntryMenuId(entry));

        var nextRowStart = ImGui.GetCursorScreenPos();
        if (ShowsTimeLine)
        {
            ImGui.GetWindowDrawList().AddText(rowMin, ImGui.GetColorU32(ImGuiCol.Text), EntryTimeLine(entry));
        }

        ImGui.SetCursorScreenPos(rowMin + new Vector2(0, DateLineHeight));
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
                Presenter.OpenEncounter(entry.Id);
            }

            using var disabled = ImRaii.Disabled(ServiceContext.EncounterService.CurrentEncounter?.Id == entry.Id);
            if (GlassMenu.Item(DeleteEntryLabel, FontAwesomeIcon.Trash))
            {
                DeletePrompt.AskToDelete(DeleteEntryQuestion, () => this.DeleteEntry(entry));
            }
        }
    }

    private void DeleteEntry(SessionEntry entry)
    {
        if (LoginSessions.Delete([entry.Id]) && Presenter.SelectedEncounterId == entry.Id)
        {
            Presenter.CloseEncounter();
        }
    }

    private void ToggleOpen(SessionEntry entry, bool isSelected)
    {
        if (isSelected)
        {
            Presenter.CloseEncounter();
        }
        else
        {
            Presenter.OpenEncounter(entry.Id);
        }
    }

    private string EntryTimeLine(SessionEntry entry)
    {
        var time = TimeLine(entry.Created);
        if (entry.IsFateFarm)
        {
            return $"{time}  {FateFarms.Summary(entry.Id)}";
        }

        return entry.IsInteraction ? $"{time}  {entry.Place}" : time;
    }

    private string TimeLine(long created) =>
        Config.EncounterTimeDisplay == EncounterTimeDisplay.TimeAgo ? created.ToTimeSpan() : EncounterFormat.LocalTime(created);

    private void DrawSessions(List<LoginSession> sessions)
    {
        ShowSelectedSession(sessions);
        SessionPager.DrawList(sessions.Count, Config.EncounterListPageSize, (pageStart, rowCount) => DrawSessionRows(sessions, pageStart, rowCount));
    }

    private void DrawSessionRows(List<LoginSession> sessions, int pageStart, int rowCount)
    {
        if (sessions.Count == 0)
        {
            ImGui.TextUnformatted(NoSessionsLabel);
            return;
        }

        using var clipper = new ListClipper(rowCount);
        while (clipper.Step())
        {
            SessionPager.ApplyPendingScroll(clipper.ItemsHeight);
            for (var index = pageStart + clipper.DisplayStart; index < pageStart + clipper.DisplayEnd && index < sessions.Count; index++)
            {
                DrawSession(sessions[index]);
            }
        }
    }

    private void DrawSession(LoginSession session)
    {
        var lineHeight = ImGui.GetTextLineHeight() + ImGui.GetStyle().ItemSpacing.Y;
        var rowMin = ImGui.GetCursorScreenPos();
        var isSelected = IsSelected(session);
        var isCurrent = SessionFormat.IsCurrent(session);
        var lineCount = isCurrent ? 1 : 2;
        if (ImGui.Selectable($"###SessionListRow_{session.Started}", isSelected, ImGuiSelectableFlags.None, new Vector2(ScrollingRow.Width(), lineHeight * lineCount)))
        {
            ToggleOpen(session, isSelected);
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
        DrawSessionMenu(session);
    }

    private static string MenuId(LoginSession session) => $"###SessionListMenu_{session.Started}";

    private void DrawSessionMenu(LoginSession session)
    {
        using var popup = GlassMenu.Begin(MenuId(session));
        if (!popup.Success)
        {
            return;
        }

        if (GlassMenu.Item(OpenSessionLabel, FontAwesomeIcon.FolderOpen))
        {
            Presenter.OpenSession(session.Started);
        }

        using var disabled = ImRaii.Disabled(SessionFormat.IsCurrent(session));
        if (GlassMenu.Item(DeleteSessionLabel, FontAwesomeIcon.Trash))
        {
            DeletePrompt.AskToDelete(DeleteSessionQuestion, () => DeleteSession(session));
        }
    }

    private void DeleteSession(LoginSession session)
    {
        if (!LoginSessions.Delete(LoginSessions.OverworldIds(session)))
        {
            return;
        }

        if (Presenter.SelectedSessionStarted == session.Started)
        {
            Presenter.CloseSession();
        }
    }

    private bool IsSelected(LoginSession session) =>
        Config.PanelType == PanelType.Session && Presenter.SelectedSessionStarted == session.Started;

    private void ToggleOpen(LoginSession session, bool isSelected)
    {
        if (isSelected)
        {
            Presenter.CloseSession();
        }
        else
        {
            Presenter.OpenSession(session.Started);
        }
    }

    #endregion
}
