using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270105120000)]
public class M042_EncounterPartyFinderListingId : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("encounters").AddColumn("party_finder_listing_id").AsInt64().Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
