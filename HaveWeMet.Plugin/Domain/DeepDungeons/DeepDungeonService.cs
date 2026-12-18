using System;
using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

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
        lock (Gate)
        {
            if (frame == null)
            {
                return;
            }

            var encounterId = ServiceContext.EncounterService.CurrentEncounter?.Id ?? 0;
            if (encounterId != EncounterId)
            {
                Reset(encounterId);
            }

            if (encounterId == 0)
            {
                return;
            }

            if (ServiceContext.FieldOpService.OpenFloorSetId is var floorSetId and not 0)
            {
                FloorSetId = floorSetId;
            }

            LogPomChange(frame);
            if (IsNextSet(frame))
            {
                IsCompleted = false;
            }

            LastFrame = frame;
            EnteredPoms ??= frame.Poms;
            if (!HasLooked && IsReadyToLook(frame))
            {
                LookForSave(frame);
            }

            if (HasLooked)
            {
                RecordProgress(frame);
            }
        }
    }

    public void LeaveSet() => FailSet("Left");

    public void RecordWipe() => FailSet("Wiped in");

    public void CompleteSet()
    {
        lock (Gate)
        {
            if (LastFrame is not { } frame || IsCompleted)
            {
                return;
            }

            if (!HasLooked)
            {
                LookForSave(frame);
            }

            IsCompleted = true;
            MarkOpenFloorSet(RepositoryContext.EncounterEventRepository.MarkCleared);
            if (DeepDungeonSets.IsFinalSet((uint)Plugin.ClientStateHandler.TerritoryType))
            {
                SetRunStatus(RunStatus.Cleared);
            }

            if (SaveId == 0)
            {
                StartSave(frame);
            }
            else
            {
                Saves.RecordCompletion(SaveId, frame.Set.Index, frame.Party, frame.Poms);
            }

            Log($"Completed {DescribeSet(frame.Set)} on save {SaveId} (party {frame.Party}, poms {frame.Poms}).");
        }
    }

    public void ReconcileSaves(ulong contentId, uint deepDungeonId, List<SaveSlot> slots)
    {
        lock (Gate)
        {
            foreach (var save in Saves.GetActiveSaves(contentId, deepDungeonId).Where(save => !slots.Any(slot => IsShownIn(save, slot))))
            {
                Abandon(save);
            }
        }
    }

    public void AbandonSlot(ulong contentId, uint deepDungeonId, SaveSlot slot)
    {
        lock (Gate)
        {
            foreach (var save in Saves.GetActiveSaves(contentId, deepDungeonId).Where(save => IsShownIn(save, slot)))
            {
                Abandon(save);
            }
        }
    }

    private void FailSet(string how)
    {
        lock (Gate)
        {
            if (LastFrame is not { } frame || IsCompleted || HasFailed)
            {
                return;
            }

            if (!HasLooked)
            {
                LookForSave(frame);
            }

            HasFailed = true;
            MarkOpenFloorSet(RepositoryContext.EncounterEventRepository.MarkWiped);
            SetRunStatus(RunStatus.FloorWipe);
            if (!frame.Set.IsRecoverable && SaveId != 0)
            {
                Saves.Deactivate(SaveId);
            }

            var outcome = frame.Set.IsRecoverable ? "the run can still continue from its last cleared set"
                : SaveId == 0 ? "the run ends here" : $"save {SaveId} can't be continued";
            Log($"{how} {DescribeSet(frame.Set)} before clearing it, so it's a floor wipe and {outcome}.");
        }
    }

    private void Reset(int encounterId)
    {
        EncounterId = encounterId;
        EnteredAt = Now();
        HasLooked = false;
        HasMarkedOngoing = false;
        IsCompleted = false;
        HasFailed = false;
        SaveId = 0;
        FloorSetId = 0;
        EnteredPoms = null;
        LastFrame = null;
    }

    private bool IsNextSet(DeepDungeonFrame frame) => LastFrame is { } last && frame.Set.Index != last.Set.Index;

    private bool IsReadyToLook(DeepDungeonFrame frame) =>
        frame.IsPartyLoaded || Now() - EnteredAt >= PartyWaitMilliseconds;

    private void LookForSave(DeepDungeonFrame frame)
    {
        HasLooked = true;
        var set = frame.Set;
        var save = MatchingSave(frame);
        if (save == null)
        {
            Log($"Entered {DescribeSet(set)}; no save matched (party {frame.Party}, poms on entry {EnteredPoms}), so a new run starts when this set is completed.");
            return;
        }

        SaveId = save.Id;
        JoinRun(save);
        Log($"Entered {DescribeSet(set)}; continuing save {SaveId} in encounter {EncounterId} (poms on entry {EnteredPoms}, saved {save.Poms}).");
    }

    private void RecordProgress(DeepDungeonFrame frame)
    {
        if (ServiceContext.EncounterService.CurrentEncounter is not { } run)
        {
            return;
        }

        var isNewFloor = frame.Floor > (DeepDungeonRun.FloorReached(run) ?? 0);
        if (!isNewFloor && HasMarkedOngoing)
        {
            return;
        }

        if (isNewFloor)
        {
            DeepDungeonRun.SetFloorReached(run, frame.Floor);
        }

        if (!HasMarkedOngoing)
        {
            DeepDungeonRun.SetStatus(run, RunStatus.Ongoing);
        }

        HasMarkedOngoing = true;
        EncounterService.UpdateEncounter(run);
    }

    private void SetRunStatus(RunStatus status)
    {
        if (RunEncounter() is not { } run)
        {
            return;
        }

        DeepDungeonRun.SetStatus(run, status);
        EncounterService.UpdateEncounter(run);
    }

    private Encounter? RunEncounter() =>
        ServiceContext.EncounterService.CurrentEncounter is { } current && current.Id == EncounterId ? current : EncounterService.GetEncounter(EncounterId);

    private void JoinRun(DeepDungeonSave save)
    {
        if (save.EncounterId == 0)
        {
            Saves.SetEncounter(save.Id, EncounterId);
            return;
        }

        ServiceContext.EncounterService.FoldInto(save.EncounterId);
        EncounterId = save.EncounterId;
        ServiceContext.FieldOpService.MoveOpenEvent(EncounterId);
    }

    private static bool IsShownIn(DeepDungeonSave save, SaveSlot slot) =>
        save.LastSet == slot.LastSet && DeepDungeonReader.PartyJobs(save.Party).SetEquals(slot.JobIds);

    private static void Abandon(DeepDungeonSave save)
    {
        Saves.Deactivate(save.Id);
        if (EncounterService.GetEncounter(save.EncounterId) is { } run && DeepDungeonRun.Status(run) != RunStatus.Cleared)
        {
            DeepDungeonRun.SetStatus(run, RunStatus.Abandoned);
            EncounterService.UpdateEncounter(run);
        }

        Log($"Save {save.Id} was deleted from the save menu, so its run in encounter {save.EncounterId} was abandoned.");
    }

    private void MarkOpenFloorSet(Action<int> mark)
    {
        if (FloorSetId != 0)
        {
            mark(FloorSetId);
        }
    }

    private DeepDungeonSave? MatchingSave(DeepDungeonFrame frame)
    {
        var poms = EnteredPoms ?? frame.Poms;
        var candidates = Saves.FindCandidates(frame.YourContentId, frame.Set.DeepDungeonId, frame.Set.PreviousIndex, frame.Party);
        return candidates.FirstOrDefault(save => save.EncounterId == EncounterId)
            ?? candidates.FirstOrDefault(save => save.Poms == poms) ?? candidates.FirstOrDefault(save => DeepDungeonPoms.IsCloseTo(poms, save.Poms));
    }

    private void StartSave(DeepDungeonFrame frame)
    {
        SaveId = Saves.CreateSave(EncounterId, frame.YourContentId, frame.Set.DeepDungeonId, frame.Set.Index, frame.Party, frame.Poms);
    }

    private void LogPomChange(DeepDungeonFrame frame)
    {
        if (LastFrame is { } last && last.Poms != frame.Poms)
        {
            Log($"Poms changed in {DescribeSet(frame.Set)}: {last.Poms} -> {frame.Poms}.");
        }
    }

    private static string DescribeSet(DeepDungeonSet set) => $"{DeepDungeonSets.Name(set.DeepDungeonId)} ({set.FloorRange})";

    private static void Log(string message) => Plugin.PluginLog.Information($"[Deep Dungeon] {message}");

    private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    #endregion
}
