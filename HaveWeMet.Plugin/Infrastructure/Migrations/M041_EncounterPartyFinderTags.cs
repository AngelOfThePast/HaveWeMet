using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270104120000)]
public class M041_EncounterPartyFinderTags : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("encounters").AddColumn("party_finder_tags").AsInt32().Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
