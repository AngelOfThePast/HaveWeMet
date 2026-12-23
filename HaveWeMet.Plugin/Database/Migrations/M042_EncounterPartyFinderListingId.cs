using FluentMigrator;

namespace HaveWeMet;

[Migration(20270105120000)]
public class M042_EncounterPartyFinderListingId : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up() => this.Alter.Table("encounters").AddColumn("party_finder_listing_id").AsInt64().Nullable();

    public override void Down()
    {
    }

    #endregion
}
