using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public class DeepDungeonService
{
    #region Fields

    private const long PartyWaitMilliseconds = 30000;
    private readonly object Gate = new();
    private int EncounterId;
    private long EnteredAt;
    private bool HasLooked;
    private bool HasMarkedOngoing;
    private bool IsCompleted;
    private bool HasFailed;
    private int SaveId;
    private int FloorSetId;
    private string? EnteredPoms;
    private DeepDungeonFrame? LastFrame;

    #endregion

    #region Properties

    private static DeepDungeonSaveRepository Saves => RepositoryContext.DeepDungeonSaveRepository;

    #endregion

    #region Methods

    public void Sync(DeepDungeonFrame? frame)
    {
        lock (this.Gate)
        {
            if (frame == null)
            {
                return;
            }

            var encounterId = ServiceContext.EncounterService.CurrentEncounter?.Id ?? 0;
            if (encounterId != this.EncounterId)
            {
                this.Reset(encounterId);
            }

            if (encounterId == 0)
            {
                return;
            }

            if (ServiceContext.FieldOpService.OpenFloorSetId is var floorSetId and not 0)
            {
                this.FloorSetId = floorSetId;
            }

            this.LogPomChange(frame);
            if (this.IsNextSet(frame))
            {
                this.IsCompleted = false;
            }

            this.LastFrame = frame;
            this.EnteredPoms ??= frame.Poms;
            if (!this.HasLooked &&
                this.IsReadyToLook(frame))
            {
                this.LookForSave(frame);
            }

            if (this.HasLooked)
            {
                this.RecordProgress(frame);
            }
        }
    }

    public void LeaveSet()
    {
        this.FailSet("Left");
    }

    public void RecordWipe()
    {
        this.FailSet("Wiped in");
    }

    public void CompleteSet()
    {
        lock (this.Gate)
        {
            if (this.LastFrame is not { } frame ||
                this.IsCompleted)
            {
                return;
            }

            if (!this.HasLooked)
            {
                this.LookForSave(frame);
            }

            this.IsCompleted = true;
            this.MarkOpenFloorSet(RepositoryContext.EncounterEventRepository.MarkCleared);
            if (DeepDungeonSets.IsFinalSet((uint)Plugin.ClientStateHandler.TerritoryType))
            {
                this.SetRunStatus(RunStatus.Cleared);
            }

            if (this.SaveId == 0)
            {
                this.StartSave(frame);
            }
            else
            {
                Saves.RecordCompletion(this.SaveId, frame.Set.Index, frame.Party, frame.Poms);
            }

            Log($"Completed {DescribeSet(frame.Set)} on save {this.SaveId} (party {frame.Party}, poms {frame.Poms}).");
        }
    }

    public void ReconcileSaves(ulong content_id, uint deep_dungeon_id, List<SaveSlot> slots)
    {
        lock (this.Gate)
        {
            foreach (var save in Saves.GetActiveSaves(content_id, deep_dungeon_id).Where(s => !slots.Any(slot => IsShownIn(s, slot))))
            {
                Abandon(save);
            }
        }
    }

    public void AbandonSlot(ulong content_id, uint deep_dungeon_id, SaveSlot slot)
    {
        lock (this.Gate)
        {
            foreach (var save in Saves.GetActiveSaves(content_id, deep_dungeon_id).Where(s => IsShownIn(s, slot)))
            {
                Abandon(save);
            }
        }
    }

    private void FailSet(string how)
    {
        lock (this.Gate)
        {
            if (this.LastFrame is not { } frame ||
                this.IsCompleted ||
                this.HasFailed)
            {
                return;
            }

            if (!this.HasLooked)
            {
                this.LookForSave(frame);
            }

            this.HasFailed = true;
            this.MarkOpenFloorSet(RepositoryContext.EncounterEventRepository.MarkWiped);
            this.SetRunStatus(RunStatus.FloorWipe);
            if (!frame.Set.IsRecoverable &&
                this.SaveId != 0)
            {
                Saves.Deactivate(this.SaveId);
            }

            var outcome = frame.Set.IsRecoverable ? "the run can still continue from its last cleared set"
                : this.SaveId == 0 ? "the run ends here" : $"save {this.SaveId} can't be continued";
            Log($"{how} {DescribeSet(frame.Set)} before clearing it, so it's a floor wipe and {outcome}.");
        }
    }

    private void Reset(int encounter_id)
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

    private bool IsNextSet(DeepDungeonFrame frame)
    {
        return this.LastFrame is { } last &&
               frame.Set.Index != last.Set.Index;
    }

    private bool IsReadyToLook(DeepDungeonFrame frame)
    {
        return frame.IsPartyLoaded ||
               Now() - this.EnteredAt >= PartyWaitMilliseconds;
    }

    private void LookForSave(DeepDungeonFrame frame)
    {
        this.HasLooked = true;
        var set = frame.Set;
        var save = this.MatchingSave(frame);
        if (save == null)
        {
            Log($"Entered {DescribeSet(set)}; no save matched (party {frame.Party}, poms on entry {this.EnteredPoms}), so a new run starts when this set is completed.");
            return;
        }

        this.SaveId = save.Id;
        this.JoinRun(save);
        Log($"Entered {DescribeSet(set)}; continuing save {this.SaveId} in encounter {this.EncounterId} (poms on entry {this.EnteredPoms}, saved {save.Poms}).");
    }

    private void RecordProgress(DeepDungeonFrame frame)
    {
        if (ServiceContext.EncounterService.CurrentEncounter is not { } run)
        {
            return;
        }

        var isNewFloor = frame.Floor > (DeepDungeonRun.FloorReached(run) ?? 0);
        if (!isNewFloor &&
            this.HasMarkedOngoing)
        {
            return;
        }

        if (isNewFloor)
        {
            DeepDungeonRun.SetFloorReached(run, frame.Floor);
        }

        if (!this.HasMarkedOngoing)
        {
            DeepDungeonRun.SetStatus(run, RunStatus.Ongoing);
        }

        this.HasMarkedOngoing = true;
        EncounterService.UpdateEncounter(run);
    }

    private void SetRunStatus(RunStatus status)
    {
        if (this.RunEncounter() is not { } run)
        {
            return;
        }

        DeepDungeonRun.SetStatus(run, status);
        EncounterService.UpdateEncounter(run);
    }

    private Encounter? RunEncounter()
    {
        return ServiceContext.EncounterService.CurrentEncounter is { } current &&
               current.Id == this.EncounterId ? current : EncounterService.GetEncounter(this.EncounterId);
    }

    private void JoinRun(DeepDungeonSave save)
    {
        if (save.EncounterId == 0)
        {
            Saves.SetEncounter(save.Id, this.EncounterId);
            return;
        }

        ServiceContext.EncounterService.FoldInto(save.EncounterId);
        this.EncounterId = save.EncounterId;
        ServiceContext.FieldOpService.MoveOpenEvent(this.EncounterId);
    }

    private static bool IsShownIn(DeepDungeonSave save, SaveSlot slot)
    {
        return save.LastSet == slot.LastSet &&
               DeepDungeonReader.PartyJobs(save.Party).SetEquals(slot.JobIds);
    }

    private static void Abandon(DeepDungeonSave save)
    {
        Saves.Deactivate(save.Id);
        if (EncounterService.GetEncounter(save.EncounterId) is { } run &&
            DeepDungeonRun.Status(run) != RunStatus.Cleared)
        {
            DeepDungeonRun.SetStatus(run, RunStatus.Abandoned);
            EncounterService.UpdateEncounter(run);
        }

        Log($"Save {save.Id} was deleted from the save menu, so its run in encounter {save.EncounterId} was abandoned.");
    }

    private void MarkOpenFloorSet(Action<int> mark)
    {
        if (this.FloorSetId != 0)
        {
            mark(this.FloorSetId);
        }
    }

    private DeepDungeonSave? MatchingSave(DeepDungeonFrame frame)
    {
        var poms = this.EnteredPoms ?? frame.Poms;
        var candidates = Saves.FindCandidates(frame.YourContentId, frame.Set.DeepDungeonId, frame.Set.PreviousIndex, frame.Party);
        return candidates.FirstOrDefault(s => s.EncounterId == this.EncounterId)
            ?? candidates.FirstOrDefault(s => s.Poms == poms) ?? candidates.FirstOrDefault(s => DeepDungeonPoms.IsCloseTo(poms, s.Poms));
    }

    private void StartSave(DeepDungeonFrame frame)
    {
        this.SaveId = Saves.CreateSave(this.EncounterId, frame.YourContentId, frame.Set.DeepDungeonId, frame.Set.Index, frame.Party, frame.Poms);
    }

    private void LogPomChange(DeepDungeonFrame frame)
    {
        if (this.LastFrame is { } last &&
            last.Poms != frame.Poms)
        {
            Log($"Poms changed in {DescribeSet(frame.Set)}: {last.Poms} -> {frame.Poms}.");
        }
    }

    private static string DescribeSet(DeepDungeonSet set)
    {
        return $"{DeepDungeonSets.Name(set.DeepDungeonId)} ({set.FloorRange})";
    }

    private static void Log(string message)
    {
        Plugin.PluginLog.Information($"[Deep Dungeon] {message}");
    }

    private static long Now()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    #endregion
}
