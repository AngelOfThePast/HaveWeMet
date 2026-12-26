using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace HaveWeMet;

public class DeepDungeonService
{
    #region Fields

    private const long PartyWaitMilliseconds = 30000;

    #endregion

    #region Properties

    private Lock RunLock { get; } = new();
    private int EncounterId { get; set; }
    private long EnteredAt { get; set; }
    private bool HasLooked { get; set; }
    private bool HasMarkedOngoing { get; set; }
    private bool IsCompleted { get; set; }
    private bool HasFailed { get; set; }
    private int SaveId { get; set; }
    private int FloorSetId { get; set; }
    private string? EnteredPoms { get; set; }
    private DeepDungeonFrame? LastFrame { get; set; }

    private static DeepDungeonSaveRepository Saves => RepositoryContext.DeepDungeonSaveRepository;

    #endregion

    #region Update

    public void Sync(DeepDungeonFrame? frame)
    {
        lock (this.RunLock)
        {
            var currentEncounter = ServiceContext.EncounterService.CurrentEncounter;
            var encounterId = currentEncounter?.Id ?? 0;
            if (frame != null && encounterId != this.EncounterId)
            {
                this.StartRun(encounterId);
            }

            if (frame == null || currentEncounter == null || encounterId == 0)
            {
                return;
            }

            var openFloorSetId = ServiceContext.FieldOpService.OpenFloorSetId;
            this.FloorSetId = openFloorSetId == 0 ? this.FloorSetId : openFloorSetId;
            if (this.LastFrame != null && this.LastFrame.Poms != frame.Poms)
            {
                Log($"Poms changed in {DescribeSet(frame.Set)}: {this.LastFrame.Poms} -> {frame.Poms}.");
            }

            var isNextSet = this.LastFrame != null && this.LastFrame.Set.Index != frame.Set.Index;
            this.IsCompleted = this.IsCompleted && !isNextSet;
            this.LastFrame = frame;
            this.EnteredPoms ??= frame.Poms;
            var isReadyToLook = frame.IsPartyLoaded || Now() - this.EnteredAt >= PartyWaitMilliseconds;
            if (!this.HasLooked && isReadyToLook)
            {
                this.LookForSave(frame);
            }

            if (this.HasLooked)
            {
                this.RecordFloor(frame.Floor);
            }
        }
    }

    private void StartRun(int encounter_id)
    {
        this.EncounterId = encounter_id;
        this.EnteredAt = Now();
        this.HasLooked = false;
        this.HasMarkedOngoing = false;
        this.IsCompleted = false;
        this.HasFailed = false;
        this.SaveId = 0;
        this.FloorSetId = 0;
        this.EnteredPoms = null;
        this.LastFrame = null;
    }

    private static long Now() => Clock.Now;

    private void RecordFloor(int floor)
    {
        var run = ServiceContext.EncounterService.CurrentEncounter;
        if (run == null)
        {
            return;
        }

        var floorReached = DeepDungeonRun.FloorReached(run) ?? 0;
        if (floor > floorReached || !this.HasMarkedOngoing)
        {
            DeepDungeonRun.SetFloorReached(run, Math.Max(floor, floorReached));
            if (!this.HasMarkedOngoing)
            {
                DeepDungeonRun.SetStatus(run, DeepDungeonRunStatus.Ongoing);
            }

            this.HasMarkedOngoing = true;
            EncounterService.UpdateEncounter(run);
        }
    }

    public void LeaveSet() => this.FailSet("Left");

    public void RecordWipe() => this.FailSet("Wiped in");

    private void FailSet(string failure)
    {
        lock (this.RunLock)
        {
            var frame = this.LastFrame;
            if (frame == null || this.IsCompleted || this.HasFailed)
            {
                return;
            }

            if (!this.HasLooked)
            {
                this.LookForSave(frame);
            }

            this.HasFailed = true;
            this.MarkOpenFloorSet(RepositoryContext.EncounterEventRepository.MarkWiped);
            this.SetRunStatus(DeepDungeonRunStatus.FloorWipe);
            if (!frame.Set.IsRecoverable && this.SaveId != 0)
            {
                Saves.Deactivate(this.SaveId);
            }

            var saveOutcome = this.SaveId == 0 ? "the run ends here" : $"save {this.SaveId} can't be continued";
            var outcome = frame.Set.IsRecoverable ? "the run can still continue from its last cleared set" : saveOutcome;
            Log($"{failure} {DescribeSet(frame.Set)} before clearing it, so it's a floor wipe and {outcome}.");
        }
    }

    public void CompleteSet()
    {
        lock (this.RunLock)
        {
            var frame = this.LastFrame;
            if (frame == null || this.IsCompleted)
            {
                return;
            }

            if (!this.HasLooked)
            {
                this.LookForSave(frame);
            }

            this.IsCompleted = true;
            this.MarkOpenFloorSet(RepositoryContext.EncounterEventRepository.MarkCleared);
            if (DeepDungeonSets.IsFinalSet(CurrentPlace.TerritoryId))
            {
                this.SetRunStatus(DeepDungeonRunStatus.Cleared);
            }

            if (this.SaveId == 0)
            {
                this.SaveId = Saves.CreateSave(this.EncounterId, frame.YourContentId, frame.Set.DeepDungeonId, frame.Set.Index, frame.Party, frame.Poms);
            }
            else
            {
                Saves.RecordCompletion(this.SaveId, frame.Set.Index, frame.Party, frame.Poms);
            }

            Log($"Completed {DescribeSet(frame.Set)} on save {this.SaveId} (party {frame.Party}, poms {frame.Poms}).");
        }
    }

    private void LookForSave(DeepDungeonFrame frame)
    {
        this.HasLooked = true;
        var set = frame.Set;

        var poms = this.EnteredPoms ?? frame.Poms;
        var candidates = Saves.FindCandidates(frame.YourContentId, frame.Set.DeepDungeonId, frame.Set.PreviousIndex, frame.Party);
        var save = candidates.FirstOrDefault(s => s.EncounterId == this.EncounterId) ??
                   candidates.FirstOrDefault(s => s.Poms == poms) ??
                   candidates.FirstOrDefault(s => DeepDungeonPoms.IsCloseTo(poms, s.Poms));

        if (save == null)
        {
            Log($"Entered {DescribeSet(set)}; no save matched (party {frame.Party}, poms on entry {this.EnteredPoms}), so a new run starts when this set is completed.");
            return;
        }

        this.SaveId = save.Id;
        this.JoinRun(save);
        Log($"Entered {DescribeSet(set)}; continuing save {this.SaveId} in encounter {this.EncounterId} (poms on entry {this.EnteredPoms}, saved {save.Poms}).");
    }

    private void JoinRun(DeepDungeonSave save)
    {
        if (EncounterService.GetEncounter(save.EncounterId) == null)
        {
            Saves.SetEncounter(save.Id, this.EncounterId);
            return;
        }

        ServiceContext.EncounterService.FoldInto(save.EncounterId);
        this.EncounterId = save.EncounterId;
        ServiceContext.FieldOpService.MoveOpenEvent(this.EncounterId);
    }

    private static string DescribeSet(DeepDungeonSet set)
    {
        return $"{DeepDungeonSets.Name(set.DeepDungeonId)} ({set.FloorRange})";
    }

    private void SetRunStatus(DeepDungeonRunStatus status)
    {
        var currentEncounter = ServiceContext.EncounterService.CurrentEncounter;
        var run = currentEncounter?.Id == this.EncounterId ? currentEncounter : EncounterService.GetEncounter(this.EncounterId);
        if (run != null)
        {
            DeepDungeonRun.SetStatus(run, status);
            EncounterService.UpdateEncounter(run);
        }
    }

    private void MarkOpenFloorSet(Action<int> mark)
    {
        if (this.FloorSetId != 0)
        {
            mark(this.FloorSetId);
        }
    }

    public void ReconcileSaves(ulong content_id, uint deep_dungeon_id, List<SaveSlot> slots)
    {
        lock (this.RunLock)
        {
            var goneSaves = Saves.GetActiveSaves(content_id, deep_dungeon_id).Where(s => !slots.Any(l => IsShownIn(s, l)));
            foreach (var save in goneSaves)
            {
                Abandon(save);
            }
        }
    }

    public void AbandonSlot(ulong content_id, uint deep_dungeon_id, SaveSlot slot)
    {
        lock (this.RunLock)
        {
            var savesInSlot = Saves.GetActiveSaves(content_id, deep_dungeon_id).Where(s => IsShownIn(s, slot));
            foreach (var save in savesInSlot)
            {
                Abandon(save);
            }
        }
    }

    private static bool IsShownIn(DeepDungeonSave save, SaveSlot slot)
    {
        return save.LastSet == slot.LastSet && DeepDungeonReader.PartyJobs(save.Party).SetEquals(slot.JobIds);
    }

    private static void Abandon(DeepDungeonSave save)
    {
        Saves.Deactivate(save.Id);
        var run = EncounterService.GetEncounter(save.EncounterId);
        if (run != null && DeepDungeonRun.Status(run) != DeepDungeonRunStatus.Cleared)
        {
            DeepDungeonRun.SetStatus(run, DeepDungeonRunStatus.Abandoned);
            EncounterService.UpdateEncounter(run);
        }

        Log($"Save {save.Id} was deleted from the save menu, so its run in encounter {save.EncounterId} was abandoned.");
    }

    private static void Log(string message) => Plugin.PluginLog.Debug($"[Deep Dungeon] {message}");

    #endregion
}
