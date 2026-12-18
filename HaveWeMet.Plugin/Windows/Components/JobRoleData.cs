using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public enum JobRole
{
    Tank,
    Healer,
    Melee,
    Caster,
    PhysicalRanged,
}

public static class JobRoleData
{
    #region Fields

    public static readonly JobRole[] DisplayOrder =
        [JobRole.Tank, JobRole.Healer, JobRole.Melee, JobRole.Caster, JobRole.PhysicalRanged];
    private static readonly Dictionary<uint, uint> JobByBaseClass = new()
    {
        [JobId.Gladiator] = JobId.Paladin,
        [JobId.Pugilist] = JobId.Monk,
        [JobId.Marauder] = JobId.Warrior,
        [JobId.Lancer] = JobId.Dragoon,
        [JobId.Archer] = JobId.Bard,
        [JobId.Conjurer] = JobId.WhiteMage,
        [JobId.Thaumaturge] = JobId.BlackMage,
        [JobId.Arcanist] = JobId.Summoner,
        [JobId.Rogue] = JobId.Ninja,
    };
    private static readonly Dictionary<JobRole, uint[]> JobsByRole = new()
    {
        [JobRole.Tank] = [JobId.Paladin, JobId.Warrior, JobId.DarkKnight, JobId.Gunbreaker],
        [JobRole.Healer] = [JobId.WhiteMage, JobId.Scholar, JobId.Astrologian, JobId.Sage],
        [JobRole.Melee] = [JobId.Monk, JobId.Dragoon, JobId.Ninja, JobId.Samurai, JobId.Reaper, JobId.Viper, JobId.Beastmaster],
        [JobRole.Caster] = [JobId.BlackMage, JobId.Summoner, JobId.RedMage, JobId.BlueMage, JobId.Pictomancer],
        [JobRole.PhysicalRanged] = [JobId.Bard, JobId.Machinist, JobId.Dancer],
    };
    private static readonly Dictionary<uint, JobRole> RoleByJob = JobsByRole
        .SelectMany(entry => entry.Value.Select(jobId => (jobId, role: entry.Key)))
        .ToDictionary(pair => pair.jobId, pair => pair.role);

    #endregion

    #region Methods

    public static string NameOf(JobRole role)
    {
        return role switch
        {
            JobRole.Tank => "Tank",
            JobRole.Healer => "Healer",
            JobRole.Melee => "Melee",
            JobRole.Caster => "Caster",
            JobRole.PhysicalRanged => "Phys Ranged",
            _ => string.Empty,
        };
    }

    public static uint ResolveJob(uint class_job_id) => JobByBaseClass.GetValueOrDefault(class_job_id, class_job_id);

    public static JobRole? RoleOf(uint class_job_id)
    {
        return RoleByJob.TryGetValue(ResolveJob(class_job_id), out var role) ? role : null;
    }

    public static string CodeOf(uint class_job_id)
    {
        return Sheets.ClassJobs.TryGetValue(class_job_id, out var job) ? job.Code : class_job_id.ToString();
    }

    #endregion

    #region Nested Classes

    private static class JobId
    {
        #region Fields

        public const uint Gladiator = 1;
        public const uint Pugilist = 2;
        public const uint Marauder = 3;
        public const uint Lancer = 4;
        public const uint Archer = 5;
        public const uint Conjurer = 6;
        public const uint Thaumaturge = 7;
        public const uint Paladin = 19;
        public const uint Monk = 20;
        public const uint Warrior = 21;
        public const uint Dragoon = 22;
        public const uint Bard = 23;
        public const uint WhiteMage = 24;
        public const uint BlackMage = 25;
        public const uint Arcanist = 26;
        public const uint Summoner = 27;
        public const uint Scholar = 28;
        public const uint Rogue = 29;
        public const uint Ninja = 30;
        public const uint Machinist = 31;
        public const uint DarkKnight = 32;
        public const uint Astrologian = 33;
        public const uint Samurai = 34;
        public const uint RedMage = 35;
        public const uint BlueMage = 36;
        public const uint Gunbreaker = 37;
        public const uint Dancer = 38;
        public const uint Reaper = 39;
        public const uint Sage = 40;
        public const uint Viper = 41;
        public const uint Pictomancer = 42;
        public const uint Beastmaster = 43;

        #endregion
    }

    #endregion
}
