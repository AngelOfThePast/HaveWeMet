using FluentMigrator;

namespace HaveWeMet;

[Migration(20261208120000)]
public class M015_YourEncounterJobs : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        this.Alter.Table("encounters").AddColumn("your_jobs").AsString().NotNullable().WithDefaultValue(string.Empty);
    }

    public override void Down()
    {
    }

    #endregion
}
