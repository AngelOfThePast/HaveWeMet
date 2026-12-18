using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270102120000)]
public class M039_EncounterPartyFinder : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("encounters").AddColumn("party_finder_message").AsString().Nullable();
        Alter.Table("encounters").AddColumn("party_finder_objective").AsInt32().Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
