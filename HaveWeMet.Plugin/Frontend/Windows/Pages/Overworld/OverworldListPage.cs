using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public class OverworldListPage : ListPageBase
{
    #region Fields

    private const long ReloadIntervalMs = 30000;
    private const int MaxSearchLength = 200;
    private string SearchText = string.Empty;

    #endregion

    #region Properties

    private static OverworldFilter[] FilterOrder { get; } = [OverworldFilter.All, OverworldFilter.Sessions, OverworldFilter.SRanks, OverworldFilter.ATrains, OverworldFilter.Fates, OverworldFilter.Locations, OverworldFilter.Interactions];
    private int LoadedVersion { get; set; } = -1;
    private List<LoginSession> AllSessions { get; set; } = [];
    private long LoadedAt { get; set; }
    private List<SessionEntry> Entries { get; set; } = [];
    private string EntriesKey { get; set; } = string.Empty;
    private ScrollingList<LoginSession> SessionRows { get; }
    private ScrollingList<SessionEntry> EntryRows { get; }
    private string PagedQuery { get; set; } = string.Empty;
    private long LastShownSession { get; set; }
    private int LastShownEntryId { get; set; }

    public override MainListMode Mode => MainListMode.Overworld;

    private bool ShowsTimeLine => this.Config.EncounterTimeDisplay != EncounterTimeDisplay.Hidden;

    private float DateLineHeight => this.ShowsTimeLine ? LineHeight : 0f;

    private static float LineHeight => ImGui.GetTextLineHeight() + ImGui.GetStyle().ItemSpacing.Y;

    #endregion

    #region Constructors

    public OverworldListPage(IMainPresenter presenter) : base(presenter, "##OverworldListDeletePrompt")
    {
        this.SessionRows = new ScrollingList<LoginSession>("###SessionList", new ScrollingListRow<LoginSession>(s => $"{s.Started}", this.IsOpen, SessionHeight, DrawSession, this.ToggleOpen, this.DrawSessionMenu));
        this.EntryRows = new ScrollingList<SessionEntry>("###OverworldEntryList", new ScrollingListRow<SessionEntry>(e => $"{e.Id}", this.IsOpen, e => this.DateLineHeight + RowText.Height, this.DrawEntry, this.ToggleOpen, this.DrawEntryMenu));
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
            this.SessionRows.Pager.GoToFirstPage();
            this.EntryRows.Pager.GoToFirstPage();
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
            this.SessionRows.Pager.ShowItem(sessions.FindIndex(s => s.Started == selectedSession), this.Config.EncounterListPageSize);
        }

        this.SessionRows.Draw(sessions, this.Config.EncounterListPageSize, Language.NoSessions);
    }

    private static void DrawSession(LoginSession session)
    {
        var rowMin = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddText(rowMin, ImGui.GetColorU32(ImGuiCol.Text), SessionFormat.Title(session));
        if (!SessionFormat.IsCurrent(session))
        {
            drawList.AddText(rowMin + new Vector2(0, LineHeight), ImGui.GetColorU32(ImGuiCol.TextDisabled), SessionFormat.Length(session));
        }
    }

    private void DrawSessionMenu(LoginSession session)
    {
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
            this.EntryRows.Pager.ShowItem(entries.FindIndex(e => e.Id == selectedId), this.Config.EncounterListPageSize);
        }

        this.EntryRows.Draw(entries, this.Config.EncounterListPageSize, Language.NothingHereYet);
    }

    private void DrawEntry(SessionEntry entry)
    {
        var rowMin = ImGui.GetCursorScreenPos();
        if (this.ShowsTimeLine)
        {
            ImGui.GetWindowDrawList().AddText(rowMin, ImGui.GetColorU32(ImGuiCol.Text), this.EntryTimeLine(entry));
        }

        ImGui.SetCursorScreenPos(rowMin + new Vector2(0, this.DateLineHeight));
        SessionEntryLabel.Pill(entry);
    }

    private void DrawEntryMenu(SessionEntry entry)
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

    #endregion

    #region Layout

    private static float SessionHeight(LoginSession session)
    {
        return LineHeight * (SessionFormat.IsCurrent(session) ? 1 : 2);
    }

    #endregion

    #region Actions

    public override void Invalidate() => this.LoadedAt = 0;

    private void ToggleOpen(LoginSession session)
    {
        if (this.IsOpen(session))
        {
            this.Presenter.CloseSession();
        }
        else
        {
            this.Presenter.OpenSession(session.Started);
        }
    }

    private void ToggleOpen(SessionEntry entry)
    {
        if (this.IsOpen(entry))
        {
            this.Presenter.CloseEncounter();
        }
        else
        {
            this.Presenter.OpenEncounter(entry.Id);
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

    #region Answers

    private bool IsOpen(LoginSession session)
    {
        return this.Config.PanelType == PanelType.Session && this.Presenter.SelectedSessionStarted == session.Started;
    }

    private bool IsOpen(SessionEntry entry)
    {
        return this.Config.PanelType == PanelType.Encounter && this.Presenter.SelectedEncounterId == entry.Id;
    }

    #endregion
}
