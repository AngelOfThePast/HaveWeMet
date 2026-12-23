using FluentMigrator;

namespace HaveWeMet;

[Migration(20270102120000)]
public class M039_EncounterPartyFinder : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Alter.Table("encounters").AddColumn("party_finder_message").AsString().Nullable();
        this.Alter.Table("encounters").AddColumn("party_finder_objective").AsInt32().Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
