using FluentMigrator;

namespace HaveWeMet;

[Migration(20270123120000)]
public class M052_EncounterMemories : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Alter.Table("encounters").AddColumn("rating").AsInt32().Nullable();
        this.Alter.Table("encounters").AddColumn("notes").AsString(int.MaxValue).Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
