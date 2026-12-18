namespace HaveWeMet.Infrastructure;

public static class JobListSql
{
    #region Fields

    public const string Append = "job_ids = CASE WHEN job_ids = '' THEN job_id || ',' || @job ELSE job_ids || ',' || @job END";
    public const string IsNew = "((job_ids = '' AND job_id != @job) OR (job_ids != '' AND (',' || job_ids || ',') NOT LIKE ('%,' || @job || ',%')))";

    #endregion
}
