using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270123120000)]
public class M052_EncounterMemories : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("encounters").AddColumn("rating").AsInt32().Nullable();
        Alter.Table("encounters").AddColumn("notes").AsString(int.MaxValue).Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
