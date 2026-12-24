using System.Collections.Generic;
using System.Linq;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class JobRoleLookup
{
    #region Fields

    private const byte TankRole = 1;
    private const byte MeleeRole = 2;
    private const byte RangedRole = 3;
    private const byte HealerRole = 4;
    private const byte IntelligenceStat = 4;

    #endregion

    #region Properties

    public static JobRole[] DisplayOrder { get; } = [JobRole.Tank, JobRole.Healer, JobRole.Melee, JobRole.Caster, JobRole.PhysicalRanged];

    private static Dictionary<uint, uint> JobByBaseClass { get; } = LoadJobsByBaseClass();

    private static Dictionary<uint, JobRole> RoleByJob { get; } = LoadRoles();

    #endregion

    #region Answers

    public static string NameOf(JobRole role)
    {
        return role switch
        {
            JobRole.Tank => Language.TankRole,
            JobRole.Healer => Language.HealerRole,
            JobRole.Melee => Language.MeleeRole,
            JobRole.Caster => Language.CasterRole,
            JobRole.PhysicalRanged => Language.PhysicalRangedRole,
            _ => string.Empty,
        };
    }

    public static uint ResolveJob(uint class_job_id) => JobByBaseClass.GetValueOrDefault(class_job_id, class_job_id);

    public static JobRole? RoleOf(uint class_job_id) => RoleByJob.TryGetValue(ResolveJob(class_job_id), out var role) ? role : null;

    public static string CodeOf(uint class_job_id) => Sheets.JobLookup.TryGetValue(class_job_id, out var job) ? job.Code : class_job_id.ToString();

    #endregion

    #region Loading

    private static Dictionary<uint, uint> LoadJobsByBaseClass()
    {
        // Arcanist leads to two jobs, and it counts as the one with its own role.
        return Sheets.ClassJobSheet.Where(c => c.Role != 0 && c.JobIndex == 0)
                                   .Select(c => (ClassId: c.RowId, JobId: Sheets.ClassJobSheet.FirstOrDefault(j => j.JobIndex != 0 && j.ClassJobParent.RowId == c.RowId && j.Role == c.Role).RowId))
                                   .Where(c => c.JobId != 0)
                                   .ToDictionary(c => c.ClassId, c => c.JobId);
    }

    private static Dictionary<uint, JobRole> LoadRoles()
    {
        return Sheets.ClassJobSheet.Select(j => (JobId: j.RowId, Role: RoleIn(j)))
                                   .Where(j => j.Role != null)
                                   .ToDictionary(j => j.JobId, j => j.Role!.Value);
    }

    private static JobRole? RoleIn(ClassJob class_job)
    {
        return class_job.Role switch
        {
            TankRole => JobRole.Tank,
            HealerRole => JobRole.Healer,
            MeleeRole => JobRole.Melee,
            RangedRole => class_job.PrimaryStat == IntelligenceStat ? JobRole.Caster : JobRole.PhysicalRanged,
            _ => null,
        };
    }

    #endregion
}

public enum JobRole
{
    Tank,
    Healer,
    Melee,
    Caster,
    PhysicalRanged,
}
