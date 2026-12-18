using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261208120000)]
public class M015_YourEncounterJobs : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("encounters").AddColumn("your_jobs").AsString().NotNullable().WithDefaultValue(string.Empty);
    }

    public override void Down()
    {
    }

    #endregion
}
